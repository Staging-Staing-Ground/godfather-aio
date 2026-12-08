#!/usr/bin/env python3
"""Package user-supplied portrait sets into the Godfather AIO dist tree.

PERSONAL-USE BUILD ONLY. The portrait art is third-party IP from the user's
own downloaded pack; this script copies it locally into
dist/GodfatherAIO/Portrait/ for the user's own install. Do not redistribute
the packaged art.

Which sets are included is controlled by an include/exclude list file
(default: tools/portraits-list.txt next to this script):

    # comment lines and blank lines are ignored
    Athlete_F/HonokaSummer        <- include this set
    -Athlete_F/TamakiSummer       <- explicitly exclude this set
    Athlete_F/*                   <- include every set in a category

If the list contains any include lines, only those sets are packaged
(exclude lines then subtract from them). If it contains only exclude lines,
everything except those is packaged. The shipped list includes all 19
reference sets explicitly, matching the AIO "all toggles ON" default.

Every candidate set is validated first (see validate_portraits.py);
invalid sets are skipped and reported, never copied partially. The
destination Portrait/ folder is rebuilt from scratch so excluded/renamed
sets do not linger. Nothing outside the destination Portrait/ folder is
touched.

Usage:
    python3 package_portraits.py [--source DIR] [--dest DIR]
                                 [--list FILE] [--dry-run]
"""

import argparse
import shutil
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from validate_portraits import validate_set  # noqa: E402

PROJECT = Path(__file__).resolve().parent.parent
DEFAULT_SOURCE = PROJECT / "reference-mods/3554213202/Portrait"
DEFAULT_DEST = PROJECT / "dist/GodfatherAIO/Portrait"
DEFAULT_LIST = Path(__file__).resolve().parent / "portraits-list.txt"


def parse_list(path):
    """Return (includes, excludes) as sets of 'Category/Id' or 'Category/*'."""
    includes, excludes = set(), set()
    if not path.is_file():
        return includes, excludes
    for raw in path.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if not line or line.startswith("#"):
            continue
        if line.startswith("-"):
            excludes.add(line[1:].strip())
        else:
            includes.add(line)
    return includes, excludes


def discover_sets(source):
    """All 'Category/Id' set keys under a Portrait/ root."""
    keys = []
    if not source.is_dir():
        return keys
    for category in sorted(p for p in source.iterdir() if p.is_dir()):
        for set_dir in sorted(p for p in category.iterdir() if p.is_dir()):
            keys.append(f"{category.name}/{set_dir.name}")
    return keys


def select(all_keys, includes, excludes):
    def matches(key, patterns):
        category = key.split("/", 1)[0]
        return key in patterns or f"{category}/*" in patterns

    if includes:
        chosen = [k for k in all_keys if matches(k, includes)]
    else:
        chosen = list(all_keys)
    return [k for k in chosen if not matches(k, excludes)]


def main(argv=None):
    parser = argparse.ArgumentParser(description="Package portrait sets (personal use only).")
    parser.add_argument("--source", default=str(DEFAULT_SOURCE),
                        help="Portrait/ root to copy from (default: reference pack)")
    parser.add_argument("--dest", default=str(DEFAULT_DEST),
                        help="destination Portrait/ folder (default: dist/GodfatherAIO/Portrait)")
    parser.add_argument("--list", default=str(DEFAULT_LIST),
                        help="include/exclude list file (default: tools/portraits-list.txt)")
    parser.add_argument("--dry-run", action="store_true",
                        help="validate and report without copying")
    args = parser.parse_args(argv)

    source, dest, list_path = Path(args.source), Path(args.dest), Path(args.list)
    if not source.is_dir():
        print(f"error: source {source} is not a directory", file=sys.stderr)
        return 2
    if dest.resolve() == source.resolve():
        print("error: dest must differ from source", file=sys.stderr)
        return 2

    includes, excludes = parse_list(list_path)
    all_keys = discover_sets(source)
    chosen = select(all_keys, includes, excludes)
    unknown = sorted((includes | excludes) - set(all_keys)
                     - {k for k in (includes | excludes) if k.endswith("/*")})

    print("Godfather AIO portraits — PERSONAL-USE BUILD ONLY, do not redistribute art.")
    print(f"Source: {source}")
    print(f"Dest:   {dest}")
    print(f"List:   {list_path} ({len(includes)} include, {len(excludes)} exclude lines)")
    if unknown:
        print(f"Warning: list entries not found in source: {', '.join(unknown)}")

    packaged, skipped, total_bytes = [], [], 0
    for key in chosen:
        set_dir = source / key
        errors, size = validate_set(set_dir, source)
        if errors:
            skipped.append(key)
            for err in errors:
                print(f"  SKIP {key}: {err}")
            continue
        packaged.append(key)
        total_bytes += size

    excluded = [k for k in all_keys if k not in chosen]
    if args.dry_run:
        print(f"\nDry run: would package {len(packaged)} sets "
              f"({total_bytes:,} bytes, {total_bytes / 1_000_000:.2f} MB), "
              f"exclude {len(excluded)}, skip {len(skipped)} invalid.")
        return 0 if not skipped else 1

    # Rebuild destination Portrait/ from scratch; touch nothing outside it.
    if dest.exists():
        shutil.rmtree(dest)
    for key in packaged:
        shutil.copytree(source / key, dest / key)

    print(f"\nPackaged {len(packaged)} sets into {dest}")
    for key in packaged:
        print(f"  + {key}")
    if excluded:
        print(f"Excluded {len(excluded)} sets: {', '.join(excluded)}")
    if skipped:
        print(f"Skipped {len(skipped)} invalid sets: {', '.join(skipped)}")
    print(f"Total: {len(packaged) * 3} PNG files, {total_bytes:,} bytes "
          f"({total_bytes / 1_000_000:.2f} MB)")
    return 0 if not skipped else 1


if __name__ == "__main__":
    raise SystemExit(main())

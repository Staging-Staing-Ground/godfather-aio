#!/usr/bin/env python3
"""Validate a Godfather AIO portrait tree. Report only: never modifies files.

Expected layout:
    Portrait/<Category>/<PortraitId>/full_<PortraitId>.png   1024x2048 RGBA
    Portrait/<Category>/<PortraitId>/head_<PortraitId>.png    256x256  RGBA
    Portrait/<Category>/<PortraitId>/hex_<PortraitId>.png     256x256  RGBA

Checks: folder name == filename suffix, exactly those three PNGs per set
(no extra files/directories), PNG signature + IHDR dimensions, 8-bit RGBA
(color type 6), and no executable/script files anywhere under the root.

Usage:
    python3 validate_portraits.py [PORTRAIT_ROOT] [--json]

Exit code 0 = all sets valid, 1 = problems found, 2 = bad invocation/root.
Stdlib only.
"""

import argparse
import json
import struct
import sys
from pathlib import Path

EXPECTED = {
    "full": (1024, 2048),
    "head": (256, 256),
    "hex": (256, 256),
}
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
EXECUTABLE_EXTS = {
    ".exe", ".dll", ".com", ".scr", ".msi", ".bat", ".cmd", ".ps1", ".sh",
    ".jar", ".so", ".dylib", ".vbs", ".js", ".wsf", ".hta", ".cpl", ".ocx",
    ".sys", ".elf", ".bin", ".app", ".deb", ".rpm",
}
# Magic bytes that betray an executable regardless of extension.
EXECUTABLE_MAGICS = (
    (b"MZ", "PE/COFF executable"),
    (b"\x7fELF", "ELF executable"),
    (b"\xfe\xed\xfa\xce", "Mach-O executable"),
    (b"\xfe\xed\xfa\xcf", "Mach-O executable"),
    (b"\xcf\xfa\xed\xfe", "Mach-O executable"),
    (b"\xce\xfa\xed\xfe", "Mach-O executable"),
    (b"#!", "script with shebang"),
)


def png_ihdr(path):
    """Return (width, height, bit_depth, color_type) or raise ValueError."""
    with path.open("rb") as fh:
        header = fh.read(33)
    if len(header) < 33 or header[:8] != PNG_SIGNATURE:
        raise ValueError("not a PNG (bad signature)")
    chunk_len = struct.unpack(">I", header[8:12])[0]
    if header[12:16] != b"IHDR" or chunk_len != 13:
        raise ValueError("first chunk is not a 13-byte IHDR")
    width, height = struct.unpack(">II", header[16:24])
    bit_depth, color_type = header[24], header[25]
    return width, height, bit_depth, color_type


def check_no_executables(root, errors):
    for path in sorted(root.rglob("*")):
        if not path.is_file():
            continue
        rel = path.relative_to(root)
        if path.suffix.lower() in EXECUTABLE_EXTS:
            errors.append(f"{rel}: executable/script extension '{path.suffix}' not allowed")
            continue
        if path.suffix.lower() == ".png":
            continue  # signature checked per-set below
        try:
            with path.open("rb") as fh:
                magic = fh.read(4)
        except OSError as exc:
            errors.append(f"{rel}: unreadable ({exc})")
            continue
        for prefix, label in EXECUTABLE_MAGICS:
            if magic.startswith(prefix):
                errors.append(f"{rel}: looks like a {label}, not allowed")
                break


def validate_set(set_dir, root):
    """Validate one Portrait/<Category>/<Id> folder. Returns (errors, bytes)."""
    errors = []
    portrait_id = set_dir.name
    rel = set_dir.relative_to(root)
    total_bytes = 0

    entries = sorted(set_dir.iterdir(), key=lambda p: p.name)
    for entry in entries:
        if entry.is_dir():
            errors.append(f"{rel}/{entry.name}: unexpected subdirectory in portrait set")

    expected_names = {f"{kind}_{portrait_id}.png" for kind in EXPECTED}
    actual_names = {e.name for e in entries if e.is_file()}
    for name in sorted(expected_names - actual_names):
        errors.append(f"{rel}: missing {name} (folder name must equal filename suffix)")
    for name in sorted(actual_names - expected_names):
        errors.append(f"{rel}: unexpected file {name} (exactly full/head/hex PNGs allowed)")

    for kind, (want_w, want_h) in EXPECTED.items():
        path = set_dir / f"{kind}_{portrait_id}.png"
        if not path.is_file():
            continue
        total_bytes += path.stat().st_size
        try:
            width, height, bit_depth, color_type = png_ihdr(path)
        except (OSError, ValueError) as exc:
            errors.append(f"{rel}/{path.name}: {exc}")
            continue
        if (width, height) != (want_w, want_h):
            errors.append(
                f"{rel}/{path.name}: dimensions {width}x{height}, expected {want_w}x{want_h}"
            )
        if bit_depth != 8 or color_type != 6:
            errors.append(
                f"{rel}/{path.name}: bit depth {bit_depth}, color type {color_type}; "
                "expected 8-bit RGBA (color type 6)"
            )
    return errors, total_bytes


def validate_root(root):
    """Validate a Portrait/ root. Returns a report dict."""
    root = Path(root)
    report = {
        "root": str(root),
        "categories": {},
        "sets": 0,
        "valid_sets": 0,
        "files": 0,
        "bytes": 0,
        "errors": [],
    }
    if not root.is_dir():
        report["errors"].append(f"{root}: not a directory")
        return report

    check_no_executables(root, report["errors"])

    for entry in sorted(root.iterdir(), key=lambda p: p.name):
        if entry.is_file():
            report["errors"].append(f"{entry.name}: file at Portrait root, expected category folders only")
    categories = [e for e in sorted(root.iterdir(), key=lambda p: p.name) if e.is_dir()]
    if not categories:
        report["errors"].append(f"{root}: no category folders found")

    for category in categories:
        set_dirs = [e for e in sorted(category.iterdir(), key=lambda p: p.name) if e.is_dir()]
        for entry in sorted(category.iterdir(), key=lambda p: p.name):
            if entry.is_file():
                report["errors"].append(
                    f"{category.name}/{entry.name}: file in category folder, expected portrait set folders only"
                )
        cat_report = {"sets": 0, "valid_sets": 0, "bytes": 0, "ids": []}
        for set_dir in set_dirs:
            errors, size = validate_set(set_dir, root)
            cat_report["sets"] += 1
            cat_report["bytes"] += size
            cat_report["ids"].append(set_dir.name)
            if not errors:
                cat_report["valid_sets"] += 1
            report["errors"].extend(errors)
            report["files"] += sum(1 for e in set_dir.iterdir() if e.is_file())
        report["categories"][category.name] = cat_report
        report["sets"] += cat_report["sets"]
        report["valid_sets"] += cat_report["valid_sets"]
        report["bytes"] += cat_report["bytes"]
    return report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument(
        "root",
        nargs="?",
        default=str(Path(__file__).resolve().parent.parent
                    / "reference-mods/3554213202/Portrait"),
        help="Portrait/ root to validate (default: reference pack)",
    )
    parser.add_argument("--json", action="store_true", help="emit JSON report")
    args = parser.parse_args(argv)

    root = Path(args.root)
    if not root.is_dir():
        print(f"error: {root} is not a directory", file=sys.stderr)
        return 2

    report = validate_root(root)
    if args.json:
        print(json.dumps(report, indent=2, ensure_ascii=False))
    else:
        print(f"Portrait root: {report['root']}")
        for name, cat in report["categories"].items():
            print(f"  {name}: {cat['valid_sets']}/{cat['sets']} valid sets, "
                  f"{cat['bytes']:,} bytes")
            for pid in cat["ids"]:
                print(f"    - {pid}")
        print(f"Total: {report['valid_sets']}/{report['sets']} valid sets, "
              f"{report['files']} files, {report['bytes']:,} bytes "
              f"({report['bytes'] / 1_000_000:.2f} MB)")
        if report["errors"]:
            print(f"\n{len(report['errors'])} problem(s):")
            for err in report["errors"]:
                print(f"  ERROR: {err}")
        else:
            print("OK: all portrait sets valid, no executables found.")
    return 0 if not report["errors"] else 1


if __name__ == "__main__":
    raise SystemExit(main())

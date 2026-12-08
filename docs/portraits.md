# Godfather AIO — Portraits block （立绘）

Data-only block replacing Workshop pack `3554213202`
（碧蓝航线X死或生 Azur Lane x Dead or Alive, 19P). There is no code, DLL, or
in-game settings surface in the original pack (`dllPaths: []`), so this block
is structure + validation + packaging only.

**Personal use only.** The art is third-party IP from the user's own
downloaded pack. The packaging script copies it locally into the user's own
build; the packaged art must not be redistributed or published.

## Layout

```
Portrait/
  <Category>/                  e.g. Athlete_F (only category in this pack)
    <PortraitId>/              e.g. HonokaSummer
      full_<PortraitId>.png    1024×2048, 8-bit RGBA
      head_<PortraitId>.png     256×256,  8-bit RGBA
      hex_<PortraitId>.png      256×256,  8-bit RGBA
```

Folder name must equal the filename suffix, and each set contains exactly
those three PNGs — nothing else.

## Toggle behaviour

Portraits have no runtime toggle: the game scans portrait folders, so
inclusion is decided at **packaging/install time**. This matches the AIO
decision that toggles only need to take effect on a new run.

- **Default: ON, all sets.** `tools/portraits-list.txt` lists all 19 sets as
  included, per the "all toggles ON" decision.
- **Turn a set off:** prefix its line in `tools/portraits-list.txt` with `-`
  (e.g. `-Athlete_F/TamakiSummer`), or delete/comment the line, then re-run
  the packaging script. The destination `Portrait/` folder is rebuilt from
  scratch, so excluded sets do not linger.
- **Turn the whole block off:** exclude every set (or empty the list of
  include lines and add `-Athlete_F/*`), re-run packaging, or simply rename
  the installed `Portrait` folder to `Portrait.disabled` before launching.
- **When it applies:** next game launch / new run. There is no on-the-go
  toggling; portrait scan timing in the game is unconfirmed, so assume
  startup. AIO scope is new saves, so removing a portrait that an existing
  save references is out of scope — if you do that anyway, the athlete may
  fall back to a default portrait or fail to render, depending on the game.
- The in-game `Portraits.AzurLaneDoA.Enabled` option from the spec is
  therefore realised by this list file, not by C# code. If a future game
  version exposes runtime portrait registration, this can be revisited.

## Tools

Validate any portrait tree (report only, modifies nothing):

```
python3 tools/validate_portraits.py [PORTRAIT_ROOT] [--json]
# default root: reference-mods/3554213202/Portrait
```

Checks per set: folder name == filename suffix; exactly
`full_/head_/hex_<Id>.png`; PNG signature and IHDR dimensions
(1024×2048 / 256×256 / 256×256); 8-bit RGBA (color type 6). Also rejects
executable/script files anywhere under the root (by extension and magic
bytes). Exit code 0 = valid, 1 = problems listed, 2 = bad root.

Package the included sets into `dist/GodfatherAIO/Portrait/`:

```
python3 tools/package_portraits.py [--source DIR] [--dest DIR]
                                   [--list FILE] [--dry-run]
```

Defaults: source = `reference-mods/3554213202/Portrait`,
dest = `dist/GodfatherAIO/Portrait`, list = `tools/portraits-list.txt`.
Each candidate set is validated first; invalid sets are skipped and
reported, never copied partially. Only the destination `Portrait/` folder
is rebuilt — no other dist files are touched.

List file format: one `Category/PortraitId` per line to include,
`-Category/PortraitId` to exclude, `Category/*` for a whole category,
`#` comments. If any include lines exist, only those sets are packaged
(excludes subtract); with only exclude lines, everything else is packaged.

## Adding your own sets

Drop a new `<Category>/<YourId>/` folder with the three correctly named
PNGs into the source tree, add `Category/YourId` to the list, validate,
then package. Categories other than `Athlete_F` (e.g. `Athlete_M`,
`Coach_F/M`, `Assistant`) are accepted by the tools; whether the game
scans them is to be confirmed against the Managed assemblies.

## Current state (2026-12-08)

- Reference pack validated: **19/19 sets valid**, 57 PNG files,
  22,318,180 bytes (22.32 MB), all under `Athlete_F`, no executables.
- Packaged with the default list: **19 sets / 57 files / 22.32 MB** in
  `dist/GodfatherAIO/Portrait/`, re-validated clean after copying.

# Esports Godfather AIO — what to send Muse

> **Superseded 2026-12-08:** 7 of 8 blocks received and all design questions
> below answered. See `STATUS.md` in this folder for what remains
> (Hero Battleground `3798453402` + the game's `Managed/` DLLs). Do not
> re-send this checklist as-is.

No script to run and nothing to install. This is just a checklist so you don't
have to hunt through Steam folders from memory. Send whatever you have; partial
is fine, and we can start with the small blocks.

## 1. The eight Workshop folders

In your Steam library folder, open:

`steamapps\workshop\content\1278540\`

Zip these eight numbered folders (right-click → Send to → Compressed folder),
or drag them into one zip:

- [ ] `3850101481` — No Medal Limit
- [ ] `3798453402` — Hero Battleground 5.45
- [ ] `3309359288` — League of Legends Equipment v1.9
- [ ] `3404459475` — 组一辈子战队吧!!!
- [ ] `3385093446` — Hell Difficulty Custom Team
- [ ] `3554213202` — Azur Lane x Dead or Alive portraits (19P)
- [ ] `3660837269` — 反作弊（针对AI）：窝要验牌
- [ ] `3840366469` — Live Reactions / 现场弹幕

Why: to inspect folder structure, config format, and which game APIs each
block hooks — not to copy their code or bundle their DLLs into ours.

To keep the upload small, you may delete image/audio files
(`.png`, `.jpg`, `.wav`, `.mp3`, `.ogg`) from the *copy* you zip, especially
in the portrait pack. Keep config/text/DLL files and keep the folder names
(the numbers) intact. Don't modify your originals.

If a folder is missing, note which one — e.g. the anti-AI-cheat mod's Workshop
page currently shows as removed, so it may only exist in your local download.

## 2. A blank mod project from the official Mod Tool

- [ ] Zip of a newly generated blank mod project (or the Mod Tool output folder)

Why: so our project references match your current game version exactly.

## 3. Screenshots

- [ ] 组一辈子战队吧!!! in-game options screen (its Workshop page barely
      documents what the options are)
- [ ] Any other block's settings screen where you've changed something from
      the defaults

## 4. Four quick answers (copy, fill in, send)

```
Game version:
Hero Expansion Pack DLC owned? yes / no
Existing saves must keep loading with the AIO? yes / no / nice-to-have
UI/lines language: EN / ZH / both
LoL items (Hero Battleground vs LoL Equipment overlap):
  merge into one set / keep both sets / prefer one (which?)
```

## Safety note

Everything above is read-only inspection material. Our AIO itself will ship
with full visible source, no network access, no downloads, and no process
launching — see `MODLIST_SPEC.md` in this folder.

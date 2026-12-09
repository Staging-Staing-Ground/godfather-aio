# Godfather AIO

Personal-use all-in-one mod for *Esports Godfather*, clean-room reimplementing
eight Steam Workshop mods as toggleable blocks (all toggles default ON,
Chinese first + English):

- No Medal Limit, Hell Difficulty Custom Team, Team Forever, Anti-AI （窝要验牌）
- Portrait pack support (packaging-time inclusion)
- Merged League of Legends equipment (93 items + 18 hero exclusives)
- Hero Battleground content (18 heroes, cards, mastery, traits,
  personalities, objectives, Match AI)
- Live Reactions （现场弹幕： danmaku, rival fans, post-match, commentary,
  FX, crowd audio, match music)

## Clean source only

This repository contains only our own code, generated SVG art sources, and
documentation. Personal-use assets supplied by the owner (portrait pack,
Live FX/music/crowd audio, copied item icons), reference mods, and game
assemblies are **not** included and must not be redistributed.

Generated PNG textures are rasterized at build time from `tools/svg/`
(see `docs/svg-pipeline.md`).

## Safety

- No network access except one allowlisted `file://` OGG loader inside the
  mod folder (see `docs/AUDIT.md`).
- No process launching, registry access, or P/Invoke. Harmony (official v2.4.3, MIT) is quarantined to Blocks/Compat — see PATCHES.md and third-party/harmony/PROVENANCE.md.
- File IO only through a mod-folder-contained helper.

## Docs

- `docs/TESTING.md` — install + smoke test
- `docs/TOGGLES.md` — every option
- `docs/AUDIT.md` — clean-room statement, provenance, veto list
- `MODLIST_SPEC.md` — original specification and decisions

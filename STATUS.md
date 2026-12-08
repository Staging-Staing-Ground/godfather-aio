# Godfather AIO — status

Updated 2026-12-08 (evening, Australia/Sydney) from Li's uploads and decisions
in the Esports Godfather side chat. This supersedes the open asks in
`COLLECTION_CHECKLIST.md`; do not re-ask settled items below.

## Received (7 of 8 blocks)

Verified in `reference-mods/` (file counts/sizes as extracted locally):

- [x] `3850101481` — Unlimited Medal Config / 勋章无限配置 (4 files, 32K, DLL)
- [x] `3309359288` — League of Legends Equipment / LOL装备复刻 (58 files, 1.9M, DLL)
- [x] `3404459475` — 组一辈子战队吧!!! (5 files, 32K, DLL) — options confirmed
      from its localization files; no screenshots needed
- [x] `3385093446` — Hell difficulty self-built teams / 地狱难度自建队伍 (4 files, 28K, DLL)
- [x] `3554213202` — Azur Lane x Dead or Alive portraits (58 files, 22M, no DLL)
- [x] `3660837269` — Anti-cheat for AI / 窝要验牌 v2.0.0 (7 files, 72K, DLL)
- [x] `3840366469` — Mouth Kings / 现场弹幕 v1.13.6 (496 files, 88M, DLL;
      arrived as a 5-part split zip, reassembled and verified by Muse)

Static checks only so far; none of the reference DLLs have been executed.
Live Reactions' DLL references UnityWebRequest (likely local audio loading) —
to confirm during detailed inspection.

## Still needed from Li

- [ ] `3798453402` — Hero Battleground (same split-zip approach; 25MB/upload limit)
- [ ] `Esport Godfather_Data/Managed/` DLLs only, as a small zip — the exact
      game API to compile against (this replaces the earlier blank-Mod-Tool-
      project ask)

## Decisions settled by Li (2026-12-08)

- Personal use only; working name "Godfather AIO"
- One merged LoL item set (not both item mods coexisting)
- Compatibility: game + all DLCs, new save only
- Chinese first, plus English for now
- Parity: match original mechanics/numbers where documented; more complete
  implementation wins LoL item conflicts; undocumented parts designed + noted
- All toggles default ON, including Anti-AI as a toggle
- Toggle changes only need to apply on a new run, unless on-the-go is trivial

## Next build step once the two items above arrive

Phase 1: skeleton + toggles, then small blocks (Medal Limit, Hell Custom
Team, Anti-AI, Team Forever), per `MODLIST_SPEC.md`.

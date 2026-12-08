# Generated item icons + card covers (Phase 5D)

Original geometric/iconographic PNGs drawn by
`tools/generate_item_icons.py` (PIL, deterministic per slug). No copied
art, no text. They replace the placeholder texture paths documented in
`src/GodfatherAio/Blocks/Equipment/README.md`; Li can drop in preferred
art over any file (the generator never overwrites existing files unless
`--force`).

## What was generated (91 files)

| Set | Count | Size | Path |
|---|---|---|---|
| Hero-only item icons | 62 | 128×128 RGBA | `src/GodfatherAio/Texture/items/<slug>.png` |
| Derived-card covers (Phase 4B actives) | 9 | 249×384 RGBA | `src/GodfatherAio/Texture/cards/<slug>.png` |
| Hero skill-card covers (Phase 5D) | 20 | 249×384 RGBA | `src/GodfatherAio/Texture/cards/hero_<slug>_<slot>.png` |

Sizes match the existing user-supplied textures (items 128×128, card
covers 249×384). After this phase all 93 merged items have an icon file
(31 user-supplied + 62 generated) and all 34 card covers referenced by
DerivedCards/HeroCards exist (5 user-supplied + 29 generated).

## Design

- Palette by item category: physical = ember/amber, magical =
  violet/blue, general = teal, support = green, defence = slate.
  Hero cards use a per-hero palette.
- Glyph by slug keyword/system: sword, shield, flame, orb, crown, claw,
  axe, bow, staff, helm, cloak, chain, hourglass, heart, star, moon,
  lightning, leaf, blood drop, ring, book, mask, wings. Keyword table
  lives in the generator (`KEYWORD_GLYPHS`); slug/category/system data
  is parsed from `EquipmentRegistry.cs` / `DerivedCards.cs` so the set
  cannot drift from the code.
- Gradient + halo + corner-stud frame; card covers add a bottom band
  with three diamond pips. Background motes are seeded by slug hash, so
  same-glyph items still differ slightly and re-runs are stable.

## Regenerate

```sh
python3 tools/generate_item_icons.py          # only missing files
python3 tools/generate_item_icons.py --force  # redraw everything
```

Note: `--force` would also redraw over the 5 user-supplied derived-card
covers only if their slugs are in DerivedCards (they are) — back them up
first or delete only the generated files you want redrawn.

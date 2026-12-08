# Hero presentation textures (Phase 7C)

Simplified static presentation per design decision (no pedestal/blob
pipeline, no native WebP codec, no copied Hero Battleground art).

| Asset | Path | Size | Count |
|---|---|---|---|
| Hero presentation | `src/GodfatherAio/Texture/heroes/<slug>.png` | 512x512 RGB | 18 |
| Exclusive item icons | `src/GodfatherAio/Texture/items/exclusive_<slug>.png` | 128x128 RGB | 18 |

Slugs: shuangjin, essa, aphelios, yone, ahri, pyke, kindred, jhin,
camille, kayn, thresh, zed, evelynn, anivia, qiyana, viego, kaisa,
janna. `HeroRegistry.PortraitPath` already resolves to
`Texture/heroes/<slug>.png`; exclusive icons are referenced from
`ExclusiveEquipment.BuildSetting` (`heroEquipmentIconUrl`) and carry a
small crown corner marker to read as exclusives in the shop.

All art is original geometric/iconographic PIL drawing (per-hero
palette + glyph: flame/sword/moon/mask/orb/claw/bow/star/chain/heart/
wings/leaf/crown), deterministic per slug, no text, no copied art.
Regenerate with `python3 tools/generate_hero_presentation.py`
(existing files kept unless `--force`); glyphs are shared with
`tools/generate_item_icons.py`. User-supplied art can simply replace
any PNG at the same path.

Unknowns (in-game): which texture paths the UI actually reads for mod
heroes (portrait/icon/avatar), whether 512x512 is the expected size,
and cover/icon path resolution generally.

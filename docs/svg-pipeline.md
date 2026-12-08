# SVG-source art pipeline

Approved by Li 2026-12-09: **SVG is the source format for our generated
art, rasterized to PNG at build time, zero runtime dependency.** The
game only ever loads PNGs; no SVG code ships in the mod.

## Pieces

| Piece | Role |
|---|---|
| `tools/generate_svg_art.py` | Parametric generator: emits one `.svg` per generated texture + `tools/svg/manifest.json` |
| `tools/svg/{items,cards,heroes}/` + `Trait_AioVerifyCard.svg` | 180 SVG sources (477,461 bytes total) |
| `tools/svg/manifest.json` | slug/kind/glyph, SVG path, PNG destination, size — the only write list |
| `tools/rasterize_svg.py` | Build-time rasterizer: manifest → PNGs at manifest sizes |
| `tools/.pylibs/` | Vendored CairoSVG 2.9.1 (build machine only, ~25MB; not part of the mod or source release — safe to delete, see fallback) |

The generator imports palettes, glyph choice, registry parsing and hero
data from the existing PIL generators (`generate_item_icons.py`,
`generate_hero_presentation.py`), and the glyph geometry is ported 1:1
from their PIL glyph functions, so SVG art matches the current PNG art
design and cannot drift from the code. Deterministic per slug;
re-running the generator is byte-stable.

## Coverage (180 generated pieces)

| Kind | Count | Size | SVG bytes | Old PNG bytes | New PNG bytes* |
|---|---:|---|---:|---:|---:|
| Item icons (hero-only) | 62 | 128×128 | 128,472 | 360,724 | — |
| Exclusive icons (crown marker) | 18 | 128×128 | 60,613 | 131,878 | — |
| Card covers (72 hero + 9 derived) | 81 | 249×384 | 230,866 | 1,102,385 | — |
| Hero presentation | 18 | 512×512 | 55,214 | 518,721 | — |
| Trait icon (verify card, eye design) | 1 | 256×256 | 2,296 | 1,633 | — |
| **Total** | **180** | | **477,461** | **2,115,341** | **1,973,184** |

\* CairoSVG + 128-colour palette quantization (rasterizer default).
At 256 colours the total is 2,614,153 bytes; unquantized it is
6,086,777 (smooth gradients bloat PNGs — quantization is essential).
128 colours is visually near-lossless for this flat geometric art and
lands below the old PIL PNG total while looking crisper (proper
anti-aliasing vs PIL's aliased edges; verified on contact sheets).

**Not covered — user-supplied art, never overwritten:** 31
LoL-Equipment item icons, 5 derived covers (`devout`,
`inspiring_speech`, `interfere`, `make_sacrifices`, `speed_bonus`),
status textures, the 19 portrait sets, Live FX frames/audio/music.
Raster art does not vectorize; those stay as supplied. The rasterizer
writes **only manifest entries**, and skips existing PNGs unless
`--force`, so user art is structurally unreachable.

## Rasterizer backends

Checked on this machine 2026-12-09: `rsvg-convert` ✗, `inkscape` ✗,
ImageMagick ✗, system `cairosvg` ✗ (libcairo present), PIL 10.2 ✓.

Order tried: CairoSVG (system, else vendored `tools/.pylibs`) →
`rsvg-convert` → `inkscape` → built-in PIL subset rasterizer.
`--check` reports availability; `--backend` forces one.

The PIL fallback supports exactly the element set the generator emits
(rect/circle/ellipse/polygon/line, path M/L/A/Z, linear+radial
gradients, opacity) at 4× supersampling. Verified: all 62 icons +
18 heroes render correctly through it (~0.15s/icon, ~0.7s/hero).
So the pipeline works on any machine with Python+PIL; CairoSVG is
just faster and higher-fidelity. To install it properly instead of
the vendored copy: `pip install cairosvg` (needs libcairo).

## Workflow

```bash
# 1. (Re)generate SVG sources after art/registry changes
python3 tools/generate_svg_art.py

# 2. Rasterize into the Texture tree (skips existing PNGs)
python3 tools/rasterize_svg.py

# Force-refresh generated PNGs from SVG (e.g. after a design change)
python3 tools/rasterize_svg.py --force

# Preview/compare without touching Texture/
python3 tools/rasterize_svg.py --out-dir /tmp/svg-demo --force

# Subsets / quality
python3 tools/rasterize_svg.py --only hero --force
python3 tools/rasterize_svg.py --colors 256 --force   # max quality
python3 tools/rasterize_svg.py --colors 0 --force     # no quantization
```

Editing art: change palettes/glyphs in `generate_svg_art.py` (or the
imported PIL generator data) and regenerate — do not hand-edit the
`.svg` files, they are generated sources. A one-off hand-tuned SVG
would need a manifest entry marked manual; not currently supported.

## Build integration (parent)

Add before the Texture copy step in `build.sh` (not done here):

```bash
python3 "$ROOT/tools/generate_svg_art.py"
python3 "$ROOT/tools/rasterize_svg.py" --force
```

`--force` makes dist PNGs always match the SVG sources; without it,
existing src PNGs win. Either way user-supplied art is untouched.
Exclude `tools/.pylibs/` from source zips (25MB vendored dependency);
the PIL fallback covers machines without CairoSVG.

## Verification done

- 180/180 SVGs generated; manifest has 180 unique entries
  (Kayn form-choice cards reuse `hero_kayn_e/r` covers — deduped).
- CairoSVG rasterized all 180 to a demo dir: 0 failures, all
  dimensions exact.
- PIL fallback rasterized 62 icons + 18 heroes: 0 failures.
- Contact sheets eyeballed for both backends: glyphs, gradients,
  frames, crown marker, card band and trait eye all render as
  designed; edges visibly crisper than the PIL originals.
- No existing PNG in `src/.../Texture/` was modified or deleted
  (demonstration used `--out-dir`).

#!/usr/bin/env python3
"""Generate original hero presentation textures + exclusive item icons.

Phase 7C. HeroBuilder/HeroRegistry expect static presentation art at
src/GodfatherAio/Texture/heroes/<slug>.png (512x512) and exclusive
equipment icons at Texture/items/exclusive_<slug>.png (128x128, with a
small crown corner marker so exclusives read differently in the shop).
All art is original geometric/iconographic PIL drawing reusing the
glyph set from generate_item_icons.py — no copied art, no text,
deterministic per slug. Existing files are never overwritten unless
--force.
"""
import argparse
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_item_icons import GLYPHS, frame, gradient, seed_of  # noqa: E402
from PIL import ImageDraw  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "src", "GodfatherAio")

# slug -> (glyph, (top, bottom, accent) palette)
HEROES = {
    "shuangjin": ("flame", ((24, 38, 64), (120, 52, 30), (190, 225, 255))),
    "essa": ("sword", ((40, 16, 24), (110, 30, 44), (255, 170, 170))),
    "aphelios": ("moon", ((18, 22, 52), (52, 64, 120), (210, 225, 255))),
    "yone": ("mask", ((30, 20, 44), (86, 40, 70), (255, 190, 200))),
    "ahri": ("orb", ((52, 20, 44), (130, 52, 96), (255, 190, 225))),
    "pyke": ("claw", ((10, 34, 40), (24, 84, 84), (150, 240, 220))),
    "kindred": ("bow", ((26, 30, 26), (70, 84, 60), (220, 240, 200))),
    "jhin": ("star", ((36, 18, 20), (96, 44, 40), (255, 210, 150))),
    "camille": ("sword", ((28, 34, 52), (74, 92, 130), (200, 225, 255))),
    "kayn": ("claw", ((34, 14, 40), (92, 34, 84), (240, 180, 255))),
    "thresh": ("chain", ((12, 36, 30), (30, 96, 70), (170, 255, 205))),
    "zed": ("mask", ((20, 20, 30), (58, 52, 84), (200, 200, 240))),
    "evelynn": ("heart", ((44, 14, 40), (110, 36, 92), (255, 170, 230))),
    "anivia": ("wings", ((20, 40, 66), (64, 116, 160), (205, 240, 255))),
    "qiyana": ("leaf", ((16, 44, 30), (40, 110, 66), (190, 255, 190))),
    "viego": ("crown", ((24, 34, 30), (58, 92, 76), (190, 255, 220))),
    "kaisa": ("orb", ((36, 18, 54), (88, 44, 120), (225, 190, 255))),
    "janna": ("wings", ((24, 44, 58), (66, 120, 140), (200, 245, 255))),
}

# exclusive item glyph per owner (item-flavoured, may differ from hero)
EXCLUSIVE_GLYPHS = {
    "shuangjin": "heart", "essa": "sword", "aphelios": "moon",
    "yone": "sword", "ahri": "orb", "pyke": "claw", "kindred": "ring",
    "jhin": "star", "camille": "sword", "kayn": "axe", "thresh": "orb",
    "zed": "sword", "evelynn": "claw", "anivia": "heart",
    "qiyana": "ring", "viego": "crown", "kaisa": "shield",
    "janna": "staff",
}


def rays(draw, size, accent, seed):
    """Deterministic decorative sunburst behind the glyph."""
    w, h = size
    cx, cy = w / 2, h / 2
    dim = tuple(c // 3 for c in accent)
    for i in range(12):
        ang = (seed % 360) * math.pi / 180 + i * math.pi / 6
        r1, r2 = w * 0.30, w * 0.48
        draw.line([cx + r1 * math.cos(ang), cy + r1 * math.sin(ang),
                   cx + r2 * math.cos(ang), cy + r2 * math.sin(ang)],
                  fill=dim, width=max(2, w // 128))
    for frac in (0.34, 0.42):
        r = w * frac
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=dim,
                     width=max(2, w // 170))


def render(size, glyph, palette, seed, crown_marker=False):
    top, bottom, accent = palette
    img = gradient(size, top, bottom)
    d = ImageDraw.Draw(img)
    rays(d, size, accent, seed)
    w, h = size
    GLYPHS[glyph](d, w / 2, h / 2, w * 0.62, accent, (245, 245, 250))
    frame(d, size, accent)
    if crown_marker:
        # small crown in the top-right corner: exclusive marker
        s = w * 0.30
        GLYPHS["crown"](d, w - s * 0.62, s * 0.62, s, accent,
                        (245, 245, 250))
    return img


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()
    made = skipped = 0
    for slug, (glyph, palette) in HEROES.items():
        jobs = [
            (os.path.join(SRC, "Texture", "heroes", slug + ".png"),
             (512, 512), glyph, False),
            (os.path.join(SRC, "Texture", "items",
                          "exclusive_" + slug + ".png"),
             (128, 128), EXCLUSIVE_GLYPHS[slug], True),
        ]
        for path, size, g, marker in jobs:
            if os.path.exists(path) and not args.force:
                skipped += 1
                continue
            os.makedirs(os.path.dirname(path), exist_ok=True)
            render(size, g, palette, seed_of(slug), marker).save(path)
            made += 1
            print("wrote", os.path.relpath(path, ROOT))
    print(f"done: {made} written, {skipped} skipped (existing)")


if __name__ == "__main__":
    main()

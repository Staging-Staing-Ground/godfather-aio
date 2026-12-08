#!/usr/bin/env python3
"""Generate original item icons + derived/hero card covers for Godfather AIO.

Phase 5D. The 62 Hero-only items and 9 Phase-4B derived cards had only
placeholder texture paths (no matching art in Li's reference copies), and
the 20 hero skill cards (Blocks/HeroCards) need covers too. This script
draws simple original geometric/iconographic PNGs with PIL — abstract
glyphs (sword/shield/flame/orb/crown/claw/...) on category-coloured
gradients. No copied art, no text, deterministic per slug (seeded by
slug hash) so re-runs are byte-stable apart from PNG metadata.

Outputs (existing files are never overwritten unless --force):
  src/GodfatherAio/Texture/items/<slug>.png   128x128, 62 hero-only items
  src/GodfatherAio/Texture/cards/<slug>.png   249x384, 9 derived cards
                                              + 20 hero cards (hero_<slug>_<slot>)

Slug/category/system data is parsed from EquipmentRegistry.cs and
DerivedCards.cs so the icon set cannot drift from the code.
"""
import argparse
import hashlib
import math
import os
import re
import sys

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "src", "GodfatherAio")

# category: 0 general, 1 physical, 2 magical; support/defence override
PALETTES = {
    "physical": ((58, 24, 18), (146, 64, 32), (255, 190, 110)),
    "magical": ((26, 20, 64), (74, 52, 150), (170, 190, 255)),
    "general": ((22, 34, 40), (52, 86, 92), (170, 230, 220)),
    "support": ((18, 44, 34), (38, 110, 78), (180, 255, 205)),
    "defence": ((30, 34, 48), (70, 84, 112), (200, 220, 255)),
}


def palette_for(entry):
    if entry["support"]:
        return PALETTES["support"]
    if entry["defence"]:
        return PALETTES["defence"]
    return PALETTES[{0: "general", 1: "physical", 2: "magical"}[entry["category"]]]


def seed_of(slug):
    return int(hashlib.sha256(slug.encode()).hexdigest()[:8], 16)


def gradient(size, top, bottom):
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        row = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for x in range(w):
            # subtle radial lightening toward centre
            dx = (x - w / 2) / w
            dy = (y - h / 2) / h
            glow = max(0.0, 1.0 - 2.2 * (dx * dx + dy * dy)) * 26
            px[x, y] = tuple(min(255, int(c + glow)) for c in row)
    return img


def frame(draw, size, accent):
    w, h = size
    draw.rectangle([2, 2, w - 3, h - 3], outline=accent, width=max(2, w // 64))
    draw.rectangle([7, 7, w - 8, h - 8],
                   outline=tuple(c // 2 for c in accent), width=1)
    r = max(3, w // 32)
    for cx, cy in [(10, 10), (w - 11, 10), (10, h - 11), (w - 11, h - 11)]:
        draw.ellipse([cx - r, cy - r, cx + r, cy + r], fill=accent)


# --- glyphs: each draws centred in box (cx, cy, s) with accent + white ---

def g_sword(d, cx, cy, s, a, wht):
    d.polygon([(cx + s * .42, cy - s * .48), (cx + s * .48, cy - s * .42),
               (cx - s * .18, cy + s * .24), (cx - s * .30, cy + s * .12)],
              fill=wht, outline=a)
    d.line([cx - s * .38, cy + s * .02, cx - s * .02, cy + s * .38],
           fill=a, width=max(3, int(s * .09)))
    d.line([cx - s * .22, cy + s * .22, cx - s * .42, cy + s * .42],
           fill=a, width=max(3, int(s * .10)))
    d.ellipse([cx - s * .50, cy + s * .34, cx - s * .34, cy + s * .50], fill=a)


def g_shield(d, cx, cy, s, a, wht):
    pts = [(cx, cy - s * .48), (cx + s * .40, cy - s * .34),
           (cx + s * .40, cy + s * .08), (cx, cy + s * .50),
           (cx - s * .40, cy + s * .08), (cx - s * .40, cy - s * .34)]
    d.polygon(pts, fill=a, outline=wht)
    inner = [(cx, cy - s * .34), (cx + s * .27, cy - s * .24),
             (cx + s * .27, cy + s * .05), (cx, cy + s * .34),
             (cx - s * .27, cy + s * .05), (cx - s * .27, cy - s * .24)]
    d.polygon(inner, outline=wht, width=max(2, int(s * .05)))


def g_flame(d, cx, cy, s, a, wht):
    d.polygon([(cx, cy - s * .52), (cx + s * .30, cy - s * .05),
               (cx + s * .38, cy + s * .28), (cx + s * .15, cy + s * .48),
               (cx - s * .15, cy + s * .48), (cx - s * .38, cy + s * .28),
               (cx - s * .28, cy - s * .02)], fill=(255, 140, 40), outline=a)
    d.polygon([(cx, cy - s * .12), (cx + s * .18, cy + s * .20),
               (cx + s * .08, cy + s * .44), (cx - s * .08, cy + s * .44),
               (cx - s * .18, cy + s * .20)], fill=(255, 215, 110))


def g_orb(d, cx, cy, s, a, wht):
    d.ellipse([cx - s * .42, cy - s * .42, cx + s * .42, cy + s * .42],
              fill=a, outline=wht, width=max(2, int(s * .05)))
    d.ellipse([cx - s * .26, cy - s * .34, cx - s * .02, cy - s * .10],
              fill=wht)
    d.arc([cx - s * .52, cy - s * .20, cx + s * .52, cy + s * .28],
          start=15, end=165, fill=wht, width=max(2, int(s * .06)))


def g_crown(d, cx, cy, s, a, wht):
    d.polygon([(cx - s * .46, cy + s * .34), (cx - s * .46, cy - s * .18),
               (cx - s * .20, cy + s * .06), (cx, cy - s * .42),
               (cx + s * .20, cy + s * .06), (cx + s * .46, cy - s * .18),
               (cx + s * .46, cy + s * .34)], fill=(245, 200, 70), outline=a)
    d.rectangle([cx - s * .46, cy + s * .34, cx + s * .46, cy + s * .46],
                fill=a)
    for dx in (-.28, 0, .28):
        d.ellipse([cx + s * dx - s * .06, cy + s * .12,
                   cx + s * dx + s * .06, cy + s * .24], fill=wht)


def g_claw(d, cx, cy, s, a, wht):
    for i, dx in enumerate((-.30, 0, .30)):
        top = cy - s * (.34 + (0.14 if i == 1 else 0))
        d.polygon([(cx + s * dx - s * .09, top),
                   (cx + s * dx + s * .09, top),
                   (cx + s * (dx - .16), cy + s * .46)],
                  fill=wht, outline=a)


def g_axe(d, cx, cy, s, a, wht):
    d.line([cx - s * .34, cy + s * .46, cx + s * .22, cy - s * .30],
           fill=a, width=max(3, int(s * .11)))
    d.pieslice([cx - s * .05, cy - s * .52, cx + s * .62, cy + s * .16],
               start=-95, end=55, fill=wht, outline=a)


def g_bow(d, cx, cy, s, a, wht):
    d.arc([cx - s * .52, cy - s * .52, cx + s * .30, cy + s * .52],
          start=-75, end=75, fill=a, width=max(3, int(s * .09)))
    d.line([cx - s * .10, cy - s * .50, cx - s * .10, cy + s * .50],
           fill=wht, width=2)
    d.line([cx - s * .34, cy, cx + s * .44, cy], fill=wht,
           width=max(2, int(s * .06)))
    d.polygon([(cx + s * .52, cy), (cx + s * .34, cy - s * .10),
               (cx + s * .34, cy + s * .10)], fill=a)


def g_staff(d, cx, cy, s, a, wht):
    d.line([cx - s * .18, cy + s * .48, cx + s * .10, cy - s * .22],
           fill=a, width=max(3, int(s * .10)))
    g_orb(d, cx + s * .16, cy - s * .34, s * .42, a, wht)


def g_helm(d, cx, cy, s, a, wht):
    d.pieslice([cx - s * .42, cy - s * .48, cx + s * .42, cy + s * .36],
               start=180, end=360, fill=a, outline=wht)
    d.rectangle([cx - s * .42, cy - s * .06, cx + s * .42, cy + s * .42],
                fill=a, outline=wht)
    d.rectangle([cx - s * .30, cy + s * .08, cx + s * .30, cy + s * .18],
                fill=(20, 20, 28))
    d.polygon([(cx, cy - s * .62), (cx + s * .10, cy - s * .40),
               (cx - s * .10, cy - s * .40)], fill=wht)


def g_cloak(d, cx, cy, s, a, wht):
    d.polygon([(cx, cy - s * .48), (cx + s * .34, cy - s * .28),
               (cx + s * .46, cy + s * .46), (cx + s * .16, cy + s * .34),
               (cx, cy + s * .48), (cx - s * .16, cy + s * .34),
               (cx - s * .46, cy + s * .46), (cx - s * .34, cy - s * .28)],
              fill=a, outline=wht)
    d.ellipse([cx - s * .10, cy - s * .40, cx + s * .10, cy - s * .20],
              fill=wht)


def g_chain(d, cx, cy, s, a, wht):
    for i in range(4):
        x = cx - s * .36 + i * s * .24
        y = cy + (s * .14 if i % 2 else -s * .14)
        d.ellipse([x - s * .17, y - s * .13, x + s * .17, y + s * .13],
                  outline=wht, width=max(3, int(s * .08)))


def g_hourglass(d, cx, cy, s, a, wht):
    d.polygon([(cx - s * .32, cy - s * .44), (cx + s * .32, cy - s * .44),
               (cx + s * .08, cy), (cx + s * .32, cy + s * .44),
               (cx - s * .32, cy + s * .44), (cx - s * .08, cy)],
              outline=wht, width=max(2, int(s * .06)))
    d.polygon([(cx - s * .20, cy + s * .40), (cx + s * .20, cy + s * .40),
               (cx, cy + s * .08)], fill=(245, 200, 70))
    d.rectangle([cx - s * .38, cy - s * .52, cx + s * .38, cy - s * .44],
                fill=a)
    d.rectangle([cx - s * .38, cy + s * .44, cx + s * .38, cy + s * .52],
                fill=a)


def g_heart(d, cx, cy, s, a, wht):
    d.polygon([(cx, cy + s * .48), (cx - s * .46, cy - s * .02),
               (cx - s * .30, cy - s * .36), (cx, cy - s * .14),
               (cx + s * .30, cy - s * .36), (cx + s * .46, cy - s * .02)],
              fill=(220, 60, 80), outline=wht)


def g_star(d, cx, cy, s, a, wht):
    pts = []
    for i in range(10):
        r = s * (.50 if i % 2 == 0 else .22)
        ang = -math.pi / 2 + i * math.pi / 5
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    d.polygon(pts, fill=(245, 215, 110), outline=a)


def g_moon(d, cx, cy, s, a, wht):
    d.pieslice([cx - s * .44, cy - s * .48, cx + s * .44, cy + s * .48],
               start=60, end=300, fill=(240, 235, 200), outline=a)
    g_star(d, cx + s * .30, cy - s * .30, s * .30, a, wht)


def g_lightning(d, cx, cy, s, a, wht):
    d.polygon([(cx + s * .14, cy - s * .52), (cx - s * .30, cy + s * .10),
               (cx - s * .02, cy + s * .10), (cx - s * .16, cy + s * .52),
               (cx + s * .32, cy - s * .14), (cx + s * .02, cy - s * .14)],
              fill=(255, 225, 90), outline=a)


def g_leaf(d, cx, cy, s, a, wht):
    d.polygon([(cx + s * .44, cy - s * .48), (cx + s * .40, cy + s * .10),
               (cx + s * .05, cy + s * .42), (cx - s * .40, cy + s * .40),
               (cx - s * .38, cy - s * .05), (cx - s * .05, cy - s * .40)],
              fill=(80, 190, 110), outline=wht)
    d.line([cx - s * .34, cy + s * .40, cx + s * .38, cy - s * .42],
           fill=wht, width=max(2, int(s * .05)))


def g_drop(d, cx, cy, s, a, wht):
    d.polygon([(cx, cy - s * .52), (cx + s * .34, cy + s * .08),
               (cx + s * .20, cy + s * .42), (cx - s * .20, cy + s * .42),
               (cx - s * .34, cy + s * .08)], fill=(200, 40, 60), outline=wht)
    d.ellipse([cx - s * .16, cy + s * .02, cx - s * .02, cy + s * .20],
              fill=wht)


def g_ring(d, cx, cy, s, a, wht):
    d.ellipse([cx - s * .36, cy - s * .28, cx + s * .36, cy + s * .46],
              outline=(245, 200, 70), width=max(4, int(s * .14)))
    d.polygon([(cx, cy - s * .52), (cx + s * .20, cy - s * .30),
               (cx, cy - s * .12), (cx - s * .20, cy - s * .30)],
              fill=a, outline=wht)


def g_book(d, cx, cy, s, a, wht):
    d.polygon([(cx, cy - s * .30), (cx + s * .42, cy - s * .42),
               (cx + s * .42, cy + s * .36), (cx, cy + s * .24),
               (cx - s * .42, cy + s * .36), (cx - s * .42, cy - s * .42)],
              fill=a, outline=wht)
    d.line([cx, cy - s * .30, cx, cy + s * .24], fill=wht, width=3)
    for i in range(3):
        y = cy - s * .18 + i * s * .16
        d.line([cx - s * .32, y, cx - s * .08, y - s * .04], fill=wht, width=2)
        d.line([cx + s * .08, y - s * .04, cx + s * .32, y], fill=wht, width=2)


def g_mask(d, cx, cy, s, a, wht):
    d.polygon([(cx - s * .42, cy - s * .36), (cx + s * .42, cy - s * .36),
               (cx + s * .34, cy + s * .20), (cx, cy + s * .50),
               (cx - s * .34, cy + s * .20)], fill=a, outline=wht)
    for dx in (-.20, .20):
        d.ellipse([cx + s * dx - s * .09, cy - s * .14,
                   cx + s * dx + s * .09, cy - s * .02], fill=(20, 20, 28))


def g_wings(d, cx, cy, s, a, wht):
    for sign in (-1, 1):
        for i in range(3):
            y = cy - s * .28 + i * s * .24
            d.polygon([(cx, y), (cx + sign * s * .50, y - s * .16),
                       (cx + sign * s * .42, y + s * .10)], fill=a,
                      outline=wht)
    d.ellipse([cx - s * .10, cy - s * .34, cx + s * .10, cy + s * .40],
              fill=wht, outline=a)


GLYPHS = {
    "sword": g_sword, "shield": g_shield, "flame": g_flame, "orb": g_orb,
    "crown": g_crown, "claw": g_claw, "axe": g_axe, "bow": g_bow,
    "staff": g_staff, "helm": g_helm, "cloak": g_cloak, "chain": g_chain,
    "hourglass": g_hourglass, "heart": g_heart, "star": g_star,
    "moon": g_moon, "lightning": g_lightning, "leaf": g_leaf,
    "drop": g_drop, "ring": g_ring, "book": g_book, "mask": g_mask,
    "wings": g_wings,
}

# slug keyword -> glyph (first match wins)
KEYWORD_GLYPHS = [
    ("hourglass", "hourglass"), ("crown", "crown"), ("moonstone", "moon"),
    ("starry", "star"), ("cloak", "cloak"), ("helm", "helm"),
    ("chains", "chain"), ("claw", "claw"), ("bloodrazor", "claw"),
    ("axe", "axe"), ("bow", "bow"), ("boltsling", "bow"),
    ("shield", "shield"), ("aegis", "shield"), ("stoneplate", "shield"),
    ("veil", "cloak"), ("mask", "mask"), ("torch", "flame"),
    ("flame", "flame"), ("ember", "flame"), ("pyromancer", "flame"),
    ("deathfire", "flame"), ("orb", "orb"), ("locket", "heart"),
    ("promise", "heart"), ("gift", "drop"), ("sanguine", "drop"),
    ("hemomancer", "drop"), ("blood", "drop"), ("cruelty", "drop"),
    ("censer", "flame"), ("sweeper", "lightning"),
    ("electroshock", "lightning"), ("tempest", "lightning"),
    ("eclipse", "moon"), ("night", "moon"), ("duskblade", "moon"),
    ("blade", "sword"), ("sword", "sword"), ("spear", "sword"),
    ("dance", "sword"), ("trinity", "star"), ("divine", "star"),
    ("virtue", "star"), ("empyrean", "wings"), ("galeforce", "wings"),
    ("kraken", "claw"), ("hydra", "claw"), ("leviathan", "claw"),
    ("nature", "leaf"), ("cryptbloom", "leaf"), ("riftmaker", "orb"),
    ("reverberation", "orb"), ("echoes", "orb"), ("mandate", "crown"),
    ("regicide", "crown"), ("pillager", "crown"), ("king", "crown"),
    ("hullbreaker", "axe"), ("stridebreaker", "axe"),
    ("sundered", "sword"), ("steraks", "shield"), ("despair", "mask"),
    ("demonic", "mask"), ("anathema", "chain"), ("everfrost", "star"),
    ("mikaels", "heart"), ("gargoyle", "shield"), ("prowlers", "claw"),
    ("zhonyas", "hourglass"), ("innervating", "heart"),
    ("guinsoos", "sword"), ("carnivorous", "axe"), ("rite", "book"),
    ("adaptive", "helm"), ("molten", "flame"), ("shadow", "moon"),
    ("explosive", "orb"), ("goredrinker", "axe"), ("shojin", "spear"),
]


def glyph_for(slug, systems=""):
    for kw, glyph in KEYWORD_GLYPHS:
        if kw in slug:
            return glyph if glyph in GLYPHS else "sword"
    if "shield" in systems or "resistance" in systems:
        return "shield"
    if "heal" in systems:
        return "heart"
    if "burn" in systems:
        return "flame"
    if "active" in systems:
        return "star"
    return "orb"


def render(slug, size, palette, glyph_name, card=False):
    top, bottom, accent = palette
    img = gradient(size, top, bottom)
    d = ImageDraw.Draw(img, "RGBA")
    w, h = size
    seed = seed_of(slug)
    # deterministic background motes
    for i in range(14 if card else 8):
        x = (seed >> (i % 16)) % w
        y = (seed >> ((i * 3) % 16)) % h
        r = 1 + ((seed >> (i % 8)) % 3)
        d.ellipse([x - r, y - r, x + r, y + r],
                  fill=accent + (70,))
    cx, cy = w / 2, h * (0.42 if card else 0.50)
    s = min(w, h) * (0.78 if card else 0.72)
    # halo
    d.ellipse([cx - s * .58, cy - s * .58, cx + s * .58, cy + s * .58],
              outline=accent + (110,), width=max(2, w // 64))
    GLYPHS[glyph_name](d, cx, cy, s, accent, (245, 245, 250))
    if card:
        # bottom band with three pips (cost/rarity suggestion, no text)
        band_y = h - int(h * 0.16)
        d.rectangle([8, band_y, w - 9, h - 9],
                    fill=(10, 12, 20, 170), outline=accent)
        for i in range(3):
            x = w / 2 + (i - 1) * w * 0.16
            y = band_y + h * 0.08
            r = w * 0.035
            d.polygon([(x, y - r), (x + r, y), (x, y + r), (x - r, y)],
                      fill=accent)
    frame(d, size, accent)
    return img.convert("RGBA")


def parse_registry():
    path = os.path.join(SRC, "Blocks", "Equipment", "EquipmentRegistry.cs")
    text = open(path).read()
    entries = []
    pat = re.compile(
        r'Slug="([^"]+)".*?Source="([^"]+)".*?Systems="([^"]*)".*?'
        r'Category=(\d+), Defence=(true|false), Support=(true|false)')
    for m in pat.finditer(text):
        entries.append({
            "slug": m.group(1), "source": m.group(2),
            "systems": m.group(3), "category": int(m.group(4)),
            "defence": m.group(5) == "true",
            "support": m.group(6) == "true",
        })
    return entries


def parse_derived_covers():
    path = os.path.join(SRC, "Blocks", "Equipment", "DerivedCards.cs")
    text = open(path).read()
    covers = re.findall(r'Cover = "([^"]+)"', text)
    # first five already have user-supplied covers; keep only missing ones
    return covers


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true",
                    help="overwrite existing PNGs")
    args = ap.parse_args()

    entries = parse_registry()
    hero_only = [e for e in entries if e["source"] == "hero-battleground"]
    print(f"registry: {len(entries)} entries, {len(hero_only)} hero-only")
    if len(hero_only) != 62:
        print("WARNING: expected 62 hero-only items", file=sys.stderr)

    written = skipped = 0

    def save(img, path):
        nonlocal written, skipped
        if os.path.exists(path) and not args.force:
            skipped += 1
            return
        os.makedirs(os.path.dirname(path), exist_ok=True)
        img.save(path, "PNG", optimize=True)
        written += 1

    for e in hero_only:
        img = render(e["slug"], (128, 128), palette_for(e),
                     glyph_for(e["slug"], e["systems"]))
        save(img, os.path.join(SRC, "Texture", "items", e["slug"] + ".png"))

    by_slug = {e["slug"]: e for e in entries}
    for cover in parse_derived_covers():
        entry = by_slug.get(cover)
        palette = palette_for(entry) if entry else PALETTES["general"]
        systems = entry["systems"] if entry else ""
        img = render(cover, (249, 384), palette,
                     glyph_for(cover, systems), card=True)
        save(img, os.path.join(SRC, "Texture", "cards", cover + ".png"))

    # hero skill card covers: hero_<slug>_<slot>, palette by hero flavour
    hero_palettes = {
        "janna": PALETTES["support"], "ahri": PALETTES["magical"],
        "pyke": PALETTES["general"], "kindred": PALETTES["general"],
        "jhin": PALETTES["physical"],
    }
    hero_glyphs = {
        ("janna", "q"): "wings", ("janna", "w"): "cloak",
        ("janna", "e"): "shield", ("janna", "r"): "heart",
        ("ahri", "q"): "orb", ("ahri", "w"): "heart",
        ("ahri", "e"): "flame", ("ahri", "r"): "star",
        ("pyke", "q"): "claw", ("pyke", "w"): "moon",
        ("pyke", "e"): "chain", ("pyke", "r"): "drop",
        ("kindred", "q"): "bow", ("kindred", "w"): "claw",
        ("kindred", "e"): "mask", ("kindred", "r"): "heart",
        ("jhin", "q"): "orb", ("jhin", "w"): "star",
        ("jhin", "e"): "flame", ("jhin", "r"): "sword",
    }
    for hero, palette in hero_palettes.items():
        for slot in "qwer":
            slug = f"hero_{hero}_{slot}"
            img = render(slug, (249, 384), palette,
                         hero_glyphs[(hero, slot)], card=True)
            save(img, os.path.join(SRC, "Texture", "cards", slug + ".png"))

    print(f"written={written} skipped(existing)={skipped}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

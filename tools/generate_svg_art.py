#!/usr/bin/env python3
"""Parametric SVG sources for Godfather AIO's generated art.

Li approved (2026-12-09): SVG is the source format for our generated
art, rasterized to PNG at build time (tools/rasterize_svg.py), zero
runtime dependency — the game only ever sees PNGs.

This script emits one .svg per generated texture under tools/svg/,
mirroring the Texture layout, plus tools/svg/manifest.json mapping
each SVG to its PNG destination + size. The art is the same original
geometric/iconographic design as the PIL generators
(generate_item_icons.py / generate_hero_presentation.py), whose
palettes, glyph choice, registry parsing and hero data are imported
here so the SVG set cannot drift from the code. Glyph geometry is
ported 1:1 from the PIL glyph functions into SVG elements.

Coverage (generated art only — user-supplied art is never touched):
  items/    62 hero-only item icons + 18 exclusive icons   128x128
  cards/    72 hero skill covers + 9 derived covers        249x384
  heroes/   18 hero presentation textures                  512x512
  trait     Trait_AioVerifyCard                            256x256

Not covered (user-supplied, protected): 31 LoL-Equipment item icons,
5 derived covers (devout/inspiring_speech/interfere/make_sacrifices/
speed_bonus), status textures, portraits, Live FX/audio/music.

Deterministic per slug; re-runs are byte-stable. Existing SVGs are
rewritten (they are generated sources); PNGs are rasterize_svg.py's
job and are never overwritten there without --force.
"""
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_item_icons import (  # noqa: E402
    PALETTES, glyph_for, palette_for, parse_derived_covers,
    parse_registry, seed_of)
from generate_hero_presentation import EXCLUSIVE_GLYPHS, HEROES  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SVG_ROOT = os.path.join(ROOT, "tools", "svg")
WHITE = (245, 245, 250)
USER_SUPPLIED_COVERS = {"devout", "inspiring_speech", "interfere",
                        "make_sacrifices", "speed_bonus"}


def hx(c):
    return "#%02x%02x%02x" % c


def n(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


# --- SVG element helpers -------------------------------------------------

def poly(pts, fill=None, stroke=None, sw=None, opacity=None):
    p = " ".join(f"{n(x)},{n(y)}" for x, y in pts)
    a = f'points="{p}" fill="{hx(fill) if fill else "none"}"'
    if stroke:
        a += f' stroke="{hx(stroke)}" stroke-width="{n(sw or 2)}"'
        a += ' stroke-linejoin="round"'
    if opacity is not None:
        a += f' opacity="{opacity}"'
    return f"<polygon {a}/>"


def circ(cx, cy, r, fill=None, stroke=None, sw=None, opacity=None):
    a = f'cx="{n(cx)}" cy="{n(cy)}" r="{n(r)}"'
    a += f' fill="{hx(fill) if fill else "none"}"'
    if stroke:
        a += f' stroke="{hx(stroke)}" stroke-width="{n(sw or 2)}"'
    if opacity is not None:
        a += f' opacity="{opacity}"'
    return f"<circle {a}/>"


def ell(cx, cy, rx, ry, fill=None, stroke=None, sw=None, opacity=None):
    a = f'cx="{n(cx)}" cy="{n(cy)}" rx="{n(rx)}" ry="{n(ry)}"'
    a += f' fill="{hx(fill) if fill else "none"}"'
    if stroke:
        a += f' stroke="{hx(stroke)}" stroke-width="{n(sw or 2)}"'
    if opacity is not None:
        a += f' opacity="{opacity}"'
    return f"<ellipse {a}/>"


def line(x1, y1, x2, y2, stroke, sw, opacity=None):
    a = (f'x1="{n(x1)}" y1="{n(y1)}" x2="{n(x2)}" y2="{n(y2)}" '
         f'stroke="{hx(stroke)}" stroke-width="{n(sw)}" '
         f'stroke-linecap="round"')
    if opacity is not None:
        a += f' opacity="{opacity}"'
    return f"<line {a}/>"


def rect(x, y, w, h, fill=None, stroke=None, sw=None, opacity=None):
    a = f'x="{n(x)}" y="{n(y)}" width="{n(w)}" height="{n(h)}"'
    a += f' fill="{hx(fill) if fill else "none"}"'
    if stroke:
        a += f' stroke="{hx(stroke)}" stroke-width="{n(sw or 2)}"'
    if opacity is not None:
        a += f' opacity="{opacity}"'
    return f"<rect {a}/>"


def _arc_pt(cx, cy, rx, ry, deg):
    a = math.radians(deg)
    return cx + rx * math.cos(a), cy + ry * math.sin(a)


def pieslice(cx, cy, rx, ry, start, end, fill, stroke=None, sw=None):
    """PIL pieslice semantics: degrees from 3 o'clock, clockwise."""
    x1, y1 = _arc_pt(cx, cy, rx, ry, start)
    x2, y2 = _arc_pt(cx, cy, rx, ry, end)
    large = 1 if (end - start) % 360 > 180 else 0
    d = (f"M{n(cx)},{n(cy)} L{n(x1)},{n(y1)} "
         f"A{n(rx)},{n(ry)} 0 {large} 1 {n(x2)},{n(y2)} Z")
    a = f'd="{d}" fill="{hx(fill)}"'
    if stroke:
        a += f' stroke="{hx(stroke)}" stroke-width="{n(sw or 2)}"'
    return f"<path {a}/>"


def arc(cx, cy, rx, ry, start, end, stroke, sw):
    x1, y1 = _arc_pt(cx, cy, rx, ry, start)
    x2, y2 = _arc_pt(cx, cy, rx, ry, end)
    large = 1 if (end - start) % 360 > 180 else 0
    d = f"M{n(x1)},{n(y1)} A{n(rx)},{n(ry)} 0 {large} 1 {n(x2)},{n(y2)}"
    return (f'<path d="{d}" fill="none" stroke="{hx(stroke)}" '
            f'stroke-width="{n(sw)}" stroke-linecap="round"/>')


# --- glyphs: SVG ports of generate_item_icons.py glyph geometry ----------
# Each takes (cx, cy, s, accent, white) and returns element strings.

def g_sword(cx, cy, s, a, w):
    return [
        poly([(cx+s*.42, cy-s*.48), (cx+s*.48, cy-s*.42),
              (cx-s*.18, cy+s*.24), (cx-s*.30, cy+s*.12)], w, a, s*.03),
        line(cx-s*.38, cy+s*.02, cx-s*.02, cy+s*.38, a, max(3, s*.09)),
        line(cx-s*.22, cy+s*.22, cx-s*.42, cy+s*.42, a, max(3, s*.10)),
        circ(cx-s*.42, cy+s*.42, s*.08, a)]


def g_shield(cx, cy, s, a, w):
    pts = [(cx, cy-s*.48), (cx+s*.40, cy-s*.34), (cx+s*.40, cy+s*.08),
           (cx, cy+s*.50), (cx-s*.40, cy+s*.08), (cx-s*.40, cy-s*.34)]
    inner = [(cx, cy-s*.34), (cx+s*.27, cy-s*.24), (cx+s*.27, cy+s*.05),
             (cx, cy+s*.34), (cx-s*.27, cy+s*.05), (cx-s*.27, cy-s*.24)]
    return [poly(pts, a, w, s*.03),
            poly(inner, None, w, max(2, s*.05))]


def g_flame(cx, cy, s, a, w):
    return [
        poly([(cx, cy-s*.52), (cx+s*.30, cy-s*.05), (cx+s*.38, cy+s*.28),
              (cx+s*.15, cy+s*.48), (cx-s*.15, cy+s*.48),
              (cx-s*.38, cy+s*.28), (cx-s*.28, cy-s*.02)],
             (255, 140, 40), a, s*.03),
        poly([(cx, cy-s*.12), (cx+s*.18, cy+s*.20), (cx+s*.08, cy+s*.44),
              (cx-s*.08, cy+s*.44), (cx-s*.18, cy+s*.20)],
             (255, 215, 110))]


def g_orb(cx, cy, s, a, w):
    return [
        circ(cx, cy, s*.42, a, w, max(2, s*.05)),
        ell(cx-s*.14, cy-s*.22, s*.12, s*.12, w),
        arc(cx, cy+s*.04, s*.52, s*.24, 15, 165, w, max(2, s*.06))]


def g_crown(cx, cy, s, a, w):
    out = [poly([(cx-s*.46, cy+s*.34), (cx-s*.46, cy-s*.18),
                 (cx-s*.20, cy+s*.06), (cx, cy-s*.42),
                 (cx+s*.20, cy+s*.06), (cx+s*.46, cy-s*.18),
                 (cx+s*.46, cy+s*.34)], (245, 200, 70), a, s*.03),
           rect(cx-s*.46, cy+s*.34, s*.92, s*.12, a)]
    for dx in (-.28, 0, .28):
        out.append(circ(cx+s*dx, cy+s*.18, s*.06, w))
    return out


def g_claw(cx, cy, s, a, w):
    out = []
    for i, dx in enumerate((-.30, 0, .30)):
        top = cy - s*(.34 + (0.14 if i == 1 else 0))
        out.append(poly([(cx+s*dx-s*.09, top), (cx+s*dx+s*.09, top),
                         (cx+s*(dx-.16), cy+s*.46)], w, a, s*.03))
    return out


def g_axe(cx, cy, s, a, w):
    return [line(cx-s*.34, cy+s*.46, cx+s*.22, cy-s*.30, a,
                 max(3, s*.11)),
            pieslice(cx+s*.285, cy-s*.18, s*.335, s*.34, -95, 55, w, a,
                     s*.03)]


def g_bow(cx, cy, s, a, w):
    return [arc(cx-s*.11, cy, s*.41, s*.52, -75, 75, a, max(3, s*.09)),
            line(cx-s*.10, cy-s*.50, cx-s*.10, cy+s*.50, w, 2),
            line(cx-s*.34, cy, cx+s*.44, cy, w, max(2, s*.06)),
            poly([(cx+s*.52, cy), (cx+s*.34, cy-s*.10),
                  (cx+s*.34, cy+s*.10)], a)]


def g_staff(cx, cy, s, a, w):
    return [line(cx-s*.18, cy+s*.48, cx+s*.10, cy-s*.22, a,
                 max(3, s*.10))] + g_orb(cx+s*.16, cy-s*.34, s*.42, a, w)


def g_helm(cx, cy, s, a, w):
    return [pieslice(cx, cy-s*.06, s*.42, s*.42, 180, 360, a, w, s*.03),
            rect(cx-s*.42, cy-s*.06, s*.84, s*.48, a, w, s*.03),
            rect(cx-s*.30, cy+s*.08, s*.60, s*.10, (20, 20, 28)),
            poly([(cx, cy-s*.62), (cx+s*.10, cy-s*.40),
                  (cx-s*.10, cy-s*.40)], w)]


def g_cloak(cx, cy, s, a, w):
    return [poly([(cx, cy-s*.48), (cx+s*.34, cy-s*.28),
                  (cx+s*.46, cy+s*.46), (cx+s*.16, cy+s*.34),
                  (cx, cy+s*.48), (cx-s*.16, cy+s*.34),
                  (cx-s*.46, cy+s*.46), (cx-s*.34, cy-s*.28)], a, w, s*.03),
            circ(cx, cy-s*.30, s*.10, w)]


def g_chain(cx, cy, s, a, w):
    out = []
    for i in range(4):
        x = cx - s*.36 + i*s*.24
        y = cy + (s*.14 if i % 2 else -s*.14)
        out.append(ell(x, y, s*.17, s*.13, None, w, max(3, s*.08)))
    return out


def g_hourglass(cx, cy, s, a, w):
    return [poly([(cx-s*.32, cy-s*.44), (cx+s*.32, cy-s*.44),
                  (cx+s*.08, cy), (cx+s*.32, cy+s*.44),
                  (cx-s*.32, cy+s*.44), (cx-s*.08, cy)],
                 None, w, max(2, s*.06)),
            poly([(cx-s*.20, cy+s*.40), (cx+s*.20, cy+s*.40),
                  (cx, cy+s*.08)], (245, 200, 70)),
            rect(cx-s*.38, cy-s*.52, s*.76, s*.08, a),
            rect(cx-s*.38, cy+s*.44, s*.76, s*.08, a)]


def g_heart(cx, cy, s, a, w):
    return [poly([(cx, cy+s*.48), (cx-s*.46, cy-s*.02),
                  (cx-s*.30, cy-s*.36), (cx, cy-s*.14),
                  (cx+s*.30, cy-s*.36), (cx+s*.46, cy-s*.02)],
                 (220, 60, 80), w, s*.03)]


def g_star(cx, cy, s, a, w):
    pts = []
    for i in range(10):
        r = s*(.50 if i % 2 == 0 else .22)
        ang = -math.pi/2 + i*math.pi/5
        pts.append((cx + r*math.cos(ang), cy + r*math.sin(ang)))
    return [poly(pts, (245, 215, 110), a, s*.03)]


def g_moon(cx, cy, s, a, w):
    return [pieslice(cx, cy, s*.44, s*.48, 60, 300, (240, 235, 200), a,
                     s*.03)] + g_star(cx+s*.30, cy-s*.30, s*.30, a, w)


def g_lightning(cx, cy, s, a, w):
    return [poly([(cx+s*.14, cy-s*.52), (cx-s*.30, cy+s*.10),
                  (cx-s*.02, cy+s*.10), (cx-s*.16, cy+s*.52),
                  (cx+s*.32, cy-s*.14), (cx+s*.02, cy-s*.14)],
                 (255, 225, 90), a, s*.03)]


def g_leaf(cx, cy, s, a, w):
    return [poly([(cx+s*.44, cy-s*.48), (cx+s*.40, cy+s*.10),
                  (cx+s*.05, cy+s*.42), (cx-s*.40, cy+s*.40),
                  (cx-s*.38, cy-s*.05), (cx-s*.05, cy-s*.40)],
                 (80, 190, 110), w, s*.03),
            line(cx-s*.34, cy+s*.40, cx+s*.38, cy-s*.42, w,
                 max(2, s*.05))]


def g_drop(cx, cy, s, a, w):
    return [poly([(cx, cy-s*.52), (cx+s*.34, cy+s*.08),
                  (cx+s*.20, cy+s*.42), (cx-s*.20, cy+s*.42),
                  (cx-s*.34, cy+s*.08)], (200, 40, 60), w, s*.03),
            ell(cx-s*.09, cy+s*.11, s*.07, s*.09, w)]


def g_ring(cx, cy, s, a, w):
    return [ell(cx, cy+s*.09, s*.36, s*.37, None, (245, 200, 70),
                max(4, s*.14)),
            poly([(cx, cy-s*.52), (cx+s*.20, cy-s*.30), (cx, cy-s*.12),
                  (cx-s*.20, cy-s*.30)], a, w, s*.03)]


def g_book(cx, cy, s, a, w):
    out = [poly([(cx, cy-s*.30), (cx+s*.42, cy-s*.42),
                 (cx+s*.42, cy+s*.36), (cx, cy+s*.24),
                 (cx-s*.42, cy+s*.36), (cx-s*.42, cy-s*.42)], a, w, s*.03),
           line(cx, cy-s*.30, cx, cy+s*.24, w, 3)]
    for i in range(3):
        y = cy - s*.18 + i*s*.16
        out.append(line(cx-s*.32, y, cx-s*.08, y-s*.04, w, 2))
        out.append(line(cx+s*.08, y-s*.04, cx+s*.32, y, w, 2))
    return out


def g_mask(cx, cy, s, a, w):
    out = [poly([(cx-s*.42, cy-s*.36), (cx+s*.42, cy-s*.36),
                 (cx+s*.34, cy+s*.20), (cx, cy+s*.50),
                 (cx-s*.34, cy+s*.20)], a, w, s*.03)]
    for dx in (-.20, .20):
        out.append(ell(cx+s*dx, cy-s*.08, s*.09, s*.06, (20, 20, 28)))
    return out


def g_wings(cx, cy, s, a, w):
    out = []
    for sign in (-1, 1):
        for i in range(3):
            y = cy - s*.28 + i*s*.24
            out.append(poly([(cx, y), (cx+sign*s*.50, y-s*.16),
                             (cx+sign*s*.42, y+s*.10)], a, w, s*.03))
    out.append(ell(cx, cy+s*.03, s*.10, s*.37, w, a, s*.03))
    return out


def g_eye(cx, cy, s, a, w):
    """Verify-card trait: watching eye + check (original design)."""
    return [poly([(cx-s*.50, cy), (cx-s*.20, cy-s*.34), (cx+s*.20, cy-s*.34),
                  (cx+s*.50, cy), (cx+s*.20, cy+s*.34),
                  (cx-s*.20, cy+s*.34)], w, a, s*.04),
            circ(cx, cy, s*.20, a, w, s*.03),
            circ(cx, cy, s*.09, (20, 20, 28)),
            line(cx-s*.14, cy+s*.44, cx-s*.02, cy+s*.56, a, s*.07),
            line(cx-s*.02, cy+s*.56, cx+s*.22, cy+s*.34, a, s*.07)]


GLYPHS = {
    "sword": g_sword, "shield": g_shield, "flame": g_flame, "orb": g_orb,
    "crown": g_crown, "claw": g_claw, "axe": g_axe, "bow": g_bow,
    "staff": g_staff, "helm": g_helm, "cloak": g_cloak, "chain": g_chain,
    "hourglass": g_hourglass, "heart": g_heart, "star": g_star,
    "moon": g_moon, "lightning": g_lightning, "leaf": g_leaf,
    "drop": g_drop, "ring": g_ring, "book": g_book, "mask": g_mask,
    "wings": g_wings, "eye": g_eye,
}

# hero skill-card glyphs per slot (q/w/e/r); first five heroes keep the
# Phase 5D choices, the rest are themed to each hero's kit.
HERO_CARD_GLYPHS = {
    "janna": "wings cloak shield heart", "ahri": "orb heart flame star",
    "pyke": "claw moon chain drop", "kindred": "bow claw mask heart",
    "jhin": "orb star flame sword", "camille": "sword chain shield star",
    "kayn": "claw moon axe drop", "thresh": "chain orb shield heart",
    "zed": "mask moon sword star", "evelynn": "heart claw moon drop",
    "anivia": "wings star shield orb", "qiyana": "leaf ring sword star",
    "viego": "crown sword drop heart", "kaisa": "orb star wings lightning",
    "aphelios": "moon star orb lightning", "yone": "mask sword moon star",
    "shuangjin": "flame shield orb star", "essa": "sword claw drop crown",
}


# --- scene composition (mirrors the PIL render functions) ----------------

def frame(w, h, accent):
    dim = tuple(c // 2 for c in accent)
    out = [rect(2, 2, w-4, h-4, None, accent, max(2, w//64)),
           rect(7, 7, w-14, h-14, None, dim, 1)]
    r = max(3, w//32)
    for cx, cy in [(10, 10), (w-11, 10), (10, h-11), (w-11, h-11)]:
        out.append(circ(cx, cy, r, accent))
    return out


def motes(slug, w, h, accent, count):
    seed = seed_of(slug)
    out = []
    for i in range(count):
        x = (seed >> (i % 16)) % w
        y = (seed >> ((i * 3) % 16)) % h
        r = 1 + ((seed >> (i % 8)) % 3)
        out.append(circ(x, y, r, accent, opacity="0.27"))
    return out


def rays(w, h, accent, seed):
    cx, cy = w/2, h/2
    dim = tuple(c // 3 for c in accent)
    out = []
    for i in range(12):
        ang = (seed % 360) * math.pi/180 + i*math.pi/6
        r1, r2 = w*0.30, w*0.48
        out.append(line(cx+r1*math.cos(ang), cy+r1*math.sin(ang),
                        cx+r2*math.cos(ang), cy+r2*math.sin(ang),
                        dim, max(2, w//128)))
    for frac in (0.34, 0.42):
        out.append(circ(cx, cy, w*frac, None, dim, max(2, w//170)))
    return out


def svg_document(slug, size, palette, glyph_name, kind):
    """kind: icon | card | hero | exclusive | trait"""
    w, h = size
    top, bottom, accent = palette
    body = []
    if kind == "hero":
        body += rays(w, h, accent, seed_of(slug))
        body += GLYPHS[glyph_name](w/2, h/2, w*0.62, accent, WHITE)
    elif kind == "exclusive":
        body += rays(w, h, accent, seed_of(slug))
        body += GLYPHS[glyph_name](w/2, h/2, w*0.62, accent, WHITE)
    else:
        card = kind == "card"
        body += motes(slug, w, h, accent, 14 if card else 8)
        cx, cy = w/2, h*(0.42 if card else 0.50)
        s = min(w, h)*(0.78 if card else 0.72)
        body.append(circ(cx, cy, s*.58, None, accent, max(2, w//64),
                         opacity="0.43"))
        body += GLYPHS[glyph_name](cx, cy, s, accent, WHITE)
        if card:
            band_y = h - int(h*0.16)
            body.append(rect(8, band_y, w-16, h-9-band_y, (10, 12, 20),
                             accent, 2, opacity="0.92"))
            for i in range(3):
                x = w/2 + (i-1)*w*0.16
                y = band_y + h*0.08
                r = w*0.035
                body.append(poly([(x, y-r), (x+r, y), (x, y+r), (x-r, y)],
                                 accent))
    body += frame(w, h, accent)
    if kind == "exclusive":
        s = w*0.30
        body += GLYPHS["crown"](w - s*0.62, s*0.62, s, accent, WHITE)
    glow = tuple(min(255, c + 26) for c in accent)
    return (
        '<?xml version="1.0" encoding="UTF-8"?>\n'
        f'<!-- Godfather AIO generated art: {slug} ({kind}). '
        'Source: tools/generate_svg_art.py; rasterize: '
        'tools/rasterize_svg.py. Original geometric design, no text. -->\n'
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" '
        f'height="{h}" viewBox="0 0 {w} {h}">\n'
        '<defs>\n'
        '<linearGradient id="bg" x1="0" y1="0" x2="0" y2="1">'
        f'<stop offset="0" stop-color="{hx(top)}"/>'
        f'<stop offset="1" stop-color="{hx(bottom)}"/>'
        '</linearGradient>\n'
        '<radialGradient id="glow" cx="0.5" cy="0.5" r="0.72">'
        f'<stop offset="0" stop-color="{hx(glow)}" stop-opacity="0.30"/>'
        f'<stop offset="1" stop-color="{hx(glow)}" stop-opacity="0"/>'
        '</radialGradient>\n</defs>\n'
        f'<rect x="0" y="0" width="{w}" height="{h}" fill="url(#bg)"/>\n'
        f'<rect x="0" y="0" width="{w}" height="{h}" fill="url(#glow)"/>\n'
        + "\n".join(body) + "\n</svg>\n")


def collect_jobs():
    """(slug, size, palette, glyph, kind, svg_rel, png_rel)"""
    jobs = []
    entries = parse_registry()
    by_slug = {e["slug"]: e for e in entries}
    for e in entries:
        if e["source"] != "hero-battleground":
            continue
        slug = e["slug"]
        jobs.append((slug, (128, 128), palette_for(e),
                     glyph_for(slug, e["systems"]), "icon",
                     f"items/{slug}.svg",
                     f"src/GodfatherAio/Texture/items/{slug}.png"))
    for slug, (glyph, palette) in sorted(HEROES.items()):
        jobs.append((slug, (512, 512), palette, glyph, "hero",
                     f"heroes/{slug}.svg",
                     f"src/GodfatherAio/Texture/heroes/{slug}.png"))
        jobs.append((f"exclusive_{slug}", (128, 128), palette,
                     EXCLUSIVE_GLYPHS[slug], "exclusive",
                     f"items/exclusive_{slug}.svg",
                     f"src/GodfatherAio/Texture/items/exclusive_{slug}.png"))
        glyphs = HERO_CARD_GLYPHS[slug].split()
        for slot, g in zip("qwer", glyphs):
            name = f"hero_{slug}_{slot}"
            jobs.append((name, (249, 384), palette, g, "card",
                         f"cards/{name}.svg",
                         f"src/GodfatherAio/Texture/cards/{name}.png"))
    for cover in parse_derived_covers():
        if cover in USER_SUPPLIED_COVERS:
            continue
        entry = by_slug.get(cover)
        palette = palette_for(entry) if entry else PALETTES["general"]
        systems = entry["systems"] if entry else ""
        jobs.append((cover, (249, 384), palette,
                     glyph_for(cover, systems), "card",
                     f"cards/{cover}.svg",
                     f"src/GodfatherAio/Texture/cards/{cover}.png"))
    jobs.append(("Trait_AioVerifyCard", (256, 256), PALETTES["general"],
                 "eye", "trait", "Trait_AioVerifyCard.svg",
                 "src/GodfatherAio/Texture/Trait_AioVerifyCard.png"))
    # dedupe by destination (Kayn form-choice cards reuse hero covers)
    seen, unique = set(), []
    for job in jobs:
        if job[5] not in seen:
            seen.add(job[5])
            unique.append(job)
    return unique


def main():
    jobs = collect_jobs()
    manifest = {
        "generated_by": "tools/generate_svg_art.py",
        "note": ("SVG sources for Godfather AIO generated art. "
                 "Rasterize with tools/rasterize_svg.py at build time; "
                 "the game only loads PNGs. User-supplied art is not "
                 "listed here and must never be overwritten."),
        "entries": [],
    }
    total = 0
    for slug, size, palette, glyph, kind, svg_rel, png_rel in jobs:
        doc = svg_document(slug, size, palette, glyph, kind)
        path = os.path.join(SVG_ROOT, svg_rel)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(doc)
        total += len(doc.encode())
        manifest["entries"].append({
            "slug": slug, "kind": kind, "glyph": glyph,
            "svg": f"tools/svg/{svg_rel}", "png": png_rel,
            "width": size[0], "height": size[1]})
    manifest["entries"].sort(key=lambda e: e["svg"])
    with open(os.path.join(SVG_ROOT, "manifest.json"), "w",
              encoding="utf-8") as f:
        json.dump(manifest, f, indent=1, ensure_ascii=False)
        f.write("\n")
    from collections import Counter
    counts = Counter(j[4] for j in jobs)
    print(f"wrote {len(jobs)} SVGs ({total} bytes) to tools/svg/: "
          + ", ".join(f"{k}={v}" for k, v in sorted(counts.items())))
    print("manifest: tools/svg/manifest.json")
    return 0


if __name__ == "__main__":
    sys.exit(main())

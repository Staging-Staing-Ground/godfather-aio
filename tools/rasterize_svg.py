#!/usr/bin/env python3
"""Rasterize Godfather AIO SVG art sources to PNG at build time.

Reads tools/svg/manifest.json (written by generate_svg_art.py) and
renders each SVG to its PNG destination at the manifest size.
Zero runtime dependency: this runs on the build machine only; the
game loads plain PNGs.

Safety: only manifest entries are ever written, so user-supplied art
(31 item icons, 5 card covers, status textures, portraits) cannot be
overwritten. Existing PNGs are skipped unless --force.

Backends, in order:
  1. cairosvg (system install, or vendored tools/.pylibs if present)
  2. rsvg-convert CLI
  3. inkscape CLI
  4. built-in PIL subset rasterizer (supports exactly the element set
     generate_svg_art.py emits: rect/circle/ellipse/polygon/line/path
     with M/L/A/Z, linear+radial gradients, opacity; 4x supersampled)
Force one with --backend. Check availability with --check.

Usage:
  rasterize_svg.py [--force] [--only KIND] [--out-dir DIR]
                   [--backend NAME] [--check] [--list]
--out-dir renders to DIR/<png path relative to src/GodfatherAio/Texture>
for comparison without touching the real Texture tree.
"""
import argparse
import json
import math
import os
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MANIFEST = os.path.join(ROOT, "tools", "svg", "manifest.json")
PYLIBS = os.path.join(ROOT, "tools", ".pylibs")


def load_cairosvg():
    try:
        import cairosvg
        return cairosvg
    except ImportError:
        pass
    if os.path.isdir(PYLIBS) and PYLIBS not in sys.path:
        sys.path.insert(0, PYLIBS)
        try:
            import cairosvg
            return cairosvg
        except ImportError:
            return None
    return None


def backend_status():
    return {
        "cairosvg": load_cairosvg() is not None,
        "rsvg-convert": shutil.which("rsvg-convert") is not None,
        "inkscape": shutil.which("inkscape") is not None,
        "pil-subset": True,
    }


def render_cairosvg(svg_path, png_path, w, h):
    cairosvg = load_cairosvg()
    cairosvg.svg2png(url=svg_path, write_to=png_path,
                     output_width=w, output_height=h)


def render_rsvg(svg_path, png_path, w, h):
    subprocess.run(["rsvg-convert", "-w", str(w), "-h", str(h),
                    "-o", png_path, svg_path], check=True)


def render_inkscape(svg_path, png_path, w, h):
    subprocess.run(["inkscape", svg_path, "--export-type=png",
                    f"--export-filename={png_path}",
                    f"--export-width={w}", f"--export-height={h}"],
                   check=True, capture_output=True)


# --- PIL subset fallback --------------------------------------------------
# Supports only what generate_svg_art.py emits. Supersamples 4x.

def _color(v, opacity=1.0):
    if v is None or v == "none":
        return None
    if v == "black":
        return (0, 0, 0, int(255 * opacity))
    if v == "white":
        return (255, 255, 255, int(255 * opacity))
    v = v.lstrip("#")
    r, g, b = (int(v[i:i+2], 16) for i in (0, 2, 4))
    return (r, g, b, int(255 * opacity))


def _path_points(d):
    """M/L/A/Z path -> polygon points (arc sampled)."""
    import re
    toks = re.findall(r"[MLAZ]|-?\d*\.?\d+", d.replace(",", " "))
    pts, i, cur = [], 0, (0.0, 0.0)
    while i < len(toks):
        cmd = toks[i]
        i += 1
        if cmd == "M":
            cur = (float(toks[i]), float(toks[i+1]))
            i += 2
            pts.append(cur)
        elif cmd == "L":
            cur = (float(toks[i]), float(toks[i+1]))
            i += 2
            pts.append(cur)
        elif cmd == "A":
            rx, ry = float(toks[i]), float(toks[i+1])
            large, sweep = int(toks[i+3]), int(toks[i+4])
            x2, y2 = float(toks[i+5]), float(toks[i+6])
            i += 7
            x1, y1 = cur
            # centre of ellipse through both points (axis-aligned)
            mx, my = (x1+x2)/2, (y1+y2)/2
            dx, dy = (x1-x2)/2, (y1-y2)/2
            lam = (dx*dx)/(rx*rx) + (dy*dy)/(ry*ry)
            if lam > 1:
                rx *= math.sqrt(lam)
                ry *= math.sqrt(lam)
            num = rx*rx*ry*ry - rx*rx*dy*dy - ry*ry*dx*dx
            den = rx*rx*dy*dy + ry*ry*dx*dx
            co = math.sqrt(max(0.0, num/den)) if den else 0.0
            if large == sweep:
                co = -co
            cx = mx + co*rx*dy/ry
            cy = my - co*ry*dx/rx
            a1 = math.atan2((y1-cy)/ry, (x1-cx)/rx)
            a2 = math.atan2((y2-cy)/ry, (x2-cx)/rx)
            da = a2 - a1
            if sweep and da < 0:
                da += 2*math.pi
            if not sweep and da > 0:
                da -= 2*math.pi
            steps = max(8, int(abs(da) * 24))
            for k in range(1, steps+1):
                a = a1 + da*k/steps
                pts.append((cx + rx*math.cos(a), cy + ry*math.sin(a)))
            cur = (x2, y2)
        elif cmd == "Z":
            pass
        else:
            raise ValueError(f"unsupported path command {cmd!r}")
    return pts


def render_pil(svg_path, png_path, w, h, ss=4):
    from PIL import Image, ImageDraw
    tree = ET.parse(svg_path)
    root = tree.getroot()
    ns = "{http://www.w3.org/2000/svg}"
    grads = {}
    for g in root.iter():
        if g.tag in (ns+"linearGradient", ns+"radialGradient"):
            stops = [(float(s.get("offset")),
                      _color(s.get("stop-color"),
                             float(s.get("stop-opacity", 1))))
                     for s in g]
            grads[g.get("id")] = (g.tag[len(ns):], stops)
    img = Image.new("RGBA", (w*ss, h*ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")

    def fill_of(el, opacity):
        f = el.get("fill", "black")
        if f.startswith("url(#"):
            return ("grad", f[5:-1])
        return _color(f, opacity)

    def gradient_image(gid):
        kind, stops = grads[gid]

        def at(t):
            for (o1, c1), (o2, c2) in zip(stops, stops[1:]):
                if o1 <= t <= o2:
                    k = 0 if o2 == o1 else (t-o1)/(o2-o1)
                    return tuple(int(c1[i]+(c2[i]-c1[i])*k)
                                 for i in range(4))
            return stops[-1][1]

        if kind == "linearGradient":
            strip = Image.new("RGBA", (1, 256))
            strip.putdata([at(y/255) for y in range(256)])
            return strip.resize((w*ss, h*ss))
        small = Image.new("RGBA", (128, 128))
        small.putdata([at(min(1.0, math.hypot((x/127-0.5)/0.72,
                                              (y/127-0.5)/0.72)))
                       for y in range(128) for x in range(128)])
        return small.resize((w*ss, h*ss), Image.BILINEAR)

    def S(v):
        return float(v)*ss

    for el in root:
        tag = el.tag[len(ns):] if el.tag.startswith(ns) else el.tag
        if tag == "defs":
            continue
        opacity = float(el.get("opacity", 1))
        fill = fill_of(el, opacity)
        stroke = _color(el.get("stroke"), opacity)
        sw = max(1, int(float(el.get("stroke-width", 1))*ss))
        if tag == "rect":
            box = [S(el.get("x")), S(el.get("y")),
                   S(float(el.get("x"))+float(el.get("width"))),
                   S(float(el.get("y"))+float(el.get("height")))]
            if isinstance(fill, tuple) and fill and fill[0] == "grad":
                img.alpha_composite(gradient_image(fill[1]))
                d = ImageDraw.Draw(img, "RGBA")
            else:
                d.rectangle(box, fill=fill, outline=stroke, width=sw)
        elif tag == "circle":
            cx, cy, r = S(el.get("cx")), S(el.get("cy")), S(el.get("r"))
            d.ellipse([cx-r, cy-r, cx+r, cy+r], fill=fill,
                      outline=stroke, width=sw)
        elif tag == "ellipse":
            cx, cy = S(el.get("cx")), S(el.get("cy"))
            rx, ry = S(el.get("rx")), S(el.get("ry"))
            d.ellipse([cx-rx, cy-ry, cx+rx, cy+ry], fill=fill,
                      outline=stroke, width=sw)
        elif tag == "polygon":
            pts = [(float(p.split(",")[0])*ss, float(p.split(",")[1])*ss)
                   for p in el.get("points").split()]
            d.polygon(pts, fill=fill)
            if stroke:
                d.line(pts+[pts[0]], fill=stroke, width=sw, joint="curve")
        elif tag == "line":
            d.line([S(el.get("x1")), S(el.get("y1")),
                    S(el.get("x2")), S(el.get("y2"))],
                   fill=stroke, width=sw)
        elif tag == "path":
            pts = [(x*ss, y*ss) for x, y in _path_points(el.get("d"))]
            if fill:
                d.polygon(pts, fill=fill)
            if stroke:
                d.line(pts, fill=stroke, width=sw, joint="curve")
        else:
            raise ValueError(f"unsupported element {tag!r}")
    img = img.resize((w, h), Image.LANCZOS)
    img.save(png_path, "PNG", optimize=True)


RENDERERS = {"cairosvg": render_cairosvg, "rsvg-convert": render_rsvg,
             "inkscape": render_inkscape, "pil-subset": render_pil}


def optimize_png(png_path, colors):
    """Palette-quantize: smooth SVG gradients otherwise bloat PNGs ~3x
    vs the old PIL art. 128 colours is visually near-lossless for this flat
    geometric art; --colors 0 disables. Art is opaque, so RGB is safe."""
    if not colors:
        return
    try:
        from PIL import Image
    except ImportError:
        return
    im = Image.open(png_path).convert("RGB")
    im.quantize(colors=colors, method=Image.MEDIANCUT).save(
        png_path, "PNG", optimize=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true",
                    help="overwrite existing PNGs (manifest entries only)")
    ap.add_argument("--only", help="only this kind: icon/card/hero/"
                                   "exclusive/trait")
    ap.add_argument("--out-dir",
                    help="render under DIR instead of the Texture tree")
    ap.add_argument("--backend", choices=sorted(RENDERERS))
    ap.add_argument("--colors", type=int, default=128,
                    help="palette size for PNG optimization (0=off; "
                         "128 default, 256 for max quality)")
    ap.add_argument("--check", action="store_true",
                    help="report backend availability and exit")
    ap.add_argument("--list", action="store_true",
                    help="list manifest entries and exit")
    args = ap.parse_args()

    status = backend_status()
    if args.check:
        for name, ok in status.items():
            print(f"{name}: {'available' if ok else 'not available'}")
        return 0
    backend = args.backend or next(
        k for k in ("cairosvg", "rsvg-convert", "inkscape", "pil-subset")
        if status[k])
    if not status[backend]:
        print(f"backend {backend} not available", file=sys.stderr)
        return 2

    manifest = json.load(open(MANIFEST, encoding="utf-8"))
    entries = manifest["entries"]
    if args.only:
        entries = [e for e in entries if e["kind"] == args.only]
    if args.list:
        for e in entries:
            print(e["kind"], e["svg"], "->", e["png"],
                  f'{e["width"]}x{e["height"]}')
        print(f"{len(entries)} entries")
        return 0

    render = RENDERERS[backend]
    written = skipped = failed = 0
    for e in entries:
        svg_path = os.path.join(ROOT, e["svg"])
        if args.out_dir:
            rel = e["png"].split("Texture/", 1)[1]
            png_path = os.path.join(args.out_dir, rel)
        else:
            png_path = os.path.join(ROOT, e["png"])
        if os.path.exists(png_path) and not args.force:
            skipped += 1
            continue
        os.makedirs(os.path.dirname(png_path), exist_ok=True)
        try:
            render(svg_path, png_path, e["width"], e["height"])
            optimize_png(png_path, args.colors)
            written += 1
        except Exception as ex:  # keep going; report at end
            failed += 1
            print(f"FAIL {e['svg']}: {ex}", file=sys.stderr)
    print(f"backend={backend} written={written} "
          f"skipped(existing)={skipped} failed={failed}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())

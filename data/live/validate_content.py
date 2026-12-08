#!/usr/bin/env python3
"""Validate Godfather AIO Live content JSON (clean-room original lines).

Checks: schema shape, ZH+EN present on every record, unique ids, families
present, placeholders allowlisted (live context) or declared slots, slot
pools non-empty in both languages, all 25 categories present and non-empty,
headline/reaction pools non-empty, fallbacks present.

Usage: python3 validate_content.py [path-to-content.zh-en.json]
Exit 0 = valid, 1 = problems (printed).
"""
import json
import os
import re
import sys

EXPECTED_CATEGORIES = [
    "ambient", "first", "kill", "hot", "carry", "legendary", "multi",
    "damage30", "damage40", "damage50", "tower", "firsttower", "outertower",
    "innertower", "dragon", "dragon_stack", "pioneer", "pioneer_stack",
    "colossus", "colossus_stack", "dragon_soon", "pioneer_soon",
    "colossus_soon", "ace", "shutdown",
]
ALLOWED_PLACEHOLDERS = {"team", "name", "hero", "count", "share", "kills"}
PLACEHOLDER_RE = re.compile(r"\{([A-Za-z0-9_]+)\}")


def check_record(rec, where, problems, seen_ids):
    if not isinstance(rec, dict):
        problems.append(f"{where}: record is not an object")
        return
    rid = rec.get("id")
    if not rid or not isinstance(rid, str):
        problems.append(f"{where}: missing id")
    elif rid in seen_ids:
        problems.append(f"{where}: duplicate id {rid}")
    else:
        seen_ids.add(rid)
    if not rec.get("family"):
        problems.append(f"{where} {rid}: missing family")
    for lang in ("zh", "en"):
        if not rec.get(lang) or not isinstance(rec[lang], str):
            problems.append(f"{where} {rid}: missing {lang} text")
    weight = rec.get("weight", 1.0)
    if not isinstance(weight, (int, float)) or weight <= 0:
        problems.append(f"{where} {rid}: weight must be > 0")
    slots = rec.get("slots", {})
    if not isinstance(slots, dict):
        problems.append(f"{where} {rid}: slots must be an object")
        slots = {}
    for slot_name, pool in slots.items():
        for lang in ("zh", "en"):
            options = pool.get(lang) if isinstance(pool, dict) else None
            if not options or not all(isinstance(o, str) and o for o in options):
                problems.append(f"{where} {rid}: slot {slot_name} needs non-empty {lang} options")
    for lang in ("zh", "en"):
        text = rec.get(lang) or ""
        for ph in PLACEHOLDER_RE.findall(text):
            if ph not in ALLOWED_PLACEHOLDERS and ph not in slots:
                problems.append(f"{where} {rid}: unknown placeholder {{{ph}}} in {lang}")
        if text.count("{") != text.count("}"):
            problems.append(f"{where} {rid}: unbalanced braces in {lang}")


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
        os.path.dirname(os.path.abspath(__file__)), "content.zh-en.json")
    with open(path, encoding="utf-8") as fh:
        doc = json.load(fh)

    problems = []
    seen_ids = set()
    if doc.get("version") != 1:
        problems.append("version must be 1")

    categories = doc.get("categories", {})
    for cat in EXPECTED_CATEGORIES:
        lines = categories.get(cat)
        if not lines:
            problems.append(f"category {cat}: missing or empty")
            continue
        for rec in lines:
            check_record(rec, f"categories.{cat}", problems, seen_ids)
    for cat in categories:
        if cat not in EXPECTED_CATEGORIES:
            problems.append(f"category {cat}: not in the 25-category taxonomy")

    headlines = doc.get("headlines", {})
    if not headlines:
        problems.append("headlines: missing")
    for key, lines in headlines.items():
        if not lines:
            problems.append(f"headlines.{key}: empty")
        for rec in lines or []:
            check_record(rec, f"headlines.{key}", problems, seen_ids)

    reactions = doc.get("reactions", {})
    if not reactions:
        problems.append("reactions: missing")
    for mood, pools in reactions.items():
        for kind in ("base", "chant", "reply"):
            lines = pools.get(kind) if isinstance(pools, dict) else None
            if not lines:
                problems.append(f"reactions.{mood}.{kind}: missing or empty")
                continue
            for rec in lines:
                check_record(rec, f"reactions.{mood}.{kind}", problems, seen_ids)

    fallbacks = doc.get("fallbacks", {})
    for key in ("unknownPlayer", "unknownHero", "unknownTeam"):
        fb = fallbacks.get(key, {})
        if not fb.get("zh") or not fb.get("en"):
            problems.append(f"fallbacks.{key}: needs zh and en")

    total = len(seen_ids)
    if problems:
        print(f"INVALID: {len(problems)} problem(s) in {path}")
        for p in problems:
            print(" -", p)
        return 1
    print(f"VALID: {path} ({total} records, "
          f"{len(categories)} categories, {len(headlines)} headline pools, "
          f"{len(reactions)} reaction moods)")
    return 0


if __name__ == "__main__":
    sys.exit(main())

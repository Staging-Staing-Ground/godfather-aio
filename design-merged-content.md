# Godfather AIO — Merged Content System Design

Date: 2026-12-08. Status: design only, no implementation.
Clean-room: based on `MODLIST_SPEC.md`, `analysis-hero-items.md`, the external
localization JSON of 3309359288, and `hero-catalog.json` of 3798453402.
No reference-mod code was decompiled or copied; names/IDs/counts/mechanic
summaries only. Machine-readable skeletons: `data/items.json`,
`data/heroes.json`.

Decisions inherited: one merged item set; new save + all DLC only; personal
use only; Chinese first + English; parity where documented, more complete
implementation wins conflicts, undocumented gaps designed here for user veto;
**all toggles default ON**; toggle changes apply on new run unless on-the-go
is trivial.

---

## 1. Merged item registry

### 1.1 Counts
- Hero Battleground pool: 80 items. LoL Equipment: 31 entries / 29 lines.
- Overlap: **18**. LoL-Equipment-only: **13 entries / 11 lines**.
- **Merged registry: 93 entries, 91 item lines** (union). Exclusive
  (hero-bound) equipment is a separate registry (§2.4), not counted here.
- All 93 are enumerated with ZH+EN names, source, and per-item decision in
  `data/items.json`. ZH name provenance is flagged per item:
  `lol-equipment` (from 3309359288 localization), `standard` (standard LoL
  ZH name), `designed` (our ZH name for custom items — user veto).

### 1.2 Schema (per entry)
```jsonc
{
  "id": "aio.item.infinity_edge",     // stable, namespaced, never reused
  "line_id": "aio.line.infinity_edge",// transform lines share a line_id
  "transforms_to": null,              // e.g. Manamune -> Muramana
  "name_zh": "无尽之刃", "name_en": "Infinity Edge",
  "name_zh_source": "lol-equipment|standard|designed",
  "source": "hero-battleground|lol-equipment|both",
  "overlap": true,
  "decision": "rationale string (see 1.3)",
  "category": "warrior|crit|mage|defense|support|special", // TBD per item
  "slot_rule": "ordinary|first|third|last|exclusive-adjacent",
  "pool": { "in_rotation": true, "quota_group": "TBD", "version_weight": 1.0 },
  "stats": { },                        // flat stats, filled at implementation
  "hooks": ["damage.dealt","round.start", "..."],   // effect hook points
  "systems": ["mana","ability-haste","move-speed","stacking","support-active"],
  "statuses": ["aio.status.grievous_wounds"],
  "derived_cards": ["aio.card.speed_bonus"],
  "ai_profile": { "weight_by_role": {}, "weight_by_hero_tag": {}, "active_logic": null },
  "icon": "Texture/items/infinity_edge.png",
  "toggle": "Content.Items.infinity_edge",
  "default_on": true
}
```
Rules:
- One registry, one pool, one rotation. Vanilla items join the same pool
  when `Content.Items.IncludeVanilla` is on (original Hero behaviour);
  off = merged LoL set only. Native counts/quotas/version rotation apply
  to the combined pool.
- Max 3 ordinary items, no duplicates (Hero rule), slot locks preserved
  where documented (1st/3rd ordinary slot; Guardian Angel last slot).
- Every effect declares its hooks and damage classification
  (attack / ability / indirect) up front — this is the framework the
  13 ported items must be expressed in, so they don't feel bolted on.
- Statuses and derived cards are first-class registries
  (`data/statuses.json`, `data/cards.json` to be created in Phase 2),
  referenced by ID, never defined inline in item code.

### 1.3 The 18 overlaps — resolution
Default rule (per parity decision): **Hero Battleground implementation
wins** — it is integrated with damage classification, status categories,
AI weights, catalog/loadouts. LoL-Equipment versions retire. Exceptions
where a LoL-Equipment-only *system* is grafted onto the Hero core:

| Item | Resolution |
|---|---|
| Infinity Edge, Bloodthirster, Rabadon's Deathcap, Thornmail, Liandry's Torment, Lord Dominik's Regards, The Collector, Jak'Sho, Overlord's Bloodmail, Black Cleaver, Abyssal Mask | Hero version as-is (clean-room reimplementation). |
| Mejai's Soulstealer | Hero stack core **+ graft move-speed charge → free roam card** (LoL-Equipment system, absent in Hero). |
| Rod of Ages | Hero time-stack core **+ graft mana stacks → skill-card cost reduction**. |
| Guardian Angel | Hero revive core; keep LoL-Equipment **last-slot** restriction. |
| Knight's Vow | Hero auto-bond core; LoL-Equipment active-card variant dropped; its AI logic absorbed into the Match AI item profile. |
| Locket of the Iron Solari | Hero fight-start team shield; active-card variant dropped; AI timing into Match AI profile. |
| Mortal Reminder | Hero version (shield cut + grievous wounds); LoL-Equipment %pen **not** duplicated — penetration identity stays with Lord Dominik's / Void Staff. |
| Void Staff | Hero magic-pen version; LoL-Equipment "ignore armor" reading treated as alias error, not retained. |

Rationale recorded per item in `data/items.json:decision`.

### 1.4 The 13 LoL-Equipment-only entries and their systems
Randuin's Omen, Warmog's Armor, Heartsteel, Manamune→Muramana,
Archangel's Staff→Seraph's Embrace, Essence Reaver, Redemption,
Shurelya's Battlesong, Serpent's Fang, Spirit Visage, Morellonomicon.

These drag in three systems Hero Battleground doesn't have. Design:
implement them once as shared subsystems, not per-item hacks:

- **Mana** (`systems/mana`): capped stack resource per hero; +2/round
  below cap (documented rate); every 20 consumed = −1 hero skill-card
  cost in operation phase. Consumers: Manamune/Muramana, Archangel's/
  Seraph's, Rod of Ages (graft). Status display + AI valuation included.
- **Ability haste** (`systems/ability-haste`): charge per round; every
  20 consumed = draw 1 extra hero skill card. Consumers: Essence Reaver,
  Morellonomicon, transforming mana items at cap (design choice, vetoable).
- **Move-speed charge** (`systems/move-speed`): charge per round from
  move-speed items; at 20, add a 0-cost roam card (derived card
  `aio.card.speed_bonus`, returns to hand leftmost at round end).
  Consumers: Mejai's (graft), Shurelya's Battlesong.
- **Support actives as derived cards**: Redemption, Shurelya's (and the
  existing 5 derived cards: Speed Bonus, Make Sacrifices, Devout,
  Interfere, Inspiring Speech) enter hand as cards with documented
  numbers from 3309359288 localization; AI play logic lives in Match AI
  (§5), not in the item.
- **Grievous wounds** unified as one status (`aio.status.grievous_wounds`,
  −50% healing received; shield interaction from Hero Mortal Reminder),
  applied by Thornmail / Mortal Reminder / Serpent's Fang / Morellonomicon.
- Transform lines: Manamune→Muramana and Archangel's→Seraph's transform
  at mana cap (documented behaviour), same `line_id`, loadout/catalog
  treat the line as one entry with two states.

The ~24 LoL-Equipment statuses are re-expressed in the merged status
registry with categories (buff/debuff/resource/hero/item) matching the
Hero status-grouping UI; duplicate concepts (burn, revive, grievous)
merge into single statuses with source tags.

---

## 2. Hero registry (18 heroes)

Enumerated in `data/heroes.json` (names ZH+EN, roles, mechanic summary).
Roles for the two original heroes (Shuangjin 霜烬， Essa 厄萨） are inferred
and flagged `role_confidence: inferred-original` — confirm with user.
Evelynn jungle-only and Anivia four-role are from the spec.

### 2.1 Schema (per hero)
```jsonc
{
  "id": "aio.hero.ahri", "key": "AHRI",
  "name_zh": "阿狸", "name_en": "Ahri",
  "roles": ["MID"], "role_confidence": "standard|spec|inferred-original",
  "mechanic_summary": "one line, from spec",
  "resource": { "type": "none|ammo|stacks|form|bond|terrain|stealth|souls", "params": {} },
  "abilities": [ { "id": "aio.ability.ahri.q", "slot": "Q|W|E|R|passive",
                   "hooks": [], "damage_class": "attack|ability|indirect",
                   "crit_rule": "never|normal|exception-noted" } ],
  "cards": [ { "id": "aio.card.ahri.*", "cost": 0, "kind": "skill|derived|recon" } ],
  "mastery": { "tiers": [3,5,7], "unlocks": "TBD per hero" },
  "exclusive_item": "aio.exclusive.ahri",
  "ai_profile": { "draft": {}, "items": {}, "cards": {}, "map": {} },
  "presentation": { "portrait": "TBD", "icons": "TBD",
                    "pedestal": "placeholder-static|user-supplied|original" },
  "toggle": "Content.Heroes.ahri", "default_on": true
}
```
Per-hero design notes carried from spec (mechanics to reimplement, not
code): Aphelios 5-weapon rotation + shared ammo + chakrams; Kayn 3 forms;
Evelynn stealth + recon-lamp counterplay (1-cost scouting card every 15
map rounds, reveal 8 rounds); Anivia wall/egg; Qiyana elements/terrain;
Viego souls/seven swords; Janna bond discount; Kai'Sa plasma; Jhin
crit→Attack + 4th shot; Kindred marks + Lamb's Respite; Zed shadow
damage record; Thresh hook/souls/rescue; Pyke hook/execute; Camille
Q1/Q2; Yone steel/spirit return; Ahri orb/charm/charges; Shuangjin
armor-growth transform; Essa Sin stacks/Absolution. Crit exceptions
(Kindred Q arrows, Yone Q/tornado, Viego R never, Jhin R final shot,
Viego M7 Q) are recorded as `crit_rule` data, not special-case code.

Disabled-hero rule (from 5.45 notes): a toggled-off hero leaves player
pool, jungle, and opponent BP; saved mastery is retained. Applies on
new run.

### 2.2 Mastery
Tiers M3/M5/M7 unlocks per hero (exact unlocks TBD per hero at
implementation, parity where documented). Mastery persists in save;
display scaling is presentation, simplified (§7).

### 2.3 Cards
Hero skill cards + derived cards in one card registry; cost modifiers
(Janna bond, mana system, Regicide crown stacks) go through one
cost-calculation pipeline so they compose predictably.

### 2.4 Exclusive equipment
Separate hero-bound registry (`data/exclusives.json`, Phase 4): ≥18
entries (one+ per hero), 1800 gold, bought before/after first ordinary
item, no ordinary slot, owner-checked, catalog/loadout integrated.
Schema mirrors items + `owner_hero`. Exact exclusive list is not
derivable from metadata alone — enumerate during implementation from
documented names; designed fill-ins flagged for veto.

---

## 3. Role traits (FiveLanes equivalent) — 30 traits
5 roles (TOP/JUG/MID/ADC/SUP) × (3 combat traits + 3 development traits),
each with a 4-level skill; paths: role / synergy / collection, collection
nodes carry benefit+cost trade-offs. Registry `data/traits.json`:
```jsonc
{ "id":"aio.trait.top.combat.1", "role":"TOP", "kind":"combat|development",
  "path":"role|synergy|collection", "levels":[1,2,3,4],
  "hooks":[], "derived_cards":["aio.card.descent","aio.card.roam"],
  "toggle":"Content.RoleTraits.top", "default_on":true }
```
Trait names/effects: parity where documented (~30 names visible in
analysis), otherwise designed + flagged. Derived cards Descent/Roam
included. Toggle per role and master `Content.RoleTraits`.

## 4. Career personalities — 10
CP01–CP10: Razor Edge, Ruthless, Dependable, Competitive, Resilient,
Relentless, Keen Eye, Bloodthirsty, Enabler, Showboat (EN names from
analysis; ZH names designed, ZH-first). Each scales one stat from a
cumulative career record (kills/assists/etc.), settled at match start.
Registry `data/personalities.json`: `{id, name_zh, name_en, record_metric,
stat, curve, cap, toggle}`. Totals persist in save; toggle-off policy:
stop accruing/applying on new run, totals retained.

## 5. Objectives: Baron + dragon souls
- Baron fight → Baron Power, 15 map rounds.
- 6 dragon souls (Chemtech/Earth/Fire/Ice/Wind/Water; ZH names designed),
  one randomly selected per match, unlocked after 2 dragon wins.
- Evelynn recon lamp cadence lives here as an objective-adjacent system
  (every 15 map rounds) but only when Evelynn is in the match.
- Registry `data/objectives.json`; toggles `Content.Objectives.Baron`,
  `Content.Objectives.DragonSouls`. Soul effects: parity where
  documented, else designed + flagged.

## 6. Match AI module boundaries
One module, four submodules, each independently toggleable, all ON:
- `MatchAI.Draft` — BP considering hero pool, mastery, counters;
  ordinary + Hell profiles/weights. Disabled heroes never drafted.
- `MatchAI.Items` — item weights from registry `ai_profile`, catalog/
  loadout validity, exclusive purchase logic, support-active timing.
- `MatchAI.Cards` — card decisions incl. derived/support actives,
  combo search with bounded budget, plan revalidation.
- `MatchAI.Map` — map decisions, objective valuation, Evelynn recon
  prediction/observation, snowball fight valuation.
Boundaries: AI reads registries + a read-only match-state view; it never
mutates content definitions. Mechanism profiles are data
(`ai_profile` per hero/item), not code branches. Compatibility fixes
(damage classification etc.) are **not** part of Match AI and stay on
even if AI is toggled off. Diagnostics/trace behind
`MatchAI.Trace` (default ON per user rule, but log-only, own folder).
No environment-variable switches, no network, no file I/O outside the
mod folder (explicit anti-patterns from the original, not replicated).

## 7. Toggle tree (all default ON)
```
GodfatherAIO
├─ Content
│  ├─ Heroes (per-hero: Content.Heroes.<slug>)
│  ├─ Items (per-item) + IncludeVanilla
│  ├─ ExclusiveEquipment
│  ├─ RoleTraits (per-role)
│  ├─ CareerPersonalities
│  ├─ Objectives (Baron / DragonSouls)
│  └─ MatchAI (Draft / Items / Cards / Map / Trace)
├─ (sibling blocks, designed elsewhere: MedalLimit, TeamForever,
│   HellCustomTeam, AntiAiCheat, Portraits, LiveReactions)
└─ Language: zh-CN (primary) | en
```
Semantics: content toggles apply on new run/restart (registration-time);
trivially-live toggles (UI extras, trace) may apply immediately.
Disabled content registers nothing; saves referencing disabled content
are out of scope (new-save-only decision) but must fail soft with a log
line, not crash.

## 8. Localization plan (ZH-first + EN, external JSON)
Modelled on 3309359288's clean structure, extended:
```
Localization/
  Chinese/  Equipment.json Card.json UnitStatus.json Hero.json
            Trait.json Personality.json Objective.json ModOptions.json UI.json
  English/  (same files)
```
- Keys = registry IDs; fields Name/EffectUniversal/EffectBattle/
  EffectFight/Description for items, analogous per registry.
- **Chinese is the source language**: write ZH first, EN second;
  missing EN falls back to ZH (never blank), missing ZH is a build error.
- No embedded string tables in DLLs (the Hero Battleground anti-pattern:
  8.5k embedded strings, duplicated per assembly). One loader, one
  validation pass (key parity report ZH vs EN) at build time.
- All text is ours: parity of *mechanics/numbers*, original wording.
- Rich-text tags (`[buff_color]`, `[l_status:"..."]`, `[l_card:"..."]`)
  follow the game's documented markup as seen in 3309359288 files.

## 9. Asset strategy (personal use)
Three tiers, in preference order:
1. **User-supplied** (their downloaded copies, personal use only):
   portrait pack, item/hero icons, textures. We ship folder structure +
   validation; user drops files in. Never redistributed.
2. **Original/generated**: status icons, UI glyphs, placeholder art
   where user supply is impractical. Consistent simple style.
3. **Simplified presentation**: static portraits instead of 3D
   pedestals/motion; grouped damage numbers and status icons kept
   (cheap, high value); no content-addressed blob pipeline, no
   SHA-manifest asset store — plain files in plain folders.
Format: PNG only. **No bundled native WebP codec** (do not ship
`sixfold-webp.dll` or any native binary); if size ever matters, convert
user-supplied WebP to PNG at packaging time on the user's machine, or
build libwebp from source with source shipped — not planned.
Icons: 128×128 item icons, 249×384 card art (3309359288 dimensions as
the template). Asset budget target: tens of MB, not ~900 MB.

## 10. Official API vs Harmony — decision
Evidence: LoL Equipment (3309359288) does items on the **official API
only** (no Harmony/P-Invoke/IO). Hero Battleground needs Harmony in
22/23 assemblies because its mechanics hook damage pipeline, card
rules, draft pools, and UI internals the official API doesn't expose.

| | Official API only | Harmony (built from source) |
|---|---|---|
| Trust surface | Smallest; one DLL, auditable | +2.2 MB library; runtime IL patching; broad reflection surface |
| Fidelity | Items/traits/objectives likely OK; hero mechanics, draft, UI extras at risk | Full parity achievable |
| Update fragility | Low | High — patches break on game updates/DLC |
| Auditability | Source = behaviour | Must ship Harmony source + patch list; still auditable if disciplined |

**Recommendation: hybrid, staged.** Build everything the official API
can express on the official API. Introduce Harmony only behind a
single `Compat` module, only for named hook points the API provably
lacks (damage classification, draft pool filtering, card-cost pipeline),
with: Harmony built from pinned source and shipped with source; every
patch listed in `PATCHES.md` (target method, type, reason, fallback);
fail-soft per patch (log + disable that feature, never crash); no
transpilers unless a prefix/postfix demonstrably cannot do it.
Gate: Phase 2 (items) must ship Harmony-free; Harmony decision is
revisited with evidence before Phase 4 heroes. This keeps the trust
surface minimal for most of the AIO and confines the risky part.

## 11. Phased implementation order + checklists

**Phase A — framework (no content):** registry loaders + validation,
toggle tree + config JSON mirror, localization loader + ZH/EN parity
check, status/card registries, damage-classification hooks, logging.
Checklist per registry: schema validated, IDs stable, ZH text present,
toggle wired, fail-soft on missing asset/text.

**Phase B — merged items (93):** order by system, not alphabet:
1. Stat/hook-simple items (Hero-only 62 minus system items).
2. 18 overlaps (Hero core; grafts for Mejai's/Rod/GA/Knight's/Locket).
3. Systems: mana → ability-haste → move-speed → support actives.
4. 13 LoL-only entries on top of those systems; transform lines last.
Per-item checklist: stats, hooks+damage class, statuses, category/
quota/slot, AI profile, icon slot, ZH+EN text, toggle, in-game test
(buy/equip/trigger/AI uses it/loadout saves).

**Phase C — traits + personalities + objectives:** 30 role traits,
10 personalities, Baron, 6 dragon souls. Per-entry checklist as above
+ save persistence (collection nodes, personality totals) + toggle-off
behaviour on new run.

**Phase D — heroes (18), one at a time**, simplest first:
Janna → Ahri → Jhin → Camille → Thresh → Pyke → Zed → Yone →
Kindred → Kai'Sa → Kayn → Aphelios → Qiyana → Anivia → Viego →
Evelynn → Shuangjin → Essa (originals last: least documentation).
Per-hero checklist: abilities+crit rules, cards+cost pipeline,
resource/form state machine, mastery M3/M5/M7, exclusive item,
AI profile (draft/items/cards/map), presentation placeholders,
disabled-hero pool exclusion, ZH+EN text, toggle, full-match test
as player and as AI opponent.

**Phase E — Match AI:** Draft → Items → Cards → Map, each behind its
toggle, tested with AI on/off per submodule; compatibility fixes
verified independent of AI toggles.

**Phase F — presentation polish:** catalog/loadouts (simplified),
damage-number grouping, status icon grouping, mastery display.
Explicitly out: 3D pedestals, motion data, blob asset pipeline.

Cross-cutting gates each phase: source shipped with DLL, no network/
process/registry code, file I/O confined to mod folder, PATCHES.md
current if Harmony introduced, game version pinned + noted.

## 12. Open items for user veto / confirmation
1. ZH names flagged `designed` in items.json (custom items).
2. Roles for Shuangjin/Essa (inferred).
3. Ability-haste grant at mana cap for transforming items (§1.4).
4. Exclusive equipment list (≥18, exact list TBD in Phase D).
5. Harmony hybrid recommendation (§10) — biggest architectural call.
6. Simplified presentation (no pedestals) vs user-supplied assets (§9).

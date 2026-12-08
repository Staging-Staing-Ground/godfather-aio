# Phase 7A — Hero ability effectors

Standalone block. Parent wiring (not done here, by design):
`HeroAbilitiesBlock.OnModInit(context)` any time;
`HeroAbilitiesBlock.OnSettingObjectLoaded(context)` **after**
`HeroesBlock.OnSettingObjectLoaded` (it retrieves the ability setting
objects Heroes registered); add `Blocks/HeroAbilities/*.cs` to the
build; merge `Localization/{Chinese,English}/UnitStatus.json` keys
into the mod localization tree. Toggles follow the per-hero toggles
(`Content.Heroes.<slug>`, default ON) — a toggled-off or unregistered
hero is skipped entirely. No Harmony, network, process, reflection,
or P/Invoke.

## How it works

`HeroAbilitySettingObject` carries a real `effector`
(`IEffectorSettingObject`, verified via ILSpy on the game assembly),
so missions attach directly to each named ability — each mechanic
fires once per event, not once per ability. Per-hero state (charges,
marks, forms, cooldowns) lives in 37 carrier statuses + 18 hidden
cooldown statuses (GUID block `a10a0007-…`), following the
Equipment/Traits pattern. Numbers follow the pure-logic models in
`Blocks/Heroes` where constants exist; passive cadence numbers are
designed defaults (user veto). Every handler is exception-guarded and
re-entry-guarded; a hero whose wiring or proc throws safe-disables
itself for the session without affecting other heroes.

**Key approximation:** the official API has no active-cast hook for
hero abilities, so actives/ultimates are cooldown-gated procs on
phase-start / kill / move events rather than player-cast skills.
Status lifetime units are assumed to be turns (same stance as
Equipment/Traits).

## Per-hero: wired / approximated / inert

| Hero | Wired | Approximated | Inert |
|---|---|---|---|
| Janna | Tailwind shield+speed to lowest ally, bonus shield on heal/shield | Bond discount = hand-card cost −1/phase (no ally targeting) | — |
| Ahri | Charges (cap 3, +5 atk), charm slow+vuln, kill pursuit spend | Charge gain every 3rd hit; charm auto-targets highest-attack enemy | Dash movement |
| Anivia | Rebirth revive 50% + shield, 10-round CD; ice-wall slow; storm chill+vuln, +50% vs chilled | Egg = immediate revive (no egg unit) | Wall terrain blocking |
| Aphelios | Weapon rotation flavour cycle, chakrams cap 6, Moonfall AoE | Ammo not tracked per pair; weapon effects are buff flavours | Weapon-specific attacks |
| Camille | Q1 window → Q2 50% true-damage conversion, ultimatum lock +10/20% isolated | Isolation = no ally within radius 2 of target | Hookshot terrain dash |
| Essa | Sin cap 12 (crit +1 extra), flurry +3 Sin AoE, Absolution spend/extend/sustain | Fight extension = longer Absolution status | — |
| Evelynn | Stealth out of fight +25% reveal strike, Allure vuln/slow, +25% finisher ≤30%, restealth | Map stealth = battle status; recon interaction via Objectives | True invisibility |
| Jhin | 4-shot cycle, 4th missing-HP bonus + execute, bouncing grenade, Curtain Call | Crit→attack conversion not wired (crit total unreadable) | — |
| Kai'Sa | Plasma cap 5 rupture (missing-HP), Void Seeker +2 stacks, dash shield | Dash = shield/speed, no reposition | — |
| Kayn | Melee/ranged progress; combined 100 locks favoured form + grants its 暗裔/影流 choice card; unfavoured unlocks at +50 own-track progress (from unlock baseline) or 10 phase ticks waited, granting its card; playing a card transforms (Rhaast 15% sustain +20% heal, Shadow 15% burst + attack buff) | Attack vs non-attack damage proxies melee/ranged; wait counted in phase ticks; unchosen card stays in hand inert (no removal API confirmed); AI card play unverified | Wall walk |
| Kindred | Marks cap 15 (+2 atk), arrows every 3rd attack, Respite team shield/heal + revive floor | Respite auto-triggers at ally ≤25% HP | HP floor during window (shield proxy) |
| Pyke | Execute line 15%+5, hook slow/vuln, kill gold/heal + chain execute | Penetration bonus flat +5% (pen total unreadable) | Pull displacement |
| Qiyana | Element cycle river/brush/rock, consume-on-hit effects, supreme AoE slow | Terrain = timed cycle, not map position | Terrain lock geometry |
| Shuangjin | Growth cap 30 (+1 armor), emberguard shield 10–20% scaled, ember transform AoE + guard lockout | — | — |
| Thresh | Souls cap 40 (+1 armor), hook, lantern shield 15% + heal | Soul gain also per phase (cadence) | Lantern pull |
| Viego | Soul claim +2 atk cap 10, heal + draw refresh, seven-sword cycle, Heartbreaker missing-HP | Sword flavours are buffs; possession not modelled | Body possession |
| Yone | Steel cap 2 → mixed-damage tornado, spirit record → 25% true-damage settlement, Fate AoE | Settlement on fight-end/next phase (no expiry hook); record quantised /20 | Spirit return positioning |
| Zed | Shadows cap 2, mirror damage every 3rd attack, swap speed/shield, death mark record → 30% detonate | Detonate on fight-end/next phase; record quantised /20 | Shadow placement/swap geometry |

## Verification

- Compiled all 78 `src/**/*.cs` with the build.sh Roslyn csc
  reference set (incl. FairyGUI/Newtonsoft/Audio/ImageConversion) to
  `/tmp/GodfatherAio-phase7a.dll` (555,520 bytes,
  sha256 `1a73c1e8…94a6`): exit 0, no errors, no warnings in
  HeroAbilities (pre-existing MatchAI CS0649 only).
- Safety grep clean (only `HeroRegistry` class-name hits).
- Localization ZH/EN parity: 37 status keys each, generated from the
  status table in `HeroAbilityCommon.cs`.
- In-game unknowns: ability-effector invoker entity semantics
  (assumed owning hero unit, with athlete fallback), status lifetime
  units, whether ability effectors tick for AI-controlled heroes,
  revive interaction with Guardian Angel / Respite stacking.

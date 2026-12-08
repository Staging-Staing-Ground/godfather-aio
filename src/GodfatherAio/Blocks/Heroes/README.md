# Phase 3B/4A/5A/5B/6A — Heroes / Traits / Personalities / Objectives

Standalone framework. Parent wiring (not done here, by design):
`HeroesBlock.OnModInit(context)` + `HeroesBlock.OnSettingObjectLoaded(context)`,
add `Blocks/Heroes/*.cs` to the build, merge `Localization/` into the mod
localization tree. No changes to GodfatherAioScript.cs / AioOptions.cs /
build.sh were made by this phase. No Harmony, network, process, reflection,
or P/Invoke. All toggles default ON; content toggles apply on new run.

## Implemented
- **Hero registry (18)**: data (slug/key/ZH+EN names/roles/class/resource/
  summary), per-hero toggle `Content.Heroes.<slug>`, validation,
  disabled-hero pool exclusion via `ActiveHeroBatchSettingObject.heroKeys`
  (enabled+implemented added, other AIO keys removed; saved mastery
  untouched). Unimplemented heroes are never injected into any pool.
- **Role traits (30)**: 5 roles x 3 combat + 3 development, 4-level skill
  shape, role/synergy/collection paths, per-role toggles. Registered as
  inert stubs (`canLearn=false`) so empty traits cannot dilute drafts.
- **Career personalities (10)**: data, designed ZH names, record metric,
  ability, sqrt curve + cap, match-start settlement model, record state.
- **Objectives**: Baron Power (15 map rounds), 6 dragon souls (random per
  match, unlock after 2 dragon wins), Evelynn recon lamp cadence
  (every 15 rounds, 1 cost, reveal 8) as a pure state model.
- **HeroBuilder (Phase 4A)**: reusable template-copy builder generalised
  from Janna. Scores vanilla hero templates (primary role > any role >
  class > has cards; actions required; AIO heroes never templates),
  copies value/excel tables, fight actions, performer refs, equipment
  weights/rules/tags, BP rule, hero score and labels; registers the
  hero's own ability settings; fails soft (hero stays out of all pools)
  when no template qualifies. Pool exclusion now also requires actual
  registration, so a failed hero leaves no dangling pool key.
- **Fieldable heroes (18/18)**: Janna (Tailwind bond model), Ahri (spirit
  charges/charm/pursuit), Pyke (penetration execute line, hook chain),
  Kindred (marks, Lamb's Respite floor/heal), Jhin (four-shot cycle,
  crit-to-attack conversion), Camille (Q1 physical / Q2 true-damage
  window, ultimatum lock + isolated bonus), Kayn (melee/ranged form
  progress; combined 100 locks favoured form, unfavoured at +50
  own progress or 10 phase ticks; choice via 暗裔/影流 cards),
  Thresh (soul defence growth with diminishing returns, hook, lantern
  rescue shield), Zed (shadow cap/mirror, death-mark damage record +
  detonate), Evelynn (jungle-only map stealth vs recon-lamp reveal,
  Allure charge-up charm, low-HP finisher), Anivia (egg rebirth +
  chilled Frostbite bonus), Qiyana (river/brush/rock elemental
  enchants, terrain-lock ult), Viego (soul claims cycle seven swords,
  refresh core strike, ult never crits), Kai'Sa (plasma stacks,
  Void Seeker double stack, rupture, marked dash), Aphelios
  (five-weapon rotation, shared pair ammo, white-blade chakrams),
  Yone (steel stacks/tornado, spirit-form damage record settled as
  true damage, mixed damage), Shuangjin (original: armor growth
  feeds frost-form ally shield and ember-form transform burst;
  TOP/JUG inferred), Essa (original: blade strikes build Sin to 12,
  Absolution spends it to extend the fight with damage/sustain;
  TOP/MID inferred). Each: `UnitSettingObject`
  via HeroBuilder, 3 ability settings (Janna: 1, original IDs kept),
  pure-logic mechanic model with designed-default numbers for user
  veto, per-hero toggle default ON. Static presentation only; icons at
  `Texture/heroes/<slug>.png` (user-supplied or original PNGs).
  GUIDs: units/abilities in the `...000000003001`-`3038` block
  (Phase 5A), `3101`-`3124` block (Phase 5B), `3201`-`3208` block
  (Phase 6A Shuangjin/Essa).
- **Localization**: ZH-first + EN JSON (Hero/Trait/Personality/Objective/
  ModOptions), original wording, key parity between languages.
- Pure-logic self-tests run at OnModInit (pool filter, Tailwind, Ahri
  charges, Pyke execute line, Kindred marks/Respite, Jhin shot cycle,
  Camille kicks/ultimatum, Kayn form choice, Thresh souls/hook/lantern,
  Zed shadows/mark, Evelynn stealth/allure/finisher, Anivia egg,
  Qiyana elements, Viego swords, Kai'Sa plasma, Aphelios rotation,
  Yone steel/spirit, Shuangjin armor/transform,
  Essa Sin/Absolution, objectives,
  personality settlement).
- **Build wiring needed (parent)**: add `CamilleHero.cs`, `KaynHero.cs`,
  `ThreshHero.cs`, `ZedHero.cs`, `EvelynnHero.cs`, `AniviaHero.cs`,
  `QiyanaHero.cs`, `ViegoHero.cs`, `KaisaHero.cs`, `ApheliosHero.cs`,
  `YoneHero.cs`, `ShuangjinHero.cs`, `EssaHero.cs` to build.sh's file
  list (HeroBuilder/Ahri/Pyke/Kindred/Jhin already wired in Phase 4).
  Verified by compiling all `src/**/*.cs` to a temp DLL with the
  build.sh csc references (incl. FairyGUI/Audio/ImageConversion/
  Newtonsoft): see Phase 5A report.

## Stubbed / placeholders (explicit)
- Shuangjin/Essa kits beyond the documented cores (armor-growth
  transform; Sin/Absolution) are original design, and their roles
  are inferred-original — all flagged for user veto.
- Hero cards + mastery trees: template placeholders until each hero's
  own cards and M3/M5/M7 mastery items are authored. Ability settings
  have text but no effector missions; mechanic models are pure logic
  until battle hooks are confirmed (card-cost hook included).
- Trait effectors: none; traits are inert until per-trait missions land.
- Personalities: setting objects built but **not registered**
  (`AthletePersonalitySettingObject` has no pool opt-out like canLearn).
- Objectives: state model only; no battle hooks/buffs applied yet.
- Exclusive equipment, Match AI profiles, mastery unlocks: not in 3B.

## API unknowns (verify in-game / next phase)
1. Do BP, jungle and opponent draft pools derive solely from
   `ActiveHeroBatchSettingObject.heroKeys`, or also from the unit
   registry directly? If the latter, disabled-hero exclusion needs a
   Compat/Harmony filter.
2. Card-cost pipeline: is there an official cost-modifier hook for
   Tailwind/mana/Janna-style discounts, or is Harmony required?
3. Hero card authoring: `HeroCardTupleSettingObject` /
   `BattleCardDecoratorSettingObject` construction from code, and how
   hero skill cards enter the deck.
4. Mastery: `HeroMasteryTreeSettingObject.levelItems` authoring and
   M3/M5/M7 unlock semantics; mastery persistence for mod heroes.
5. Personality pool: how athletes acquire personalities, and whether a
   registered personality can be excluded from generation.
6. Objective events: battle behaviour ops for dragon/baron takedowns
   and applying team buffs (Baron Power / soul effects).
7. Hero presentation: which texture paths the UI reads for mod heroes
   (portrait/icon/avatar), and whether `heroCodeName` drives lookups.
8. Save persistence for personality record totals and trait collection
   nodes (no official per-mod save API found yet).

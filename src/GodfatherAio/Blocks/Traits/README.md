# Phase 5C — Trait / Personality / Objective Effectors

Standalone block. Parent wiring (not done here, by design):

1. `TraitsBlock.OnModInit(context)` — **after** `HeroesBlock.OnModInit`
   (reuses Heroes' `Content.RoleTraits.*` /
   `Content.CareerPersonalities.Enabled` / `Content.Objectives.*`
   toggles; adds only `Content.TraitsEffectors.*`, all default ON).
2. `TraitsBlock.OnSettingObjectLoaded(context)` — **after**
   `HeroesBlock.OnSettingObjectLoaded`, so it retrieves and wires the
   trait stubs Heroes registered. Safe if called alone (builds and
   registers traits itself; never duplicates GUIDs).
3. `TraitsBlock.OnBattleStart(battle)` / `OnBattleExited(battle)` —
   applies the hidden objective tracker status / drops battle state.
4. Add `Blocks/Traits/*.cs` to build.sh; merge
   `Blocks/Traits/Localization/{Chinese,English}/` into the mod
   localization tree (Trait/Personality/Objective/UnitStatus/Card/
   ModOptions; ZH first, key parity verified).

No Harmony, network, process, reflection, P/Invoke, or file I/O.
Clean-room: ILSpy on game assemblies only for op menus/signatures
(`LogicEntity_Unit/Battle/BattleTeam/Athlete/AthleteTrait/
AthletePersonality` Behaviour/PropertyOpIds, trait/personality/card
setting shapes, `StatTimeRangeTypes`/`StatTypes`, `UnitTypes`).
All numbers are designed defaults for user veto; all text is ours.

## Implemented

- **30 role-trait effectors** (`TraitEffectors.cs`): per-level property
  contributions (attack/armor/max HP/fight speed/crit/healing/exp) plus
  behaviour missions on documented unit ops — phase start, deal/take
  damage (battle + fight), kill/assist, heal/shield ally, move/move-by
  -card, enter wild region, gain equipment. Every-Nth and
  once-per-phase procs use hidden counter/cooldown statuses.
  Synergy-path traits (slot 2) condition payoffs on nearby ally /
  assist / heal-shield interaction; collection-path traits (slot 3)
  carry explicit costs as negative property contributions.
  Development traits also set `potentialAdjust` data.
- **canLearn flip criteria** (`CanLearnCriteriaMet`): missions wired,
  ZH+EN effect text present, role request set, icon path set, passive
  (`activeType=Passive`, `isForbiddenForAI=false`, `aiDisableFlag=0`,
  `UseActiveAI=1` property), master+role toggles on. Prime traits copy
  base-game card-slot templates `MT00001/78/90` like Anti-AI.
  Toggle off on a new run keeps traits inert (`canLearn=false`).
- **Career personalities** (`PersonalityEffectors.cs`): registration
  gating is the pool exclusion — toggles ON registers all 10 at SR
  rarity with neutral emotion/cost and no contract preferences;
  toggles OFF registers nothing. Settlement missions on
  `OnBattleStart` (turn-start retry) read lifetime records from the
  game's own `Count*` counters (`Total`/`Sum`), so no mod save
  extension is needed and totals persist in the game when toggled off.
  Bonus = Heroes' sqrt curve/cap, applied as a battle-scoped
  settlement status (layers = bonus; per-ability conversion:
  Aggressive +2 attack/layer, Defence +2 armor/+15 HP, Farming
  +1 gold/phase, Reflection +1 fight speed, Exercise +0.5% crit).
  VisionScore uses a documented objective-participation proxy (no
  direct counter exists).
- **Objectives** (`ObjectiveEffectors.cs`): Baron Power status
  (+15 attack/+10 armor/+150 HP/+3 speed, 15 map rounds, re-applied
  on turn start, removed on expiry), 6 dragon souls (one seeded per
  battle, unlock at 2 dragon wins, applied team-wide and re-applied
  to respawns), recon lamp card (cost 1, granted to the opposing team
  every 15 map rounds while Evelynn is in the match; play reveals her
  8 rounds: +10% vulnerability, -5 speed, slow). Observation via
  battle ops (`OnKillMonster`/`OnMiniBossDie`/`OnBossDie`/
  `OnPioneerSpawn`/turn starts) attached to every carrier effector we
  own plus a hidden tracker status applied to all heroes at battle
  start; handlers dedupe by battle+event signature. Winning team is
  resolved from event params or from `StatisticWinFightCountMiniBoss/
  Boss` counter deltas. Soul effects: Chemtech low-HP healing/armor,
  Earth phase shield, Fire every-3rd-hit burst+splash, Ice
  slow→vulnerability, Wind speed+move charge, Water heal+mana charge.
- **Localization**: ZH+EN Trait (30), Personality (10), Objective (8),
  UnitStatus (80), Card (1), ModOptions (6 keys), original wording,
  key parity verified.
- Pure-logic self-tests at OnModInit (canLearn criteria, personality
  caps, objective model cadence, wired-object guard).

## Inert / placeholders (explicit)

- Trait icons (`Texture/traits/*.png`), personality icons, recon card
  cover: paths set, assets not supplied; missing-icon degradation is
  unverified and therefore not a canLearn gate.
- `statGainGold/LevelValueTable` on development traits: not authored
  (op-id semantics unconfirmed); gold/exp missions cover the payoff.
- Personality `abilityMax` (Heroes) plus settlement status may double
  -count if `abilityMax` alone already grants ability in-game; verify
  and drop one if so.
- Recon lamp targeting is automatic (finds Evelynn); no cell-choice
  targeting, and reveal is a status approximation, not true vision
  reveal. Map AI belief feeding is not wired.
- Objective tracker status is visible in status lists if the game
  ignores `ShowTypes.Hide` for mechanism statuses (assumed hidden).

## API unknowns (verify in-game)

1. Trait levelling: does `SkillLevel` reach 2..4 on one setting
   object, or does the game expect `level=2..4` objects in the same
   `series`? Scaling reads `SkillLevel`, fallback level 1.
2. Whether trait/personality effectors receive unit/battle ops with
   `CurrentEntity` = trait/personality entity (Anti-AI assumes the
   same); resolution falls back to invoker/params and no-ops safely.
3. Behaviour-op parameter layouts (damage layouts from Phase 4B;
   objective/kill/move/gain-equipment layouts scanned defensively).
   ADC Item Insight distinguishes phase vs equipment-gain by param
   presence — heuristic.
4. `potentialAdjust`, `passiveActiveInit`, `UseActiveAI` property
   contribution, and cardsSlot template reuse for prime role traits.
5. Personality generation weights by rarity/tags, reject-pair
   authoring, and whether registered personalities appear on
   generated athletes at SR rate without diluting vanilla pool.
6. Which op is dragon vs baron if `StatisticWinFightCount*` updates
   after the die events (param-team fallback covers one ordering;
   counter-delta covers the other; both firing is deduped by state).
7. Status lifetime units (assumed map rounds/turns, as in Equipment)
   for Baron Power / recon reveal / trait cooldowns; tracker also
   enforces Baron expiry by counted rounds.
8. `OnBattleTurnStartOne` as the map-round clock (vs `Rounds`
   property, which is preferred when readable) and Evelynn detection
   (setting reference, else name match) once her hero is fieldable.
9. Whether `DoStatusAddImmediately` at `OnBattleStart` is early
   enough for the tracker to observe the first objective events;
   trait/personality carriers are the fallback.

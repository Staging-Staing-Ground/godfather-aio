# Phase 4D — Match AI + compat separation

Standalone framework. Parent wiring (not done here, by design):
`MatchAiBlock.OnModInit(context)` +
`MatchAiBlock.OnSettingObjectLoaded(context)`, add
`Blocks/MatchAI/*.cs` to the build, merge `Localization/` into the mod
localization tree. No changes to GodfatherAioScript.cs / AioOptions.cs /
build.sh / Blocks/Heroes were made by this phase. No Harmony, network,
process, reflection, file I/O, or P/Invoke. All toggles default ON.

## Implemented
- **Options**: `Content.MatchAI.{Enabled,Draft,Items,Cards,Map,Trace}`
  plus a separate `Content.Compat.*` tree — compat fixes stay on even
  when Match AI is off (design §6).
- **Data-driven profiles** (`AiProfiles.cs`): Ordinary / Hell /
  Aggressive / Defensive sets, each with Draft/Item/Card/Map weights.
  Profiles are data; decision models never mutate content definitions.
- **Draft model** (`DraftDecision.cs`): ban/pick scoring from mastery
  (ours + enemy), counter/synergy/rejection relations, role need,
  OP tier, core hero, flex, series decay; disabled/unimplemented
  heroes are never drafted. Deterministic tie-break.
- **Item model** (`ItemDecision.cs`): legality (max 3 ordinary, no
  duplicates, first/third/last slot locks, exclusive owner, pool,
  affordability) + scoring (stats, price efficiency, category need,
  defence-when-behind, support role, exclusive, transform-line
  earliness, loadout, role/tag weights) + support-active timing.
- **Card model** (`CardDecision.cs`): bounded beam-search planner
  (beam width / max cards from profile), combo tags, energy budget,
  end-turn threshold, state-version plan revalidation.
- **Map model** (`MapDecision.cs`): fight/objective valuation with
  snowball + comeback terms, ambush-risk pricing, retreat/recon
  scoring, and an `EvelynnBelief` distribution (recon hit/miss,
  seen-at, per-round diffusion).
- **Compat registry** (`CompatFixes.cs`): damage classification +
  crit/on-hit exceptions as data, draft-pool filter and card-cost
  pipeline registered as `NeedsCompatHook` (inert, no patching).
- **Official-API application**: draft profile retunes the game's
  `BanPickAISettingObject` weights multiplicatively in
  `OnSettingObjectLoaded` (idempotent per setting object).
- **Self-tests** (`MatchAiSelfTests.cs`): pure logic, run at
  OnModInit (draft exclusion/ban/role/counter, item legality/timing,
  card plan/revalidation/end-turn, map objective/belief/ambush,
  compat classification/crit).

## Stubbed / not wired (explicit)
- No AI-agent substitution: the official mod surface has no
  draft/card/map decision callback. Decision models are the spec +
  future Compat/agent-swap brain; only draft weight retuning applies
  in game today.
- Item/card/map models are not yet fed live match state (no adapter);
  content blocks should encode their scoring into equip weights /
  card AI types meanwhile.
- Compat fixes with `NeedsCompatHook` surface do nothing until a
  Compat module exists. No Harmony in this phase.

## API boundary
Full evidence (ILSpy, game assemblies only) and the exact
Compat/Harmony shopping list: `docs/matchai-traits-objectives.md`,
including trait effector-mission design, personality
registration/pool-exclusion gating, and objective battle hooks
(`OnKillMonster`/`OnBossDie`/`OnMiniBossDie` parameter layouts still
need an in-game logging experiment). Notable find: public
`BattleTeam.AgentComponent.SetScript` + `BattleTeamAgentScript.Spawn<T>`
may allow an official agent-swap subclass without Harmony — risky,
unimplemented, needs an in-game experiment behind a default-OFF toggle.

## Phase 7B — adapters + agent-swap experiment (default OFF)

- **Adapters** (`MatchAiAdapters.cs`): real game state now feeds all
  four models — draft candidates from athletes' hero pools with
  best/second mastery per team, bans/picks availability, AIO hero
  toggle/implemented state; item candidates from the 93-entry registry
  with per-hero context (gold, owned items/categories, loadout from
  hero data, behind flag, map round); card candidates from the actual
  hand (cost, classification proxies, combo tags) with energy/state
  version; map actions from objective countdowns/stacks with power
  ratio, lowest-HP and Evelynn presence. Every read is guarded.
  Honest proxies: draft relations/OP tier/series counts, team power,
  card expected values, map travel/lane pressure have no public API.
  This also assigns the previously-CS0649 candidate/context fields;
  full-tree compile is now warning-free.
- **Agent-swap experiment** (`AgentSwapExperiment.cs`): new toggle
  `Content.MatchAI.AgentSwapExperiment`, **default OFF** (the only
  default-OFF toggle; `MatchAiOptions.AgentSwapOn` uses an explicit
  default so pre-registration reads are OFF too). When Li enables it,
  AI teams with exactly the vanilla `BattleTeamAgentScriptAI` get our
  observe-only subclass via `Spawn<T>()` + `C_Agent.SetScript`: it logs
  adapter decisions at phase start/action/end, then delegates to base
  — decisions remain vanilla. Player/non-vanilla scripts untouched;
  install failures roll back and disable for the battle; battle exit
  restores the original script before despawn. Purpose: validate swap
  timing/pooling/TurnActionIsEnd/recorder seams in-game before any
  decision substitution is considered. No Harmony.
- **Parent wiring needed**: add `MatchAiAdapters.cs` +
  `AgentSwapExperiment.cs` to build.sh's file list, call
  `MatchAiBlock.OnBattleEntered/OnBattleExited` from the script, and
  merge the new `Content.MatchAI.AgentSwapExperiment` localization key
  (ZH+EN, in `Blocks/MatchAI/Localization/`) into the main tree.

## Harmony substitution (Li approved Harmony 2026-12-10)

`MatchAiHarmonyPatches.cs` implements choice substitution on top of
the existing models/adapters; registration entries are exposed as
`MatchAiPatchRegistration.All` in `CompatBlock.PatchDef` shape for
the parent merge (Compat owns the registry; toggles are the existing
`Content.MatchAI.*` keys, default ON, not re-registered). All patch
bodies fail soft to vanilla; trace behind `Content.MatchAI.Trace`.
See `Blocks/Compat/PATCHES.md` §2–6.

- **Draft** — `AgentAI.Co_Action` prefix: DraftAi argmax over legal
  targets, driven via `DataAction.Done` in a replacement coroutine.
- **Items** — `Unit.GetAIEquipments` postfix reorders loadout by
  ItemAi score; `Unit.SelectEquipment` prefix substitutes the
  setting for AI heroes only (vanilla grants).
- **Cards** — `AIHelper.UseCard` prefix substitutes the card
  argument at the execution seam; vanilla phase/targeting/end-turn
  machinery intact.
- **Map** — `Co_OnTeamPhaseAction` prefix computes MapAi decision
  as bias for card substitution (no direct movement seam exists;
  movement executes through cards). Never skips vanilla phase.

Compile: all build.sh sources + Compat + this file against
`third-party/harmony/0Harmony.dll` → clean, zero warnings.
Parent wiring: add this file + Compat files to build.sh with the
Harmony reference, merge registration entries into
`CompatBlock.Patches`, call `CompatBlock.OnModInit` after
`MatchAiBlock.OnModInit`.

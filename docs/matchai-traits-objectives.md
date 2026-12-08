# Match AI + Traits / Personalities / Objectives — API evidence & design

Phase 4D. Clean-room: evidence below is from ILSpy decompilation of the
**game's own assemblies only** (`reference-game/Managed/Assembly-CSharp.dll`,
`Utility.dll`, `Utility.GameSystem.dll`), plus our design docs
(`design-merged-content.md`, `Blocks/Heroes/README.md`). No reference-mod
code was decompiled or copied. Implementation: `src/GodfatherAio/Blocks/MatchAI/`.

---

## 1. The official mod surface (where it ends)

`Mod.ModScrptBase` (Assembly-CSharp) exposes exactly these virtuals:
`OnModInit(ModInitContext)`, `OnSettingObjectLoaded(SettingObjectLoadedContext)`,
`OnGameEntered(Game)`, `OnClubAffairEntered(ClubAffair)`,
`OnBattleEntered(Battle)`, `OnBattleStart(Battle)`, `OnBattleExited(Battle)`,
`OnSaveDataLoading/OnSaveDataSaved(Game.SaveData)`.

- `Mod.ModInitContext`: `AddGroup`, `AddBoolOption(key, default)`,
  `AddRangeOption`, `AddEnumOption<T>`, and matching getters. Nothing else.
- `Utility.SettingSystem.SettingObjectLoadedContext`:
  `GetObject(Guid)`, `GetObject(Type,string)`, `GetObject<T>(string)`,
  `GetAllObjects()`, `GetObjects(Type)`, `GetObjects<T>()`,
  `AddObject(ISettingObject)`, `RemoveObject(ISettingObject)`.
- `Utility.GameSystem.LogicFrameworkX.EffectorSettingObject`:
  `AddPropertyAction(Guid, Action<PropertyOpInvokeContext>)`,
  `AddBehaviourAction(Guid, Action<BehaviourOpInvokeContext>)`,
  `AddBehaviourMission(Guid, Func<BehaviourOpInvokeContext, Mission>)`.
  This is the hook our Anti-AI / Equipment blocks already use.

**There is no AI-agent registration point, no draft-decision callback, no
card-plan callback, and no map-movement callback in the official surface.**
Everything below is therefore split into (a) data we can legitimately set,
(b) pure decision models we own, and (c) exact Compat/Harmony targets if
the user later approves staged Harmony. No Harmony is implemented here.

## 2. Match AI by submodule

### 2.1 Draft (`Content.MatchAI.Draft`, default ON)

Game types: `GameMain.Procedure.BanPickAISettingObject`,
`GameMain.BattleSystem.Preparation.BanPick.{Agent, AgentAI, AgentPlayer,
ManagerBanPick, DataTeam, DataAction, DataUnit, HellBPHelper}`.

- `BanPickAISettingObject : ScriptableSettingObject<BanPickAISetting>` is
  pure data: `banMaxMasteryLevelWeight=200`, `banSecondLevelWeight=100`,
  `banDefaultWeight=50`, `banCountZeroWeight=2`,
  `banHeroRelationshipFac: SerializableDictionary<HeroBPRelationTypes,float>`
  (defaults Restraint_2/1/0 = 100/80/60, Synergy_2/1/0 = 100/80/60,
  Rejection_0 = 100, None = 10), `banOPLevel=2`, `banOPWeight=300`,
  pick-side mirrors (`pickMaxMasteryLevelWeight=200`, `pickDefaultWeight=20`,
  `pickOPWeight=200`, …), `coreHeroFactor=50`,
  `coreHeroClubClassFactor`, `matchLevelFactor`, `rankFactor`,
  `battleWinFactor=0.2`, `battleFailFactor=-0.3`, `difficultExp`,
  `heroPickedCountFactor=0.75`, `hellCoreHeroSettings`,
  `hellBPWeight`, `hellBPBanWeightLimit=85`.
- `Agent` is abstract with virtual `Co_Action(DataAction)`,
  `CollectOptionalUnits(DataAction)`, `SkipCountdown(DataAction)`,
  `OnInited(ManagerBanPick, DataTeam)`, `OnClear()`. `AgentAI` overrides
  `Co_Action` (plus private `Co_HoverHero`). `ManagerBanPick` holds
  `battle`, `fsm`, `setting`, `relation`, `actions`, `dataTeams` — all
  public fields, but no mod callback ever hands us the manager before BP
  runs (`OnBattleEntered` is the earliest battle hook; whether BP has
  already consumed `AgentAI` by then is unverified in-game).

Official-API path (implemented): retune `BanPickAISettingObject` weights
multiplicatively from our `DraftProfile` in `OnSettingObjectLoaded`
(`MatchAiBlock.ApplyDraftProfile`, idempotent per setting-object Id).
Disabled-hero exclusion stays with Heroes' `ActiveHeroBatchSettingObject.heroKeys`
filter. Our `DraftAi.Decide` model (mastery, counter/synergy/rejection,
role need, OP tier, core hero, series decay, disabled/unimplemented
exclusion) is the decision spec those weights encode.

Compat/Harmony would be needed for: substituting the actual ban/pick
choice — patch target `AgentAI.Co_Action(DataAction)` (prefix that
computes our `DraftAi` choice and drives `DataAction` selection), or
`ManagerBanPick` agent construction if a cleaner seam is found. Also for
guaranteeing disabled heroes never enter jungle/opponent pools if those
pools don't derive solely from `heroKeys` (Heroes README unknown #1) —
that is `Content.Compat.DraftPoolFilter`, a compat fix, not Match AI.

### 2.2 Items (`Content.MatchAI.Items`, default ON)

Game types: `GameMain.UnitSystem.Equipment.HeroEquipmentSettingObject`
(`equipWeights: SerializableDictionary<EquipmentWeight,float>`,
`equipWeights2`, `posAI: EquipmentPosAI`, `posLimit`, `isSupport`,
`defenceEquipment`, category, tags), `UnitSettingObject.equipWeights/
equipWeights2`, `HeroEquipmentBuildSettingObject`
(`mustEquipmentsRef`, `mayEquipmentsRef`, `canEquipmentsRef`,
`whiteListTagsRef`, `blackListTagsRef`, `prohibitEquipmentsRef` — all
role-flagged), `EquipmentWeightData(equipment, level, weight)`,
`GameMain.BattleSystem.CardAI.EquipmentFightPrediction`.
`BattleTeam.Co_OnHeroGetEquipment(Unit, HeroEquipment)` is the
post-purchase notification (fires `OnGainEquipment` behaviour), not a
purchase-decision hook. No mod-facing "AI is about to buy X" callback
was found.

Official-API path: encode `ItemAi` scoring into content data —
per-item `equipWeights/equipWeights2/posAI`, per-hero unit
`equipWeights`, and build white/black lists — when Equipment/Heroes
register their setting objects. `ItemAi` itself enforces the design
rules (max 3 ordinary, no duplicates, first/third/last slot locks,
exclusive owner + single exclusive, pool/rotation and affordability)
and support-active timing thresholds (`ShouldFireSupportActive`).

Compat/Harmony would be needed for: overriding a purchase at decision
time, or forcing exclusive-item purchase order. Exact target is **not
yet identified** — purchase selection appears to live inside battle/team
logic rather than a named AI class; identifying it needs a targeted
ILSpy pass over equipment-grant callers before any patch is proposed.
Do not patch blind.

### 2.3 Cards (`Content.MatchAI.Cards`, default ON)

Game types: `GameMain.BattleSystem.BattleTeamAgentScript` (abstract;
virtual `Co_OnTeamPhaseStart/Action/End`, `Co_OnSelectCardEffect`,
`Co_OnSelectCardTargets`, `Co_OnSelectStrategyTargets`,
`Co_OnSelectFightUnitTarget`, `Co_OnUseFightCard`, `CanAct`, …),
`BattleTeamAgentScriptAI` (overrides phase action + target selection;
private `AIHelper`), `GameMain.BattleSystem.CardAI.{AIHelper, AIPlan,
AIPlanSearchHelper, AIAction, AIRecorder, EquipmentFightPrediction}`.
`AIHelper` exposes `Init/OnPhaseStart/OnPhaseEnd/Co_SearchCurrentPlan/
UseCard/CollectUsableCards/AddDisableCard` but is held privately by the
agent script. Card data carries AI classification:
`BattleCardSettingObject.cardAIType: BattleCardAITypes`,
`battleCardAIType: CardAICardTypes` (with validity rules, e.g. EndTurn /
Unusable exclusivity), and battle-level CardAI tuning exists as
`LogicEntity_Battle` property ops (`CardAI_DefaultPokingWeight`,
`CardAI_DefaultPushWeight`, `CardAI_EndTurn_Weight`,
`CardAI_Fight_GainFactor`, `CardAI_GroupFactor*`, `CardAI_GoldPC/PE`, …).

Interesting official-but-unsupported seam: `BattleTeam.AgentComponent`
has public `AgentScript`, `IsAI`, and `SetScript(BattleTeamAgentScript)`;
`BattleTeamAgentScript.Spawn<T>()` is public; `Battle.BattleTeams` is
public; `BattleTeam.Spawn(..., BattleTeamAgentScript agent = null)`.
So a mod *could* subclass `BattleTeamAgentScriptAI`, spawn it, and
`SetScript` it onto AI teams in `OnBattleEntered` — no Harmony. Risks
that keep this unimplemented: timing (has BP/phase state already bound
to the old script?), pooling/despawn of the replaced script
(`AgentComponent.OnDespawn` despawns `AgentScript`), `TurnActionIsEnd`
delegating to the private `AIHelper`, UI touch-card behaviour inside
`Co_OnTeamPhaseAction`, and recorder type checks
(`is BattleTeamAgentScriptAI` — a subclass passes). This needs an
in-game experiment behind a default-OFF experimental toggle before it
can be trusted; it is **not** part of Phase 4D.

Official-API path today: classify our cards correctly
(`cardAIType`/`battleCardAIType`), sane value tables, and let vanilla
CardAI plan. `CardAi.Plan` (bounded beam search, combo tags, energy
budget, end-turn threshold, state-version revalidation) is our model
for what good play looks like and the future agent-subclass brain.

Compat/Harmony would be needed for: plan substitution without the
agent-swap experiment — patch target
`BattleTeamAgentScriptAI.Co_OnTeamPhaseAction()` or
`AIHelper.Co_SearchCurrentPlan()`; target-selection bias —
`Co_OnSelectCardTargets` / `Co_OnSelectFightUnitTarget`.

### 2.4 Map (`Content.MatchAI.Map`, default ON)

No map-decision mod hook exists. Movement/objective decisions are
inside the same agent/CardAI machinery (poke/push weights above;
`LogicEntity_Battle` ops `OnUnitMove`, `OnUnitMoveByCard`,
`OnKillMonster`, `OnSpawnWildMonster`, `OnBossSpawn/OnBossDie`,
`OnMiniBossSpawn/OnMiniBossDie`, `OnPioneerSpawn`;
`Battle.TryGetMonsterInTeamRegion`, `Co_RefreshMonster`).
`MapAi` + `EvelynnBelief` (recon hit/miss/diffusion belief model,
ambush-risk pricing, snowball/comeback objective valuation) are pure
models. Officially they can only inform card/objective valuation;
direct movement control needs the agent-swap experiment (§2.3) or
Harmony on the phase-action path. Recon-lamp *granting* is an
objective-system job (§5), not Map AI.

### 2.5 Trace + compat separation

`Content.MatchAI.Trace` (default ON, log-only): decision models return
`Reasons` lists; `MatchAiBlock` logs profile application. No file I/O,
no env-var switches (explicit anti-patterns from the original mod,
design §6). Compatibility fixes live under `Content.Compat.*`,
independent of the MatchAI master toggle (`CompatFixes.cs` registry:
damage classification + crit exceptions as data, draft-pool filter,
card-cost pipeline — all `NeedsCompatHook`, inert until a Compat
module exists; classification logic itself is implemented and tested).

## 3. Trait effector missions (30 role traits)

Current state (Heroes): 30 `AthleteTraitSettingObject` stubs,
`canLearn=false`, `traitType` Prime (combat) / Develop (development),
`series="aio.role.<role>"`, `skillRoleFlag`, `traitRequest=[role]`,
`level=1`. Setting-object fields available for real effects:
`effector`, `valueTable`, `activeType`, `useCountMax/Init`,
`counterCooldown`, `passiveActiveInit`, `potentialAdjust`,
`isForbiddenForAI`, `cardsConstant: List<BattleCardDecoratorSettingObject>`,
`cardsSlot: List<TraitBattleCardsSettingObject>`, `startClass`,
`connectHeroMasteryUnitItems`, `canLearn`, `exclusiveHeroSkills`,
`uniqueSkill`, `heroClassRequest`, `heroStandingPositionRequest`,
`equipmentCategoriesRequest`, `heroRequest`, `statGainGold/LevelValueTable`,
`aiDisableFlag: HeroRoleFlags`, `aiEnableFlag: AthleteCoreType`,
`athleteTags`.

Design for landing effectors, per trait, in this order:
1. Author the 4-level shape first: one setting object per trait with
   `level` semantics confirmed in-game (does the game level a trait by
   re-registering `level=2..4` objects in the same `series`, or by a
   level field on the athlete's trait instance?). Until confirmed,
   keep `canLearn=false`.
2. Attach missions via `effector.AddBehaviourMission(opId, handler)`
   exactly as Anti-AI/Equipment do. Hook menu (game
   `LogicEntity_Unit.BehaviourOpIds`, 284 ops; battle 116; team 55):
   combat traits → `OnBattleUnitPhaseStart/End`, `OnBattleKill`,
   `OnBattleAssistKill`, `OnBattleDie`, `OnFightUnitTurnStart`,
   `OnBattleDealDamageAfter`, `OnBattleTakeDamageAfter`,
   `OnEnterRegionWild/OnExitRegionWild` (jungle), `OnGainGold`,
   `OnLevelUp`; development traits → `potentialAdjust` +
   `statGain*ValueTable` first (data-only), missions only where a
   documented effect needs an event. Derived cards (Descent/Roam)
   via `cardsSlot`/`cardsConstant` + `DoAddNewCardSetHero` grants.
3. Collection-path cost: express as a second mission on the same
   effector (benefit + cost pair), never as hidden stat edits.
4. Flip `canLearn=true` per trait only when its missions + ZH/EN text
   + icon exist; set `aiDisableFlag`/`isForbiddenForAI` for any trait
   the vanilla AI cannot use sensibly (prime-trait initiative use is
   driven by `GetProperty_UseActiveAI` in the AI agent, so active
   traits need that property set or AI exclusion).
5. Toggle semantics: per-role toggle gates registration on new run;
   already-learned traits in a save are out of scope (new-save rule)
   but must fail soft.

Unknowns to verify in-game: trait levelling/series semantics,
`cardsSlot` construction from code, behaviour-op parameter layouts
(Equipment already flags damage-event params as undocumented),
prime-set limit interaction (TeamForever `PrimeSetLimit=3`).

## 4. Career personalities: registration & pool exclusion

`AthletePersonalitySettingObject` fields: `rarity:
AthletePersonalityRarity`, `abilityMax: SerializableDictionary<
AthleteAbilityFlags,int>`, `iconUrl`, `valueTable`, `effector`,
`athleteTags`, `emotionChance: Vector2Int`,
`teamBuildingCostPercentage`, `needPrefers:
List<SettingRef<AthleteContractPreferSetting>>`. **No `canLearn`-style
opt-out exists** — Heroes' decision to build-but-not-register stands.
Runtime: `AthletePersonality.Spawn(setting, athlete)` adds to
`athlete.C_Data.Personalities` and connects entities; save data stores
the setting reference. `AthletePersonalityRejectData` holds two
`SettingRef<AthletePersonalitySetting>` (mutual-exclusion pairs exist
in data, authoring surface unconfirmed).

Registration design (gated, in order):
1. Do not register until (a) effector missions for match-start
   settlement exist, and (b) record persistence is solved (no official
   per-mod save API found; `OnSaveDataLoading/Saved` hooks exist but
   the save-data extension shape is unconfirmed).
2. When registering: `rarity` at the top band (current designed SR)
   to minimise generation dilution, `abilityMax` = designed cap,
   `emotionChance`/`teamBuildingCostPercentage` neutral, no
   `needPrefers` until contract-preference semantics are confirmed.
3. Pool exclusion when toggled off: simply don't `AddObject` on new
   run. There is no official way to exclude a *registered* personality
   from generation, and `RemoveObject` on vanilla personalities is
   out of bounds. If in-game testing shows registered-but-inert
   personalities leaking into athlete generation with no settlement
   effect, registration stays gated behind the personality toggle
   defaulting ON only after settlement works.
4. Settlement: match-start bonus from `CareerRecordState` via
   effector mission on `LogicEntity_Battle.BehaviourOpIds.OnBattleStart`
   (or athlete-entity equivalent), applied as ability adjustment,
   capped, toggle-checked; totals retained when toggled off
   (design §4), accrual stops.

Unknowns: how athletes acquire personalities (generation weights by
rarity/tags?), reject-pair authoring, save extension shape, whether
`abilityMax` alone produces a visible effect without missions.

## 5. Objective battle hooks (Baron / dragon souls / recon lamp)

State model exists (`Objectives.cs`: Baron Power 15 map rounds, soul
unlock at 2 dragon wins, recon every 15 rounds / reveal 8 / cost 1).
Battle-event surface found in `LogicEntity_Battle.BehaviourOpIds`:
`OnKillMonster`, `OnSpawnWildMonster`, `OnBossSpawn`, `OnBossDie`,
`OnMiniBossSpawn`, `OnMiniBossDie`, `OnMiniBossCounterStart/End`,
`OnPioneerSpawn`, `OnBattleTeamGetPioneer`, `DoBattleSpawnTeamMonster`,
`SetMonsterSpawnCounter`, plus turn/phase ops
(`OnBattleTurnStartOne/Two`, `OnBattleTeamPhaseActionStart/End`) for
map-round ticking, and team ops `DoAddNewCardSetHero` (recon-lamp
grant), `DoStatusAdd` (team/unit buffs: Baron Power, soul effects),
`DoChangeMonsterCounter`. `Battle.Co_RefreshMonster(team, …)` and
`TryGetMonsterInTeamRegion` confirm monster/objective units are
team-region based. Which op corresponds to dragon vs baron vs pioneer
takedowns, and the parameter layout (killer team? unit?), is **not**
derivable from signatures alone — needs in-game logging experiment:
register a temporary effector listening to
`OnKillMonster/OnBossDie/OnMiniBossDie/OnPioneerSpawn` and dump
`BehaviourOpInvokeContext` contents during a dragon/baron fight.

Design once identified:
- Objective tracker effector (registered on a carrier setting object)
  feeds `ObjectiveMatchState.OnDragonWin/OnBaronWin` for the winning
  team; soul/Baron buffs applied via `DoStatusAdd` with our status
  settings, durations in map rounds ticked on turn-start ops.
- Recon lamp: every 15 map rounds, if Evelynn is in the match, grant
  the 1-cost recon card to the opposing team via `DoAddNewCardSetHero`;
  hit/miss feeds `EvelynnBelief` (Map AI) and reveal state.
- Toggles `Content.Objectives.Baron/DragonSouls` gate registration
  and state transitions (already modelled); MatchAI.Map only *values*
  objectives, it does not own them.

## 6. Exact Compat/Harmony shopping list (not implemented)

Only if the user approves staged Harmony (design §10), in priority order:
1. `AgentAI.Co_Action(DataAction)` — draft choice substitution.
2. `BattleTeamAgentScriptAI.Co_OnTeamPhaseAction()` (or
   `AIHelper.Co_SearchCurrentPlan()`) — card/map plan substitution,
   *only if* the official agent-swap experiment (§2.3) fails.
3. Damage pipeline classification + crit exceptions
   (`Content.Compat.DamageClassification`) — target TBD by damage-op
   investigation; effector missions may already suffice.
4. Card-cost pipeline (`Content.Compat.CardCostPipeline`) — target
   TBD; check `DoSetCardEnergyCostOverride`-style ops first
   (Equipment already uses a cost-override behaviour).
5. Draft-pool filtering (`Content.Compat.DraftPoolFilter`) — only if
   `heroKeys` filtering proves insufficient in-game.
Each patch: named target, prefix/postfix only, fail-soft, listed in
PATCHES.md, Harmony built from pinned source with source shipped.

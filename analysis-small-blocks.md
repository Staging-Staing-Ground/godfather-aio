# Small Blocks — Static Analysis (clean-room reference)

Scope: `3850101481` (medal), `3385093446` (Hell custom team),
`3404459475` (team forever), `3660837269` (anti-AI) under
`reference-mods/`. Method: file inventory, JSON, ASCII/UTF-16 strings,
#US user-string heap, and ECMA-335 metadata tables (AssemblyRef / TypeRef /
TypeDef / Field / MethodDef / MemberRef / MethodSpec / ImplMap) parsed
statically. **No DLL was executed, loaded, or IL-decompiled.** Behaviour
below is inferred from names, signatures, constants in metadata, user
strings, and localization; anything only visible in IL bodies (literal
arguments, enum values, branch order) is flagged as unknown. No code is
copied; this is a functional/API summary for reimplementation.

AIO context: personal use, every block toggleable, all toggles default ON,
Chinese first + English, new save + all DLC only.

## Common findings

- All four are single-DLL C# plugins targeting **.NET Standard 2.1**
  (`*.deps.json`, where present, lists only the plugin itself), subclassing
  **`Mod.ModScrptBase`** (sic) from `Assembly-CSharp`.
- Assembly references are only: `netstandard`, `Assembly-CSharp`, `Utility`,
  and (except Hell) `UnityEngine.CoreModule`; team-forever and anti-AI also
  reference `Utility.GameSystem`. No third-party libraries.
- **No P/Invoke**: zero `ImplMap` rows, zero `ModuleRef` rows in all four.
  The only native PE import is the standard `mscoree.dll` / `_CorDllMain`.
- **No suspicious capability references**: no member/type references to
  network (`HttpClient`, sockets, web requests), process launching,
  registry, file/directory IO, environment variables, credentials/tokens,
  clipboard, crypto, dynamic assembly loading, or emit. Keyword scan over
  type/member names and raw strings found only benign hits
  (`AssemblyFileVersionAttribute`, anti-AI's reflection getters below).
- Reflection use is minimal: medal and team-forever only call
  `GetType().Assembly.FullName` (for a log line). Anti-AI uses
  `Type.GetMethod(string)` + `MethodBase.Invoke` — see its section.
- PDBs are shipped and embed the authors' local Windows build paths
  (privacy noise; do not redistribute). PDB reference-assembly lists
  (e.g. `System.Net.*`) are compiler reference packs, **not** evidence of
  use — actual AssemblyRefs above are the ground truth.
- SHA-256 of DLLs as received:
  - medal `Src.dll`: `932e5d98eee58e9de29d87f2fb3fa83add69c158a672c8315e8ed43f94e9f661`
  - Hell `CreatClub.dll`: `dbf9242a5e788cdce03a5ae5cd146a35e48227c007dd059985bb6780615d42fd`
  - team-forever `Longage.dll`: `29ac28de6f424d7f3887c3b813d448285916b663fd4e229d6e4a3f209202778c`
  - anti-AI `Src.dll`: `bc2ed464805b1f3be498280fcea72e2a1d8290a33df153a1755befe4429fcf77`

---

## 1. 3850101481 — 勋章无限配置 / Unlimited Medal Config (v1.0.0)

Files: `mod.json`, `Dll/Src/Src.dll` (10,752 B) + pdb + deps.json.
No localization, no textures, **no mod options** (AIO toggle is our addition).
Defined type: `MedalUnlimitedConfig.MyModScript : Mod.ModScrptBase`.
Constants: `Tag = "[MedalUnlimited]"`, `SlotHeadroom = 3` (int).

### Hooks / methods defined
- `OnModInit(ModInitContext)` — appears to only log init + assembly name.
- `OnSettingObjectLoaded(SettingObjectLoadedContext)` — enumerates medal
  settings and logs counts (total / fixed / hidden / default-owned).
- `OnGameEntered(Game)` — logs player club medal status
  (`ConfigLimit`, configured count, owned count); null-guards with warnings.
- `OnBattleEntered(Battle)` — main entry: resolves player club, applies config.
- `OnBattleStart(Battle)` — verification/logging of effective medals.
- private static `ApplyUnlimitedMedalConfig(Club club, string source)`.

### API referenced
- `Utility.SettingSystem.SettingObjectLoadedContext.GetObjects<ClubMedalSettingObject>()`
  → `IEnumerable<ClubMedalSettingObject>`; fields `fixedMedal`, `isHidden`,
  `defaultMedal` (all bool) on `GameMain.ClubSystem.ClubMedalSettingObject`;
  `Utility.SettingSystem.Setting.Key` (string).
- `GameMain.Game.ClubPlayer : Club`; `Battle.Context : Battle+RunContext`,
  `RunContext.PlayerClub : Club`, `Battle.Game : Game`,
  `Battle.Type : BattleTypes`; `Club.IsPlayer : bool`.
- `Club.C_Medal : Club+MedalComponent` with:
  - `ConfigLimit : int` (get/set)
  - `ConfigMedals : HashSet<ClubMedalSetting>`
  - `StoreMedals : Dictionary<ClubMedalSetting, bool>`
  - `EffectiveMedals : HashSet<ClubMedal>`
  - `AddConfig(ClubMedalSetting)`
- `ClubMedalSetting.FixedMedal : bool`, `.IsHidden : bool`.
- `UnityEngine.Debug.Log/LogWarning/LogError`, `Math.Max`, LINQ `Select`,
  `String.Format/Concat/Join` (logging).

### Inferred behaviour
On battle entry (player club only; skips null/non-player with log lines):
raises `ConfigLimit` to at least (configurable owned medals + `SlotHeadroom`
3) via `Math.Max(old, needed)`, then iterates `StoreMedals`, skipping fixed
medals, hidden medals, and already-configured ones, calling `AddConfig` for
the rest. Logs added/skipped-fixed/skipped-hidden/redundant/failed counts and
the names (`Setting.Key`) of newly added and failed medals. `OnBattleStart`
only verifies/logs `EffectiveMedals` count (incl. fixed) and warns if
configured-but-none-effective. Extensive Chinese log output throughout.

Unknowns (IL-only): exact meaning of the `StoreMedals` bool value
(owned/unlocked assumed), whether `OnGameEntered` also applies (strings
suggest log-only there), and failure detection around `AddConfig`
(return type is void, so "failed" is presumably inferred by re-checking
`ConfigMedals.Contains`).

AIO notes: trivially toggleable at `OnBattleEntered`. Raised `ConfigLimit`
persists in the save even if the block is later disabled — acceptable for
new-save scope, but worth a spec note. Consider sub-toggles
`UnlimitedSlots` / `AutoEquipAll` and much quieter logging.

---

## 2. 3385093446 — 地狱难度自建队伍 / Hell difficulty custom team (v1.0.0)

Files: `mod.json`, `Dll/CreatClub/CreatClub.dll` (5,120 B) + pdb + deps.json.
No localization, no options, no UnityEngine reference (no logging).
Defined type: `ExampleModScriptProject.MyModScript : Mod.ModScrptBase`
(template namespace left unchanged).

### Hooks / methods defined
- Only `OnSettingObjectLoaded(SettingObjectLoadedContext)`.

### API referenced
- `Utility.SettingSystem.SettingCenter.LoadAndInitSettings(bool)` (static),
  `SettingCenter.IsLoaded() : bool` (static).
- `GameMain.BuiltinGameCustomPresetSettings.Hell : Guid` (static field).
- `SettingObjectLoadedContext.GetObject(Guid) : ISettingObject`,
  `.RemoveObject(ISettingObject)`, `.AddObject(ISettingObject)`.
- `GameMain.GameCustomPresetSettingObject.presetValues :
  SerializableDictionary<string, Utility.ValueStruct.Value>`
  (dictionary `set_Item(string, Value)`; implicit `Value(bool)` conversion).
- `GameMain.GameCustom` type is referenced but no member of it is —
  possibly only used via `Object.ToString()`.

### Inferred behaviour
At setting-load time: ensures settings are loaded
(`IsLoaded` / `LoadAndInitSettings`), fetches the Hell preset object by its
builtin GUID, removes it from the context, sets one boolean entry in its
`presetValues` to `true` (the custom-club-creation flag, presumably), and
re-adds the object. Sole user string is the error message
`获取Hell配置失败` ("failed to get Hell configuration"), thrown as an
`Exception` if the preset is missing.

Unknowns (IL-only, important): **the exact `presetValues` key string** —
there is no candidate key in the user-string heap, so it is likely derived
at runtime (e.g. an enum `ToString()`), and the exact remove/re-add
ordering. Clean-room implementation needs the game's preset key name from
game data/API, not from this DLL. Achievement impact remains unknown.

AIO notes: toggle = simply skip the preset mutation. Must run at
`OnSettingObjectLoaded` before new-game creation reads presets; changing
the toggle mid-save presumably has no effect on an existing run, which fits
the "takes effect on new run" rule.

---

## 3. 3404459475 — 组一辈子战队吧!!! / Team Forever (v1.0.0)

Files: `mod.json`, `Dll/Longage/Longage.dll` (7,168 B) + pdb,
`Localization/{Chinese,English}/ModOptions.json`. No deps.json.
Defined type: `Longage.LongageModScript : Mod.ModScrptBase`.

### Options / settings
Five boolean options registered via
`ModInitContext.AddBoolOption(string, bool)` and read via
`GetBoolOption(string) : bool`. Option keys are string constants
`Longage`, `HeroAdaption`, `PrimeSetLimit`, `PotentialRank`, `HeroPool`
(note: field `LongageUse` holds the key `"Longage"`). Localization
(`ModOptions.json`, top-level key = mod name):

| Key | Chinese | English |
|---|---|---|
| `Longage` | 五个位置选手职业寿命增加99 | Career lifespan +99, all five positions |
| `HeroAdaption` | 五个位置选手全英雄适配性S | S adaptability to all heroes |
| `PrimeSetLimit` | 五个位置选手特性组上限3 | Prime/trait-set limit 3 |
| `PotentialRank` | 五个位置选手能力成长性S+ | S+ ability-growth potential |
| `HeroPool` | 五个位置选手英雄池上限13 | Hero-pool cap 13 |

Localization quirk: the English file's top-level key is
`"Form a team for a lifetime!!!"` while `mod.json`'s English name is the
Chinese title — likely why English UI showed untranslated strings.
Default values passed to `AddBoolOption` are IL literals (unknown);
AIO defaults all ON regardless.

### Hooks / methods defined
- `OnModInit(ModInitContext)` — logs `Hello, world! <- From mod [...]`,
  registers the five options.
- `OnGameEntered(Game)` — applies enabled effects.

### API referenced
- `Game.ClubPlayer : Club`, `Utility.GeneralObject.GeneralObject.Id : Guid`,
  `Game.GetClubById(Guid) : Club` (redundant-looking re-resolve of player club).
- `Club.GetAthlete(HeroRoleFlags) : Athlete`
  (`GameMain.UnitSystem.HeroRoleFlags` — iterated over the five positions;
  static array initialisers of 20/28/20 bytes suggest int/enum arrays of
  5, 7, and 5 entries: roles, hero classes, ability flags).
- `Utility.GameSystem.LogicFrameworkX.LogicObject<Athlete, LogicEntity_Athlete>.Entity`.
- On `LogicFramework.LogicEntity_Athlete` (all void, "GetBehaviour_" prefix
  despite returning void here):
  - `GetBehaviour_DoAddCareerLife(int, CareerLifeChangeReason)`
  - `GetBehaviour_DoSetHeroAdaption(HeroClassTypes, HeroClassAdaption)`
  - `GetBehaviour_DoAddPrimeSetLimit(int)`
  - `GetBehaviour_DoSetAbilityPotentialRank(AthleteAbilityFlags, AbilityPotentialRank)`
  - `GetBehaviour_DoAddHeroPoolCount(int)`

### Inferred behaviour
For each of the five starting athletes of the player club, per enabled
option: add career life, set hero-class adaption (per hero class) to S,
add prime-set limit, set ability potential rank (per ability flag) to S+,
add hero-pool count. Exact integer arguments and enum values are IL
literals (unknown from metadata): localization implies +99 life, but
"limit 3" / "cap 13" are probably reached via additive amounts
(e.g. +2 / +N), so parity needs the vanilla baselines from game data.

**Stacking hazard (important):** three of the five effects are additive
(`DoAdd*`) and the hook is `OnGameEntered`, so leaving the original mod
enabled across repeated save loads likely re-applies and stacks them —
consistent with the author's "apply, then disable" instructions. The AIO
must apply additive effects **once per save** (guard flag / only on new
run creation) since our toggles default ON. The two `DoSet*` effects are
idempotent. Also note: no `LogError`/exception member refs — missing
athletes (e.g. during new-save creation) likely throw, matching user
reports; AIO should null-guard.

---

## 4. 3660837269 — 窝要验牌 / Anti-cheat for AI (v2.0.0)

Files: `mod.json`, `Dll/Src/Src.dll` (9,728 B) + pdb + deps.json,
`Localization/Chinese/Trait.json`, `Localization/English/Tait.json`
(filename typo preserved), `Texture/Trait_Verify_Card.png`
(28,983 B; plain PNG, no text chunks).
Defined type: `RedTemperMod.RedTemperModScript : Mod.ModScrptBase`.
No mod options in the original (AIO adds the toggle).

### IDs / localization keys
- Trait key: `TRAIT_VERIFY_CARD` (Name/Effect/Status/CoolDown);
  effect text: on AI cheat, player gains 1 tactical point and adds card
  `[l_card:"SC10015"]` （智库） to hand.
- GUID user strings (roles inferred, assignment IL-only):
  `23F3A513-7376-4FB8-A483-C6478BA45862`,
  `c5b9f96e-54d2-453d-9f66-9a36eb58693b`,
  `0a55725f-9e27-464d-b9bc-3fbc0e8acb4f`
  (trait setting Id / effector Id / 智库 card setting Id in some order).
- `MT00001`, `MT00078`, `MT00090` — keys passed to
  `SettingObjectLoadedContext.GetObject<TraitBattleCardsSettingObject>(string)`,
  i.e. existing trait battle-card slot templates added to the trait.
- Texture path string: `Texture/Trait_Verify_Card.png`.

### Hooks / methods defined
- `OnModInit(ModInitContext)` — log only (`[窝要验牌] MOD已加载！`).
- `OnSettingObjectLoaded(SettingObjectLoadedContext)` — builds and
  registers the trait (via helper below), `context.AddObject(...)`.
- `AddAthleteTrait_VerifyCard_CardLifecycle(SettingObjectLoadedContext)`
  with four lambdas taking `BehaviourOpInvokeContext` and returning
  `Utility.MissionSystem.Mission`.
- `HandleCardAcquisitionEvent(BehaviourOpInvokeContext)`.
- Field: `aiAcquiredCards : Dictionary<Guid, HashSet<Guid>>`
  (team Id → acquired card Ids).

### API referenced
- Trait construction: `GameMain.AthleteSystem.AthleteTraitSettingObject`
  (`.ctor`), `ScriptableSettingObject.Id : Guid` (set),
  `UnityEngine.Object.name` (set), fields `traitTextureUrl : string`,
  `cardsSlot : List<TraitBattleCardsSettingObject>`,
  `isForbiddenForAI : bool`,
  `traitRequest : List<HeroRoleFlags>` (roles the trait can roll for —
  exact values IL-only, presumably all five),
  `effector : EffectorSettingObject`.
- `EffectorSettingObject.AddBehaviourMission(Guid,
  Func<BehaviourOpInvokeContext, Mission>)` registered for
  `LogicEntity_Battle+BehaviourOpIds.OnBattleStart`,
  `.OnCardEffectConfirm`, `.OnBattleEnd` (static Guid fields) — plus an
  "OnCardAddToHand" listener whose failure is logged
  (`挂载OnCardAddToHand事件监听器失败`), likely the fourth lambda.
- Event context: `OpInvokeContext.GetParam(int) : Value`,
  `Value.AsObj<T>()` instantiated as `<LogicEntity_BattleCard>` and
  `<LogicEntity_BattleTeam>`, `Value.AsInt(RoundingType)`,
  `OpInvokeContext.CurrentEntity : LogicEntity`, `LogicEntity.Id : Guid`.
- **Reflection**: `Type.GetMethod(string)` + `MethodBase.Invoke(object,
  object[])` with user-string method names `GetProperty_CardTeam` and
  `GetProperty_CardAICantUseInDraw` — i.e. it reflectively calls two
  property getters on the battle-card entity that it does not reference
  directly (presumably non-public or otherwise awkward API). This is the
  only reflection-invoke in the four mods; targets are named game getters,
  but a clean-room version should prefer direct API access if available.
- Trait/team navigation: `LogicEntity_AthleteTrait.GetProperty_Athlete`,
  `LogicEntity_Athlete.GetProperty_UnitHero`,
  `LogicEntity_Unit.GetProperty_Team : LogicEntity_BattleTeam`.
- Rewards: `LogicEntity_BattleTeam.GetBehaviour_DoEnergyGainIgnoreLimit(int)
  : Mission` (tactical-point refund, ignores cap) and
  `GetBehaviour_DoAddNewCardSetHero(BattleCardSetting, LogicEntity_Unit,
  BattleCardStates, CardLocationTypes, int, bool, int, Value, Value)
  : Mission`, combined via `Missions+Composite.Sequential(Mission, Mission)`;
  card setting fetched via `SettingCenter.GetSetting<BattleCardSetting>(Guid, bool)`.
- `Guid.Parse`, `Debug.Log/LogWarning/LogError`, dictionary/hashset ops.

### Inferred behaviour
Registers a player-only athlete trait (`isForbiddenForAI`, all roles).
During battle it records every card the AI team acquires
(`HandleCardAcquisitionEvent`, keyed by team/card GUIDs, with acquisition
source/state logged). On card-effect confirmation, if an AI card was played
without having been recorded as acquired — and/or its
`CardAICantUseInDraw` ("AI can't use from draw pile") flag says it should
not have been playable from the draw pile — it treats this as AI cheating
and triggers the reward: +1 tactical point (energy, ignore limit) and add
one 智库 (`SC10015`) card to the player's hand, as a sequential mission.
State is cleared at battle start/end. Log strings confirm each step,
including separate try/catch logging around refund and card-add.

Unknowns (IL-only): exact detection predicate combining
recorded-acquisition vs `CardAICantUseInDraw`, event parameter indices,
reward argument values (energy amount = 1 per localization), GUID-to-role
assignment, and how the OnCardAddToHand listener is attached.

AIO notes: single toggle as decided; when OFF, do not register the trait
at all (new-save scope makes this safe). Detection quality is the main
parity risk — needs battle-event semantics from game API/data.

---

## Cross-block implementation notes for the AIO

1. Shared entry pattern: one `ModScrptBase` subclass; `OnModInit` registers
   bool options (`AddBoolOption(key, true)`), `OnSettingObjectLoaded`
   registers content/preset mutations, `OnGameEntered` applies club/athlete
   effects, battle hooks for medal/anti-AI. Option keys need namespacing
   (originals use bare keys like `Longage`); localization top-level key must
   match the AIO mod name in both languages (team-forever's mismatch is a
   cautionary example). Chinese first, English second.
2. Additive team-forever effects need a once-per-save guard; medal
   `ConfigLimit` raise persists in save; Hell preset mutation is
   setting-load-time only. All compatible with "toggle applies on new run".
3. Open items needing game API/data (not derivable from these DLLs):
   Hell `presetValues` key; vanilla baselines for prime-set limit /
   hero-pool cap and enum values for S adaption / S+ potential /
   `CareerLifeChangeReason`; `StoreMedals` bool semantics; anti-AI event
   parameter layout and `CardAICantUseInDraw` accessibility without
   reflection; GUID role assignment in anti-AI if ID parity is desired
   (new-save scope means fresh GUIDs are fine).
4. Security posture of originals: nothing in metadata/strings suggests
   malicious capability in these four; the only notable technique is
   anti-AI's reflective getter invocation. This is not proof of safety
   (IL was not inspected), which is precisely why the clean-room rewrite
   remains the right call.

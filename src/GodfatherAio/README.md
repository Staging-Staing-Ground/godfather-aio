# Godfather AIO — Phase 1

Clean-room, personal-use replacement for the small blocks of Li's
*Esports Godfather* modlist. One C# plugin (`Mod.ModScrptBase` subclass),
every block toggleable in the in-game mod options, **all toggles default ON**,
Chinese first + English. Toggle changes take effect on a new run
(medal config also applies on the next battle entered).

## Blocks in Phase 1

| Block | Toggle(s) | Behaviour |
|---|---|---|
| MedalLimit | `MedalLimit.Enabled`, `.UnlimitedSlots`, `.AutoEquipAll` | Slot cap = owned configurable medals + 3; auto-configures all owned non-fixed, non-hidden medals on battle entry. Manual deselection still works for that match. Raised cap persists in the save. |
| HellCustomTeam | `HellCustomTeam.Enabled` | Flips `GameCustom.ClubCreate` to `true` in the builtin Hell preset at setting-load time; all other Hell values untouched. New runs only. |
| TeamForever | `TeamForever.Enabled`, `.Longage`, `.HeroAdaption`, `.PrimeSetLimit`, `.PotentialRank`, `.HeroPool` | Five starters: career life +99, S adaption all hero classes, prime-set limit 3, S+ potential all abilities, hero-pool cap 13. Idempotent / once-per-save guarded (see below). |
| AntiAiCheat | `AntiAiCheat.Enabled` | Player-only prime trait 窝要验牌 (all roles). Records AI cards acquired into hand; an AI card confirmed without a recorded acquisition refunds 1 tactical point and adds a 智库 (`SC10015`) to hand. |

### TeamForever stacking guard

The original mod re-applied additive effects on every save load. Here:
prime-set limit and hero-pool cap are topped up to their target using the
current value (re-entry adds 0), career life is only boosted while below 99,
adaption/potential are plain sets, and an in-session athlete-id guard prevents
repeat processing. Net effect: once per save, safe to leave enabled.

## Build

Requires the game's assemblies in `../../reference-game/Managed/`
(`netstandard`, `Assembly-CSharp`, `Utility`, `Utility.GameSystem`,
`UnityEngine.CoreModule`) — the user's own copies, not redistributed.

```bash
bash build.sh
# equivalent core compile command:
~/workspace/tools/dotnet/dotnet \
  ~/workspace/tools/dotnet/sdk/8.0.428/Roslyn/bincore/csc.dll \
  /target:library /langversion:8.0 /optimize+ /nostdlib+ \
  /out:dist/GodfatherAIO/Dll/GodfatherAio/GodfatherAio.dll \
  /reference:reference-game/Managed/mscorlib.dll \
  /reference:reference-game/Managed/System.Core.dll \
  /reference:reference-game/Managed/netstandard.dll \
  /reference:reference-game/Managed/Assembly-CSharp.dll \
  /reference:reference-game/Managed/Utility.dll \
  /reference:reference-game/Managed/Utility.GameSystem.dll \
  /reference:reference-game/Managed/UnityEngine.CoreModule.dll \
  src/GodfatherAio/GodfatherAioScript.cs src/GodfatherAio/AioOptions.cs \
  src/GodfatherAio/Blocks/*.cs
```

`build.sh` assembles the installable mod folder at `dist/GodfatherAIO/`:

```
GodfatherAIO/
  mod.json
  Dll/GodfatherAio/GodfatherAio.dll
  Localization/{Chinese,English}/{ModOptions.json,Trait.json}
  Texture/Trait_AioVerifyCard.png
```

Copy that folder into the game's local `Mods` directory (or publish via the
official Mod Tool) and enable **Godfather AIO** in the in-game mod menu.
Start a **new save** (game + all DLC) — Phase 1 does not promise compatibility
with saves made under the original mods.

## Safety properties

- No network, file, process, registry, reflection, or P/Invoke APIs anywhere
  in the source; only Unity `Debug` logging.
- Every block checks its toggle before acting; a disabled AntiAiCheat block
  does not register its trait at all.
- All handlers are exception-guarded and degrade to no-ops.

## Known unknowns (verify in-game)

1. Anti-AI: whether battle behaviour ops reach trait effectors with the
   assumed parameter layout, and whether initial-hand cards emit
   `OnCardTransferEnter` (if not, early AI plays may false-positive).
2. Anti-AI: trait card-slot templates `MT00001/MT00078/MT00090` and card key
   `SC10015` are base-game keys; if a future patch renames them, the trait
   still registers and the energy refund still works, but the card grant
   silently skips.
3. Hell: achievement impact of custom-team Hell runs is untested.
4. Option hook order: options are registered in `OnModInit` and read in later
   hooks; if setting-load ever ran first, defaults (all ON) would apply for
   that load.

## Phase 2B — Merged equipment framework + first item batch

`Blocks/Equipment/` contains a data-driven registry of all **93 merged
entries** (62 Hero-only, 18 overlap, 13 LoL-Equipment-only) generated from
`data/items.json`. Entries with `Implemented=false` are data only: they are
never registered as settings and never injected into the equipment pool, so
no stub item can appear in-game.

Options (group `Equipment`, all default ON): `Enabled`, `AddImmediately`
(append implemented items to the default equipment pool), `AllowAIUse`
(zeroes AI selection weights when off), and per-system toggles
`GrievousWounds`, `Penetration`, `Execute`, `Revive`, `Mana`,
`AbilityHaste`, `MoveSpeed`, `Stacking`, `SupportActive`.

Shared subsystems (`EquipmentSystems.cs`): grievous wounds, burn, armor
shred, revive stacks, Mejai stacks, Jak'Sho charge/armor, Rod growth,
Heartsteel growth, Abyssal aura, and support-active charges as first-class
unit statuses (layer = stacks, additive layer combiner); penetration and
execute helpers; mana / ability-haste / move-speed charge resources
(consume 20: haste draws a card, mana sets a -1 cost override on the
hero's hand cards and is tracked for transform lines, move-speed grants
the 0-cost roam derived card). Derived cards (`DerivedCards.cs`): roam
card plus Knight's Vow / Locket / Redemption / Shurelya's actives,
granted every 4 phase starts. Item/status/card icons are user-supplied
personal-use copies — see `docs/item-icons.md` for provenance.

### Implemented (31 LoL-Equipment entries)

Infinity Edge (stat item), Randuin's Omen, Bloodthirster, Rabadon's
Deathcap, Thornmail, Liandry's Torment, Void Staff, Lord Dominik's
Regards, Mortal Reminder, The Collector, Guardian Angel (last-slot),
Mejai's Soulstealer, Warmog's Armor, Heartsteel (nearby-enemy proc +
permanent max-HP growth status), Jak'Sho, Overlord's Bloodmail, Rod of
Ages (mana cap/charge + growth stacks: +1 attack/+10 max HP per stack,
max 20), Manamune→Muramana, Archangel's Staff→Seraph's Embrace
(transform at 120 mana consumed), Essence Reaver, Knight's Vow, Locket of
the Iron Solari, Redemption, Shurelya's Battlesong, Black Cleaver,
Serpent's Fang, Abyssal Mask (haste + nearby-enemy magical-resistance
aura), Spirit Visage, Morellonomicon. Support-item actives are derived
cards granted every 4 phase starts (designed numbers, original wording).

Flat stats/price/category in the registry are designed defaults for this
batch; documented effect numbers are implemented as written in
`ItemEffects.cs` and the ZH-first + EN `Equipment.json`/`UnitStatus.json`
localization (original wording).

### Stubbed (62 Hero-only entries)

All 62 Hero-Battleground-only items are registry data only
(`Implemented=false`), pending Phase 4 hero/damage-classification work.
They do not register, do not enter the pool, and have no localization yet.

### Equipment unknowns (verify in-game)

1. Damage-event behaviour-op parameter layouts are undocumented; handlers
   scan params for the other unit / first number and no-op if absent.
   Randuin's crit-only trigger therefore currently shields on any damage.
2. Property-op combiner semantics assumed additive (grievous −0.5 cure,
   +0.25 healing/shield multipliers, +0.70 equipment attack ratio).
3. Penetration unit assumed fractional (0.40/0.50); Serpent's Fang flat
   15 may need rescaling.
4. Mana payoff sets a -1 cost override on the hero's current hand cards
   (`DoSetCardEnergyCostOverride`); override persistence across
   draw/discard and stacking with other overrides is unverified.
   Derived cards are registered as no-target Strategy cards with an
   `OnConfirmEffect` effector mission — whether they are directly
   playable, and whether the AI plays them, is unverified. The roam
   card moves the hero forward 1 cell (no direction choice, no
   return-to-hand behaviour yet).
5. `AddImmediately` appends to `HeroEquipmentsDefaultSettingObject`
   pools; whether version rotation also draws from that list, and whether
   registered-but-not-added items can appear, needs an in-game check.
6. Item icons are copied to `Texture/items/<slug>.png`, status icons to
   `Texture/status/`, card covers to `Texture/cards/` (user-supplied,
   personal use; provenance in `docs/item-icons.md`). Whether
   `statusTextureUrl`/`cardCoverUrl` resolve mod-relative paths the same
   way `heroEquipmentIconUrl` does needs an in-game check.
7. Heartsteel/Abyssal numbers and the support-active charge cadence
   (4 phase starts) are designed defaults, not documented parity.
   Growth statuses are battle-scoped (units respawn per battle), so
   Rod/Heartsteel growth rebuilds each match.

## Phase 4 status (integration)

All Phase 4 streams are integrated into `build.sh` / the entry script and
the full build compiles clean (only pre-existing CS0649 warnings for
never-assigned MatchAI candidate/context fields, which are populated by
future adapters):

- **Heroes**: reusable `HeroBuilder` plus Ahri, Pyke, Kindred, Jhin join
  Janna as fieldable heroes (5/18). Remaining 13 stay registry-only and
  out of all pools. Cards/mastery trees are still template placeholders;
  ability mechanic models await confirmed battle hooks.
- **Equipment**: all 93/93 merged items implemented (the 62 Hero-only
  entries above are no longer stubbed — see `Blocks/Equipment/README.md`;
  numbers are designed defaults for veto, icons for Hero-only items are
  placeholder paths).
- **Live Reactions**: post-match panel, commentary/interview/MVP engine
  (+493 original ZH+EN records), FX frame player, crowd audio and
  4-phase music (own WAV decoder, no UnityWebRequest), highlight rails,
  bounty tracker. `build.sh` packages user-supplied personal-use assets
  into `Assets/Live/` per `Blocks/Live/ASSETS-PROVENANCE.md`, converting
  music OGG→WAV with ffmpeg (large: ~257 MB WAV). Enemy-turn music phase
  has no public turn signal yet and native BGM is untouched, so music is
  additive until verified in-game.
- **MatchAI**: draft/item/card/map decision models + compat registry,
  wired into `OnModInit`/`OnSettingObjectLoaded`; officially applies the
  draft profile retune of `BanPickAISettingObject`. No AI decision
  callback exists in the official API, so choice substitution for
  draft/cards/map remains inert pending a Compat/Harmony decision (or the
  risky official agent-swap experiment) — see
  `docs/matchai-traits-objectives.md`. Compat fixes have their own toggle
  tree and stay on when MatchAI is off.
- **Localization**: MatchAI options merged; ModOptions now 92 keys in each
  of Chinese/English, ZH-first.

Safety audit (Phase 4): no network, process, registry, reflection, or
P/Invoke APIs in `src/`; `UnityWebRequest` appears only in comments and
one log string; the only file IO is `SafeModFile` (mod-folder-contained
reads of the mod's own content/assets).

## Phase 5 status (integration)

All Phase 5 streams are integrated into `build.sh` / the entry script and
the full build compiles clean (only the 22 pre-existing CS0649 MatchAI
warnings):

- **Heroes**: Camille, Kayn, Thresh, Zed, Evelynn, Anivia, Qiyana, Viego,
  Kai'Sa, Aphelios, Yone join the Phase 4 five — 16/18 fieldable.
  Shuangjin/Essa (original heroes) are pending integration. Ability
  mechanic models still await confirmed battle hooks; numbers are
  designed defaults for veto.
- **HeroCards**: Q/W/E/R cards + M3/M5/M7 mastery trees for
  Janna/Ahri/Pyke/Kindred/Jhin, wired after `HeroesBlock` in
  `OnSettingObjectLoaded` (rewrites `cardsRef`/`masteryTreeRef`).
  Remaining heroes' cards/mastery pending.
- **Traits**: all 30 role traits wired with effector missions
  (`canLearn` flips on when criteria met), 10 career personalities
  registered with settlement missions reading the game's own lifetime
  counters, Baron Power / 6 dragon souls / Evelynn recon-lamp objective
  hooks. Wired in `OnModInit` (after Heroes), `OnSettingObjectLoaded`
  (after HeroCards), `OnBattleStart`/`OnBattleExited`.
- **Icons**: original generated icons for all 93 items + 34 card covers
  (`tools/generate_item_icons.py`, `docs/item-icons-generated.md`).
- **Music**: packaged WAVs resampled to 22050 Hz mono in `build.sh`
  (was 44100 Hz stereo, ~257 MB; now ~64 MB). Background-music fidelity
  trade-off, documented in `build.sh`.
- **Localization**: Traits localization merged into the main tree;
  detailed Trait/Personality/Objective descriptions replaced the Heroes
  placeholder summaries (48 fields/language). ZH/EN key parity verified
  for every file; ModOptions now 99 keys/language.

Safety audit (Phase 5): no network, process, registry, reflection, or
P/Invoke APIs in `src/`; `UnityWebRequest` appears only in comments and
one log string; the only file IO is `SafeModFile` (mod-folder-contained
reads). Everything remains in-game untested.

## Phase 6 status (integration)

Shuangjin/Essa integrated (18/18 heroes fieldable) with Q/W/E/R cards +
M3/M5/M7 mastery for all 18 heroes (72 cards, 108 mastery items);
`mod.json` `0.6.0-phase6`. Core/lite/full/source packages built and
hash-verified (see `docs/TESTING.md`).

## Phase 7 status (integration)

All Phase 7 streams integrated into `build.sh` / the entry script;
full build compiles with **zero warnings** (MatchAI CS0649s resolved),
`mod.json` `0.7.0-phase7`, DLL SHA-256
`ba075943151baaaad92bd17477ec80e532f270b717ce11821671eec073b510b6`.
Packages held at Li's request — no Phase 7 zips.

- **HeroAbilities**: effector missions wired for all 18 heroes'
  abilities (52 abilities) directly on `HeroAbilitySettingObject.effector`,
  state in carrier statuses; wired after Heroes in `OnModInit` /
  `OnSettingObjectLoaded`. Actives/ults are cooldown-gated procs (no
  active-cast hook in the official API); geometry (terrain/stealth/
  dash/pull/possession) approximated — see
  `Blocks/HeroAbilities/README.md`.
- **Exclusive equipment**: 18 hero-exclusive items (one per hero,
  1800 gold), owner-lock enforced effect-side (no owner field in the
  official API; non-owner gets an inert item, AI weights zero),
  generated icons + 18 hero presentation textures
  (`docs/hero-presentation.md`).
- **MatchAI**: real-state adapters feed draft/item/card/map models;
  agent-swap experiment behind `Content.MatchAI.AgentSwapExperiment`
  (**default OFF**, observe-only logging), wired via
  `MatchAiBlock.OnBattleEntered/Exited`. Default behaviour unchanged:
  draft-weight retune only, no Harmony.
- **Live**: danmaku toolbar + anti-repeat history persistence
  (capped atomic JSON write via `SafeModFile`, mod-folder-contained).
- **Localization**: HeroAbilities UnitStatus (+37/language) and the
  AgentSwapExperiment ModOptions key merged; ZH/EN parity verified
  every file (ModOptions 100/language).

Safety audit (Phase 7): no network, process, registry, reflection, or
P-Invoke APIs in `src/`; `UnityWebRequest` only in a comment and one
log string; file IO only via `SafeModFile`. Everything remains
in-game untested; designed numbers await Li's veto.

## Phase 8 status (integration)

Kayn favoured/unfavoured form unlock, SVG-source art pipeline, and
OGG match music integrated; full build compiles with **zero warnings**,
`mod.json` `0.8.0-phase8`, DLL 581,120 bytes, SHA-256
`ca77336acc95d460584423b2fd8917020b68af79bad8ee0d5fd422392e8a394f`.
Packages held at Li's request — no Phase 8 zips. Build is
`/deterministic+`; two consecutive builds verified byte-identical.

- **Kayn**: at 100 progress the favoured form unlocks immediately;
  the unfavoured form needs +50 extra progress in its own track
  (measured from its value at favoured unlock) or 10 phase ticks
  waited, whichever first. Choice is explicit via derived cards.
- **SVG art pipeline** (`docs/svg-pipeline.md`): SVG is the source
  format for our generated art (180 pieces); `build.sh` runs
  `tools/generate_svg_art.py` + `tools/rasterize_svg.py --force`
  before the Texture copy, rasterizing to PNG at build time — zero
  runtime dependency, game only loads PNGs, user-supplied art never
  overwritten (manifest-only writes). `tools/.pylibs/` is a vendored
  build-machine CairoSVG (~25 MB) and must be **excluded from any
  source packaging**; the PIL fallback rasterizer covers machines
  without it.
- **Music**: original OGGs packaged as-is (~28 MB total, full
  quality; was ffmpeg OGG→WAV 22.05 kHz mono ~64 MB). Playback uses
  the **single allowlisted UnityWebRequest call site** in
  `Blocks/Live/LiveAudio.cs`
  (`UnityWebRequestMultimedia.GetAudioClip`), approved by Li
  2026-12-09: the URI comes only from
  `SafeModFile.TryGetFileUri` (`.ogg`-only, mod-folder containment,
  percent-encoded `file://`), is re-verified as `file://` before the
  call, and phase/name come from the fixed resolver table — no
  caller-supplied URL can reach it. A same-named `.wav` remains a
  runtime fallback. Crowd audio still decodes WAV locally.
- **References added**: `System.dll`,
  `UnityEngine.UnityWebRequestModule.dll`,
  `UnityEngine.UnityWebRequestAudioModule.dll` (game Managed copies).

Safety audit (Phase 8): no HttpClient/sockets/process/registry/
reflection/P-Invoke in `src/`; the only `UnityWebRequest` use is the
single allowlisted `file://` OGG call site above (all other hits are
comments); file IO only via `SafeModFile`. Dist: 785 files,
114,106,179 bytes (Assets/Live 87,222,527: Fx 53,190,657 /
Music OGG 27,691,263 / Audio 6,340,607; Portrait 22,318,180;
Texture 3,594,235). Everything remains in-game untested; designed
numbers await Li's veto.

## Phase 9 status (Harmony integration)

Li approved including Harmony (2026-12-10). Full build compiles with
**zero warnings**, `mod.json` `0.9.0-phase9`, DLL 605,696 bytes,
SHA-256
`84de5380ffc4f916c8cae9f749f40d859bae3e90f59e59b17dc035bb7a530f9f`,
deterministic (two consecutive builds byte-identical). Packages held
— no Phase 9 zips.

- **Harmony binary**: official pardeike/Harmony v2.4.3 net472 fat
  build, `0Harmony.dll` 2,485,248 bytes, SHA-256
  `8ac54fdf0fab257148d68bc744d67609b74554ee72a4f3452e32030eaad009c6`,
  MIT (`LICENSE-Harmony.txt` shipped beside it in
  `Dll/GodfatherAio/`; loads first via `mod.json` `dllPaths`).
  Provenance: `third-party/harmony/PROVENANCE.md`. The Harmony DLL
  from any reference mod is never used.
- **Registry merge**: `CompatBlock` is the single patch registry.
  Proof patch (own toggle) + `MatchAiPatchRegistration.All` (5
  MatchAI substitution patches reusing existing `Content.MatchAI.*`
  toggles, not re-registered) + HeroHooks group (master toggle;
  five sub-toggles registered by `HeroHooksBlock.OnModInit`).
  `CompatBlock.OnModInit` runs after `MatchAiBlock.OnModInit`.
- **Patches**: proof logging; MatchAI draft/item-loadout/
  item-purchase/card/map-bias substitution; HeroHooks card-cost,
  damage-floor/stasis, geometry observer, exclusive-owner,
  active-cast observer. Prefix/postfix only, no transpilers, all
  toggleable (default ON), fail-soft to official-API behaviour.
  Documented in `Blocks/Compat/PATCHES.md` +
  `Blocks/Compat/HeroHooks/PATCHES-hero.md`.
- **Toggles**: 88 booleans (87 ON, AgentSwapExperiment OFF) + 4
  sliders; ModOptions 107 keys/language, ZH/EN parity.

Safety audit (Phase 9): Harmony usage quarantined to
`Blocks/Compat/` + `Blocks/MatchAI/MatchAiHarmonyPatches.cs` (grep
clean elsewhere); reflection only via Harmony `AccessTools` in those
files; no HttpClient/sockets/process/registry/P-Invoke; the only
`UnityWebRequest` call site remains the allowlisted `file://` OGG
loader in `LiveAudio`; file IO only via `SafeModFile`. Dist: 787
files, 116,618,207 bytes. Everything remains in-game untested —
first check is the `[GodfatherAIO][Compat]` applied-count log line.

# Static analysis: LoL Equipment (3309359288) + Hero Battleground (3798453402)

Date: 2026-12-08. Method: **static only** — file inventory, JSON/localization
parsing, PE/CLI metadata (assembly/type/member references, #US user-string
heap), and `strings`. No DLL, exe, or native code from either mod was executed.
No code, assets, or text are reproduced wholesale; names/IDs/counts only, for
clean-room reimplementation planning.

Context: personal-use AIO, one merged LoL item set, all toggles ON by default,
Chinese first + English, new save + all DLC only.

## 1. Inventory at a glance

| | 3309359288 LoL Equipment | 3798453402 Hero Battleground |
|---|---|---|
| Internal name / version | "League of Legends Equipment" / LOL装备复刻, mod.json v1.0.0 (Workshop v1.9) | "霜烬·五路军械库" / 六极争锋 5.45, "Sixfold Clash 5.45" (FrostArmory) |
| Files / size | 58 files, 1.80 MB | 1,573 files, 1,016 MB (~973 MiB) |
| Managed DLLs | 1 (`MyPlugin.dll`, 88 KB) + PDB + deps.json | 24 in `mod.json` dllPaths (23 author + `0Harmony.dll` 2.2 MB); author DLLs ≈19.8 MB, of which `Anivia.dll` alone is 15.7 MB (embedded resources) |
| Code scale (metadata) | 25 types, 231 methods, 251 user strings | Author assemblies excl. Harmony: 4,302 types, 14,791 methods, 8,538 unique user strings (~307k chars) |
| Other payload | 46 PNG (1.62 MB), 8 localization JSON | `Dll/SharedAssets` 930 extensionless blobs (571 MB), `Dll/PedestalData` 30 files (71.8 MB), `Native/LosslessTextures` 503 WebP (298 MB), `Native/ViegoKing` 13 files (20.2 MB), `Texture` 52 files (32.4 MB), 1 native codec DLL, licenses/provenance |
| Dependencies (mod.json) | none | none declared; internally a 23-assembly suite |

The size gap is the story: 3309359288 is a conventional single-plugin mod.
3798453402 is a full expansion with its own runtime core, presentation layer,
asset pipeline (content-addressed blobs + SHA-256 manifests), and native codec.

## 2. 3309359288 — LoL Equipment

### Content registry
- **31 real equipment entries** (`EQUIP_MOD_*` in Chinese Equipment.json;
  English file has 32, the extra being a leftover test entry,
  `EQUIP_MOD_TestSeriousInjury`; a `TestMoveSpeed` ID also appears in DLL
  strings). Two pairs are transform lines, so 31 entries = 29 item lines:
  Manamune→Muramana, Archangel's Staff→Seraph's Embrace.
- **5 derived cards** (Speed Bonus, Make Sacrifices, Devout, Interfere,
  Inspiring Speech) — support-item actives / move-speed payoff.
- **24 unit statuses** (Chinese; 23 English — `Add_Armor_Penetration_Buff`
  missing in EN): grievous-wounds, burn, revive, move-speed/mana/haste
  charge displays, stacking-item layer displays, shield/cost-reduction, etc.
- Bespoke systems beyond stat sticks: move-speed charge → free roam card,
  mana stacks → skill-card cost reduction, ability-haste charge → extra
  skill-card draw, execute, revive, % penetration, support actives with AI
  logic (per Workshop notes).
- Textures: 46 PNG — 31 equipment icons + 5 card art (249×384) + 10 status
  icons; icons mostly 128×128.

### Settings
`Localization/*/ModOptions.json` (duplicated under two root keys: mod name and
workshop ID): `Enable`, `AddImmediately` (add all mod equipment), and
`AI/AllowAIUse` (allow AI to use equipment / add AI usage weight). No
per-item toggles.

### API surface
- References: `netstandard` (deps.json: .NET Standard 2.1), `Assembly-CSharp`,
  `Utility`, `Utility.GameSystem`, `UnityEngine.CoreModule`. **No Harmony, no
  FairyGUI, no Newtonsoft, no P/Invoke, no System.IO/Net type references.**
- Entry callbacks in strings: `OnModInit`, `OnSettingObjectLoaded`,
  `OnGameEntered`, plus battle-event hooks (turn start/end, damage dealt/
  taken, kill). This is the "official API only" shape — the easiest kind to
  reimplement cleanly.

### Localization
External JSON, clean structure: `Localization/{Chinese,English}/{Equipment,
Card,UnitStatus,ModOptions}.json`, keyed by content ID with
Name/EffectUniversal/EffectBattle/EffectFight/Description fields. ZH/EN
near-parity with the small gaps noted above. This is the model our AIO should
follow.

## 3. 3798453402 — Hero Battleground / Sixfold Clash

### Assembly map (23 author assemblies)
- **Core/presentation:** `FrostArmory.RuntimeCore` (shared lifecycle,
  localization, options; 1,504 user strings — likely the shared text table),
  `FrostArmory.PedestalPresentation` (3D pedestal/display rendering, asset
  loading), `FrostArmory.ViegoVisuals` (only assembly with no Harmony/game
  refs — pure Unity image helper), `FrostArmory.QiyanaAssets`.
- **Systems:** `TacticalArmory` (largest logic assembly: 823 types, 2,760
  methods — equipment pool/catalog/loadouts, exclusive equipment, Baron +
  dragon-soul objectives, Evelynn + Zed heroes, status categories, damage
  number grouping), `FrostArmory.LoLArmory` (the 80-item LoL pool),
  `FiveLanes` (role traits/skills), `CareerPersonalities`,
  `FrostArmory.MatchAI` (draft/equipment/card/map AI).
- **Heroes (15 assemblies, 18 heroes):** Shuangjin, Essa, Aphelios, Yone,
  Ahri+Pyke (one assembly), Kindred, Jhin, Camille, Kayn, Thresh, Anivia,
  Viego, Kai'Sa, Janna; Evelynn + Zed live in `TacticalArmory`, Qiyana in
  `FrostArmory.QiyanaAssets` + TacticalArmory hooks.
- `Dll/hero-catalog.json` lists exactly **18 heroes** with stable keys
  (e.g. `AHRI_HERO`, `FA_EVELYNN_HERO`), GUIDs, ability/card registry keys,
  and pedestal IDs. `Dll/pedestal-catalog.json` mirrors it with SHA-256 and
  source (file vs embedded resource) per hero.

### Content registries
- **Heroes:** 18, each with ability set, hero cards, mastery tiers (strings
  show M3/M5/M7 unlocks), forms/resources for several (Kayn forms, Aphelios
  weapons/ammo, Evelynn stealth/recon, Anivia egg/wall, Viego swords/souls,
  Qiyana elements, Janna bond, Kai'Sa plasma…), exclusive equipment, AI
  profiles, and 3D pedestal presentation.
- **LoL item pool:** exactly **80 items, IDs `TA_E501`–`TA_E580`**, registered
  by `FrostArmory.LoLArmory` into the native rotation (categories visible in
  strings: warrior/crit/mage/defense/support/special; some items slot-locked
  to 1st/3rd ordinary slot; max 3 ordinary items, no duplicates). Item
  name+description text is embedded bilingually in the DLL (ZH registry block
  + EN equivalents), not in external JSON.
- **Exclusive equipment:** separate hero-bound registry in TacticalArmory
  (1800 gold, bought before/after first ordinary item, doesn't take an
  ordinary slot), with its own archive/catalog UI, owner checks, and
  loadout integration. Dozens of named exclusives in strings; exact count
  not derivable from metadata alone — assume ≥18 (one+ per hero).
- **Loadouts/catalog:** searchable equipment catalog + per-hero loadout
  presets persisted across matches, with validity checks against the current
  pool version (strings show corrupted/invalid loadout handling). This is a
  whole UI subsystem (FairyGUI patches).
- **Role traits (FiveLanes):** 5 roles (TOP/JUG/MID/ADC/SUP) × combat +
  development traits with 4-level skills (metadata shows Ability2/Ability3
  catalogs, collection nodes with trade-offs, derived cards
  `FIVELANES_DESCENT`/`FIVELANES_ROAM` — the only external localization file,
  Chinese only, 2 cards). ~30 trait names visible in strings.
- **Career personalities:** exactly **10** (`CP01`–`CP10`): Razor Edge,
  Ruthless, Dependable, Competitive, Resilient, Relentless, Keen Eye,
  Bloodthirsty, Enabler, Showboat — each scaling a stat from cumulative
  career records (kills/assists/etc.), settled at match start.
- **Objectives (TacticalArmory):** Baron fight + Baron Power (15 map rounds),
  6 dragon souls (Chemtech/Earth/Fire/Ice/Wind/Water) with per-match random
  selection and unlock after 2 dragon wins, Evelynn recon lamp card cadence.
- **Match AI:** dedicated assembly — draft (ordinary + Hell-difficulty
  scopes/profiles/weights), equipment weights/catalog, card decisions
  (combo search, priority/direct gates, plan revalidation), map decisions,
  Evelynn recon prediction/observation model, snowball fight valuation,
  diagnostics/trace mode. Hero/item mechanism profiles are data-driven
  (`HX_001`–`HX_073` mechanism IDs appear in strings).
- **Presentation:** pedestal 3D display per hero (14 `.bin.gz` pedestal
  files + 14 display-motion files + embedded-resource variants),
  combat-feedback/status icon systems (263 + 444 + 465 + 430 resource-map
  entries for presentation/Qiyana/Janna/Kai'Sa alone; 1,695 resource-map
  entries total), damage-number grouping by type, MVP/settlement portraits.

### Settings / toggles
Option keys visible in user strings (all defaulting per Workshop text to ON
except where noted; our AIO defaults everything ON anyway):
- `FA_MODULES` — module master switch group ("Modules (save and restart to
  apply)"), with `FA_HERO`, `FA_EQUIPMENT`, `FA_TRAITS`,
  `FA_EXCLUSIVE_EQUIPMENT` sub-modules; per-hero disable lists/pools exist
  in several hero assemblies (`cn.<hero>.disabled` Harmony IDs).
- `FA_LOL_EQUIPMENT` (LoL pool always on in original) and
  `FA_ORIGINAL_EQUIPMENT` / `FA_ORIGINAL_POOL_52` (include vanilla items
  alongside; the only equipment toggle in the original).
- `FA_LANGUAGE` / `FA_ENGLISH` — mod language, save+restart.
- Match AI: `FA_AI43_ENABLED`, `FA_AI43_BP`, `FA_AI43_EQUIP`,
  `FA_AI43_CARDS`, `FA_AI43_MAP`, `FA_AI43_TRACE` (diagnostics), plus an
  environment-variable test mode (`FROSTARMORY_AI43_TEST_MODE`).
- Harmony patch IDs are namespaced `cn.frostarmory.*` / `cn.<hero>.*`,
  several date-stamped — evidence of iterative patch-layering across
  versions, which a clean-room rewrite should not replicate.

### API / Harmony / native dependencies
- **Harmony is load-bearing:** 22 of 23 author assemblies reference
  `0Harmony` (bundled 2.2 MB, incl. Mono.Cecil). Prefix/Postfix/Transpiler
  patch classes are everywhere (FiveLanes and TacticalArmory especially:
  damage, card cost/use, death/kill/assist, save/load, UI layout). The
  official callbacks (`OnModInit`, `OnSettingObjectLoaded`, `OnGameEntered`,
  `OnBattleEntered/Exited`) are used for registration, but most mechanics
  hook internals the official API doesn't expose. **Clean-room parity will
  need our own Harmony use (or accept reduced fidelity) — this is the single
  biggest architectural decision for the AIO.**
- Game/Unity refs: `Assembly-CSharp`, `Utility`, `Utility.GameSystem` (22
  assemblies each), `FairyGUI` (19), `Utility.FairyGUI` (5),
  `Newtonsoft.Json` (4), Unity modules: Core (23), JSONSerialize (16),
  ImageConversion (13), ParticleSystem (9), Animation (6), Audio (1).
  Internal refs: `FrostArmory.RuntimeCore` (21),
  `FrostArmory.PedestalPresentation` (16), `TacticalArmory` (2),
  `FrostArmory.MatchAI` (2), `FrostArmory.ViegoVisuals` (1).
- **Native code:** `Native/Codecs/sixfold-webp.dll` (528 KB, Windows x86-64
  PE) — libwebp 1.6.0 decoder-only build per `Licenses/libwebp-provenance.json`
  (source/binary SHA-256 recorded; threading disabled). Exports are purely
  `WebPDecode*`/`VP8*`/`WebPFree*` family. Imports: KERNEL32 (incl.
  `LoadLibraryA`, `GetProcAddress`, `VirtualProtect/Query` — consistent with
  a GCC-built libwebp/CRT binary) + UCRT api-ms-win-crt-*.
  `FrostArmory.PedestalPresentation` P/Invokes `LoadLibraryExW`/
  `GetProcAddress` (kernel32) — i.e. it dynamically loads this codec to
  decode the 503 lossless WebP textures. **For the AIO: do not bundle this
  binary; either ship PNGs (bigger) or build libwebp from source / use a
  managed decoder.**
- Asset formats: content-addressed extensionless blobs in
  `Dll/SharedAssets` (930 files, 571 MB — resolved via
  `Dll/resource-map.json` 1,695 entries + `resource-locations.json`),
  gzip'd custom pedestal/motion data (`.bin.gz`, `.motion.gz`, format v3,
  SHA-256 in catalogs), lossless WebP with a 674-entry manifest
  (`Native/lossless-textures.json`, incl. original PNG hashes/dimensions),
  plain PNG/JPG in `Texture/` (52 files; 64×64 icons up to 1254×1254 and
  1024×1536 art), embedded resources in Anivia.dll (42 manifest resources).
  `SHA256.txt` (234 KB) + `build-id.json` fingerprint the whole package.
- Provenance is unusually well documented (`Licenses/`: KayKit CC0,
  Aphelios/Baron provenance, LoL icon sources — 56 Data Dragon item icons
  E501–E556, libwebp license/patents). Note E557–E580 have no Data Dragon
  source entry (custom/retired items), matching the custom-named tail of
  the pool.

### Localization structure
Almost entirely **embedded in DLL user strings**, bilingual ZH/EN pairs
selected by `FA_LANGUAGE` (8,538 unique user strings; ~1,707 contain CJK,
~1,746 are English phrases). Only one external file:
`Localization/Chinese/Card.json` (2 FiveLanes cards, no English counterpart).
Shared category/status vocabulary is duplicated across assemblies (each hero
DLL carries its own copy of the language/category strings). For the AIO this
means: text extraction for parity-checking is possible from metadata, but we
must write our own ZH-first + EN text in external JSON (3309359288-style),
not lift theirs.

## 4. Item overlap → merged set

3309359288 has 31 entries; 3798453402 has 80 pool items. Name-normalized
comparison (aliases resolved: Banksy's Deathcap = Rabadon's Deathcap,
Armor of Thorn = Thornmail, Abyssal Scepter = Void Staff, Knight's Sword =
Knight's Vow, The Black Cleaver/Bloodthirster article dropped):

**Overlap: 18 items** present in both pools:
Infinity Edge, Bloodthirster, Rabadon's Deathcap, Thornmail, Liandry's
Torment, Void Staff, Lord Dominik's Regards, Mortal Reminder, The Collector,
Guardian Angel, Mejai's Soulstealer, Jak'Sho the Protean, Overlord's
Bloodmail, Rod of Ages, Knight's Vow, Locket of the Iron Solari, Black
Cleaver, Abyssal Mask.

**Only in 3309359288: 13 entries** (11 lines):
Randuin's Omen, Warmog's Armor, Heartsteel*, Manamune→Muramana,
Archangel's Staff→Seraph's Embrace, Essence Reaver, Redemption, Shurelya's
Battlesong, Serpent's Fang, Spirit Visage, Morellonomicon.
(*A "Heartsteel" string exists in Hero Battleground but as a Kayn exclusive
item name, not a pool item — not an overlap.)

**Only in 3798453402: 62 pool items**, plus the entire exclusive-equipment
registry, which has no counterpart in 3309359288.

**Merged pool size: 80 + 13 = 93 registry entries (91 item lines)** if we
take the union, which is the recommended reading of "one merged set" +
parity. The 18 overlaps differ in implementation depth: Hero Battleground's
versions are integrated with its damage classification (attack/ability/
indirect), status categories, AI weights, and catalog; 3309359288's are
simpler but include systems Hero lacks entirely (mana, ability haste,
move-speed charge, support actives as cards). Per Li's parity rule
(more complete implementation wins), default to the Hero Battleground
behaviour for the 18, and port the 13 unique entries — which means also
porting their supporting systems (mana/haste/move-speed charges, derived
cards, ~24 statuses) or redesigning those items onto Hero-style mechanics.
That choice should be made per item in the registry doc, not globally.

Caveat: overlap was determined by item identity/name from metadata +
localization. Exact stat/effect parity per item requires reading both
description sets (available: 3309359288 external JSON; 3798453402 embedded
strings) during implementation — doable, but it's 93 items of design
reconciliation, not a merge script.

## 5. Suspicious-capability strings (static)

**3309359288:** clean profile. No Harmony, no P/Invoke, no System.IO/Net/
Diagnostics type refs beyond `System.Reflection` (7) + `System.Diagnostics`
(1, likely Debug). No URLs, paths, or credential-ish strings in user strings.
Nothing to flag.

**3798453402 (author assemblies, excl. Harmony):**
- **No network surface found:** no `System.Net` type references, no
  Http/Socket/WebRequest/Download/Upload member names, no URLs in user
  strings (the only URLs in the package are Data Dragon icon sources in
  `Licenses/LoL-icon-sources.json` — provenance, not code).
- **No process/registry/credential surface:** no Process.Start-style members
  (`GetCurrentProcess` in Shuangjin is the only process-adjacent member —
  plausibly profiling/memory checks), no registry, clipboard, password/token
  strings. "Registry" hits are all internal content registries.
- **File I/O is present and expected:** `System.IO` + Compression in most
  assemblies; `ReadAllBytes/Text`, `WriteAllBytes/Text`, `CreateDirectory`
  in PedestalPresentation/QiyanaAssets/Viego/Shuangjin;
  `Application.persistentDataPath` in Shuangjin. Consistent with asset
  extraction/caching, loadout persistence, and diagnostics — but it is
  arbitrary file access from a DLL, i.e. exactly the trust surface Li wants
  to eliminate. Our AIO should confine I/O to its own mod folder + config.
- **Environment variables:** `GetEnvironmentVariable` in MatchAI,
  QiyanaAssets, Viego (test/trace flags, e.g. `FROSTARMORY_AI43_TEST_MODE`).
- **Reflection:** heavy (10–18 System.Reflection type refs per assembly;
  `System.Reflection.Emit` in TacticalArmory) — inherent to Harmony patching
  and their registry interop (`RegistryBridge`/`RegistryInterop` strings
  show cross-assembly late binding to avoid hard references).
- **Crypto:** `System.Security.Cryptography` in most assemblies = SHA-256
  asset verification (matches the manifests), not obfuscation; assemblies
  are not obfuscated (full type/method names, PDB paths like
  `/_/src/LoLArmory/obj/Release/netstandard2.1/...`).
- **Native:** libwebp decoder as above; PedestalPresentation dynamically
  loads it via `LoadLibraryExW`/`GetProcAddress`. No other P/Invoke in
  author assemblies.
- **Harmony itself** (bundled) contains the usual broad surface
  (Reflection.Emit, InteropServices, IO, Crypto, one System.Net ref,
  multi-platform P/Invoke) — that's upstream Harmony, not author code, but
  bundling it is still trusting a 2.2 MB binary. If the AIO uses Harmony,
  build/reference it from source and ship the source.
- `GetScreenShot` member in PedestalPresentation is most plausibly a game
  API for display capture; flagged here only for completeness.

Net assessment: nothing in either mod's static profile suggests malice;
3798453402's risk is the ordinary one — ~15k methods of unsandboxed DLL +
a native codec + file I/O, auto-updating via Workshop. Which is the stated
reason for the clean-room AIO.

## 6. Biggest implementation risks (clean-room)

1. **Harmony dependence.** Hero Battleground's mechanics (damage pipeline,
   card rules, draft pools, UI) are implemented as Harmony patches on game
   internals, not via the official mod API. Parity likely requires our own
   Harmony patches against `Assembly-CSharp` internals — brittle across game
   updates/DLC, and the main reason we need the game's `Managed/` DLLs.
   Decide early: Harmony-with-source vs official-API-only with reduced
   fidelity. (3309359288 proves the official API suffices for items alone.)
2. **Scale of content, not code structure.** 18 heroes × (abilities, cards,
   mastery, exclusive item, AI profile, presentation) + 93 merged items +
   30 traits + 10 personalities + objectives + Match AI. Metadata gives us
   registries and description text to parity-check against, but every
   mechanic is a bespoke implementation + test cycle in Li's install.
3. **Presentation asset pipeline.** ~900 MB of the package is art/data
   (pedestal 3D, motion, lossless textures, shared blobs). Clean-room
   options are all trade-offs: user-supplied personal assets (allowed per
   spec), generated/original art (huge effort, different look), or
   simplified presentation (static portraits, no pedestals). The native
   WebP codec must not be bundled as-is.
4. **Bilingual text volume.** ~8.5k embedded strings; ZH-first + EN parity
   text for 93 items, 18 heroes, traits, personalities, AI/UI is a writing
   project on its own. External-JSON structure (3309359288 style) from day
   one; do not copy their text.
5. **Cross-system coupling.** Items ↔ damage classification ↔ status
   categories ↔ AI weights ↔ catalog/loadouts ↔ exclusive registry. The
   merged 93-item pool must be designed as one system (categories, slot
   rules, rotation quotas, AI weights) or the 13 ported items will feel
   bolted on and break loadout/AI assumptions.
6. **Save-embedded state.** Loadouts, career-personality totals, collection
   nodes, hero mastery — all persist. New-save-only + all-DLC scope helps,
   but toggle-off behaviour for content already in a save still needs a
   policy (spec already notes this).
7. **Version fragility.** Date-stamped Harmony IDs and "optional … unavailable"
   fallback strings show the original already fights game-update breakage.
   Our AIO should pin a game version, fail soft per module, and log to its
   own folder only.

## 7. Recommended registry shape for the merged set

One item registry (JSON, ZH-first + EN), 93 entries, each with: stable AIO
ID, category, slot rules, source-of-parity (Hero / LoL-Equipment / designed),
effect hooks needed (damage/armor/heal/shield/turn/action/takedown…),
statuses granted, AI weight profile, icon asset slot. Exclusive equipment
as a separate hero-bound registry. Heroes/traits/personalities/objectives
as sibling registries under the same toggle tree (`FA_*`-equivalent keys,
all ON by default, restart/new-run to apply).

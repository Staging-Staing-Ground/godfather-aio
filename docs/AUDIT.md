# Godfather AIO — Safety & Provenance Audit

Personal-use, clean-room replacement for Li's eight-mod *Esports Godfather*
modlist. This document records how the code was audited, where every asset
came from, what was **not** copied, and every designed number/choice that
still needs Li's veto. It is a static audit: **nothing here is proof of
in-game correctness** — everything remains in-game untested (see
`docs/TESTING.md` known unknowns).

State audited: source tree as of 2026-12-08 and the Phase 6 packaged
build (DLL 491,520 bytes, SHA-256
`b9a64bc997c0a019d04fc94db2c3d9e07d63d21df79f760201580210ba22781e`,
18 heroes including Shuangjin/Essa, `mod.json` `0.6.0-phase6`). The
first Phase 6 source zip shipped with Phase 5-era docs; this revision
(r2) corrects the package/state descriptions to Phase 6. Code and DLL
are unchanged from the Phase 6 build.

## Clean-room statement

- **No reference-mod code was executed, decompiled, or copied.** The eight
  Workshop mods Li supplied were inspected statically only: file
  inventories, JSON/localization, strings/metadata, hashes, and public
  behaviour documentation (`analysis-*.md`).
- **Game assemblies** in `reference-game/Managed/` (Li's own copies) were
  inspected with ILSpy for **API signatures only** — setting-object
  shapes, behaviour-op IDs, enum values — to write original code against
  the official mod surface (`Mod.ModScrptBase` callbacks,
  `ModInitContext` options, `SettingObjectLoadedContext`
  Add/Get/RemoveObject, effector `AddBehaviourMission`).
- **One third-party DLL is bundled (Phase 9): Harmony.** Besides
  `GodfatherAio.dll`, compiled from the visible source in `src/` with
  Roslyn csc (`build.sh`, C# 8, `/nostdlib+`, references: game
  `mscorlib`/`System.Core`/`netstandard`/`Assembly-CSharp`/`Utility`/
  `Utility.GameSystem`, `UnityEngine.CoreModule`/`AudioModule`/
  `ImageConversionModule`, `FairyGUI`, `Newtonsoft.Json` — all from the
  game's own Managed folder, none redistributed).
- **Harmony included since Phase 9 (Li approved 2026-12-10); no
  native code.** Official pardeike/Harmony v2.4.3 net472 fat build
  (`0Harmony.dll`, MIT, `LICENSE-Harmony.txt` shipped alongside;
  provenance + hashes in `third-party/harmony/PROVENANCE.md`). The
  Harmony DLL bundled in any reference mod was not used. Patching is
  quarantined to `Blocks/Compat/` (+ `MatchAiHarmonyPatches.cs` bodies
  registered through it): prefix/postfix only, no transpilers, every
  patch toggleable/default ON/fail-soft, documented in
  `Blocks/Compat/PATCHES.md`. No P/Invoke, no bundled codec (the
  original Hero Battleground's native `sixfold-webp.dll` and
  pedestal/blob pipeline were deliberately not replicated).
- **All text is original wording**, Chinese first + English, including
  Live Reactions lines (266 JSON records + 493 embedded expansion
  records), item/hero/trait/personality/objective descriptions, and
  commentary/interview/MVP pools. No dialogue, danmaku, or localization
  text was copied from any reference mod.
- **Personal use only.** Several asset sets below are Li-supplied copies
  from Li's own downloads, included only in Li's local build. They must
  be replaced with original/licensed assets before any sharing or
  Workshop publication. This mod is not for redistribution as-is.

## Safety audit — method

Static grep over all of `src/**/*.cs` (2026-12-08) for dangerous API
surface, plus manual review of the one filesystem door:

```
HttpClient|WebRequest|UnityWebRequest|Socket|TcpClient|UdpClient|
Process.Start|System.Diagnostics.Process|Registry|DllImport|
Assembly.Load|Activator.CreateInstance|MethodInfo|FieldInfo|
GetMethod(|GetField(|OpenURL|Application.Quit|Environment.|
File.|Directory.|FileStream|StreamReader|StreamWriter|Harmony
```

Each phase's integration repeated this audit; results were consistent.
Build verification: full `build.sh` compile exit 0 (only pre-existing
CS0649 warnings for never-assigned MatchAI candidate/context fields);
pure-logic self-tests for Live/Heroes/MatchAI/Traits models; JSON
parse + ZH/EN key-parity checks for every localization file; portrait
validator (19/19 sets, dimensions/RGBA/no executables); content
placeholder allowlist validation.

## Safety audit — results

- **Network: none, with one allowlisted local-file exception
  (Phase 8, approved by Li 2026-12-09).** No HttpClient, sockets, or
  URL strings anywhere. The **single** `UnityWebRequest` call site in
  the whole mod is `Blocks/Live/LiveAudio.cs`
  `StartOggLoad` → `UnityWebRequestMultimedia.GetAudioClip(uri,
  AudioType.OGGVORBIS)` + `SendWebRequest()` for OGG match music.
  Audit invariants: `uri` comes only from
  `SafeModFile.TryGetFileUri(relative .ogg path)`, which rejects
  absolute/drive/UNC/URI/`..` inputs, enforces `.ogg`-only and
  canonical mod-folder containment, percent-encodes the path, and
  only ever emits `file://`; `LiveAudio` re-verifies the `file://`
  scheme (and rejects `http…`) before the call; phase/name come from
  the fixed `MusicPhaseResolver` table, so no caller-supplied URL can
  reach it. All other `UnityWebRequest` grep hits are comments.
  Crowd audio still decodes WAV locally with an original RIFF decoder
  (`WavDecoder.cs`); content/FX/audio load from the mod folder only.
- **Process/registry/environment: none.** No process launching, no
  registry access, no environment-variable reads, no `Application.Quit`,
  no `OpenURL`.
- **Reflection/P-Invoke/dynamic loading: none.** No `DllImport`, no
  `Assembly.Load`, no `Activator`, no member-info lookups. The Anti-AI
  block uses direct game APIs where the original used reflection.
  (`AthleteAbilityFlags.Reflection` is a game enum value, not reflection;
  `*Registry` grep hits are our own registry classes.)
- **File IO: one door.** The only `File.*` calls in the codebase are in
  `Blocks/Live/SafeModFile.cs` (`File.Exists`/`ReadAllText`/
  `ReadAllBytes` — read-only, no writes anywhere). `SafeModFile.Resolve`
  rejects absolute/drive/UNC/URI paths, `..` segments, `:` smuggling, and
  extensions outside `{.json,.png,.jpg,.wav,.ogg,.txt}`, then
  canonicalises and re-checks containment under the mod folder. The mod
  folder path comes from the game API (`Mod.Dir`); if unavailable, Live
  safe-disables instead of guessing. `TryGetFileUri` is the single
  sanctioned `file://` builder; since Phase 8 its only caller is the
  allowlisted OGG music load in `LiveAudio` (see Network above).
- **No downloads, no obfuscation, no telemetry.** Source ships alongside
  the DLL; diagnostics are Unity `Debug` log lines prefixed
  `[GodfatherAIO]`.
- **Fail-soft behaviour.** Every block checks its toggle before
  registering/acting (disabled Anti-AI registers no trait; disabled
  heroes/items never enter pools; unimplemented content is data-only).
  Live entry points catch all exceptions and safe-disable Live for that
  battle only, leaving other blocks untouched. Invalid Live content
  records are skipped and counted; missing assets make only that
  clip/cue/phase inert. Portrait packaging skips invalid sets, never
  copies partially.
- **Save scope.** New save + all DLC only. Known save-visible effects:
  raised medal cap may persist; TeamForever effects are written into
  athletes (idempotent by design); content written into a save (heroes/
  items/traits/portraits) may require the block enabled to load that
  save safely.

Residual risk, honestly: a static grep proves absence of named APIs, not
absence of bugs. The mod runs unsandboxed inside the game like any mod;
undocumented behaviour-op parameter layouts are handled defensively
(scan-and-no-op) but can still misfire in-game. That is what the testing
checklist is for.

## Asset provenance summary

| Asset set | Count | Origin | Redistribution |
|---|---:|---|---|
| Item icons (LoL-Equipment 31) | 31 PNG 128×128 | Byte-for-byte copies from Li's `reference-mods/3309359288/Texture/EQUIP_*.png`, renamed to slugs; per-file SHA-256 in `docs/item-icons.md` | **No** — personal only |
| Status textures | 10 PNG | Same source (`*_Buff.png`); 3 copied-but-unwired (`mana_cap`, `card_cost_reduction`, `make_sacrifices`) | **No** |
| Derived-card covers (first 5) | 5 PNG 249×384 | Same source (`CARD_*.png`) | **No** |
| Item icons (Hero-only 62) | 62 PNG 128×128 | **Original**, generated by `tools/generate_item_icons.py` (PIL, deterministic per slug, geometric glyphs, no copied art/text) — `docs/item-icons-generated.md` | Yes (original) |
| Derived-card covers (Phase 4B 9) + hero-card covers (64) | 73 PNG 249×384 | **Original**, same generator pattern | Yes (original) |
| Trait icon （窝要验牌） | 1 PNG | Original generated | Yes |
| Portraits | 19 sets / 57 PNG, 22.32 MB | Li's copy of Workshop `3554213202` (Azur Lane x DOA, third-party IP + another author's pack), validated + packaged locally — `docs/portraits.md` | **No** |
| Live FX frames | H3 217 + KillFx 124 + Celebrations 94 + BountyAura 31 frames | Li's copy of Workshop `3840366469`, copied per `Blocks/Live/ASSETS-PROVENANCE.md`; no stated licence | **No** |
| Crowd audio | 10 WAV + `CREDITS.txt` | Same source; credits: Gregor Quendel CC BY 4.0, Alexander/Orange Free Sounds CC BY 4.0, Shane Vincent CC0 — keep `CREDITS.txt` with audio | Per licences, with attribution |
| Match music | 4 tracks, original OGG as-is (27,691,263 B total) since Phase 8 (was OGG→WAV 22.05 kHz mono ~64 MB) | Same source; no credits in reference package | **No** |
| Hero portraits/icons | — | Not supplied; placeholder paths `Texture/heroes/<slug>.png`, simplified static presentation. No Hero Battleground art (571 MB shared assets etc.) copied | n/a |
| Trait/personality/recon icons | — | Placeholder paths only, assets not supplied | n/a |
| All code + all text | 73 C# files; ZH+EN localization; 759 Live records | **Original** clean-room work | Yes |

Explicitly **not** copied from any reference mod: DLLs, dialogue/danmaku
JSON, localization files, embedded string tables, Harmony, native WebP
codec, pedestal/blob assets.

## Designed-numbers / decisions veto list (consolidated)

Parity rule: documented mechanics/numbers matched; more complete
implementation won LoL-item conflicts; everything below was undocumented
and **designed by us** — Li can veto/tune any of it. Detail lives in the
block READMEs; this is the checklist.

### Architecture / presentation
1. **Harmony hybrid (resolved Phase 9, Li approved 2026-12-10)** —
   MatchAI choice substitution + hero hooks applied via quarantined,
   toggleable, fail-soft patches. Draft-pool filter patch still not
   implemented (`heroKeys` exclusion stands).
2. **Simplified presentation** — static portraits/PNG, no pedestals,
   motion data, blob pipeline, or native WebP. Hero presentation
   textures still placeholder paths.
3. **Music format (resolved Phase 8)** — original OGGs packaged as-is
   (~28 MB, full quality) via the single allowlisted `file://`
   UnityWebRequest call site; ffmpeg WAV conversion removed. Crowd
   audio remains local WAV decode.
4. **Live commentary in our own panel**, not injected into vanilla UI.
5. **Generated icon art style** for 62 items + 73 card covers (replaceable
   file-by-file; generator never overwrites without `--force`).

### Equipment (93 items, one merged pool)
6. **All 62 Hero-only items**: every number designed (archetype stat
   templates — bruiser/crit/assassin/mage/tank/support/hybrid — prices
   1600–1800, all proc/cooldown/shield/burn values in
   `Blocks/Equipment/README.md`). Phase-start auras flagged possibly
   strong.
7. **31 LoL-Equipment items**: documented numbers implemented; flat
   stats/price/category are designed defaults. Grafts: Mejai's
   move-speed charge, Rod of Ages mana, Guardian Angel last-slot rule;
   Knight's Vow/Locket actives as derived cards.
8. **Support/derived actives**: grant cadence every 4 phase starts, all
   active values designed; roam card moves forward 1 (no direction
   choice/return-to-hand); Zhonya's stasis approximated (cleanse +
   shield + armor).
9. **Heartsteel/Abyssal/Rod numbers** and battle-scoped growth
   (rebuilds each match).
10. **Ability haste at mana cap** for transforming items (design choice).
11. **Designed Chinese names** for custom items (flagged `designed` in
    `data/items.json`).

### Heroes (18 registry; 18 packaged since Phase 6)
12. **Every hero kit number** — ability settings + pure mechanic models
    are designed defaults (e.g. Pyke execute line 15% +1%/2 pen cap 35%,
    Kindred mark +2% cap 30%, Jhin crit conversion, Kayn form progress
    12/fight to 100 and unfavoured-form choice allowed, Evelynn finisher
    +25% vs ≤30% HP). Full list in `Blocks/Heroes/README.md`.
13. **Shuangjin/Essa entirely**: roles inferred-original (TOP/JUG,
    TOP/MID); kits original design around documented cores — Shuangjin
    armor growth cap 30, frost shield 10%→20%, ember transform 3 rounds
    +10%→25% burst, 4-round cooldown; Essa Sin cap 12, flurry +3/3-round
    cooldown, Absolution spends all, +2 fight rounds, +15% damage/+10%
    sustain 3 rounds, takedown extension +1 cap +3. Ability names
    霜甲生长/守烬之盾/霜烬变身， 罪业之锋/厄刃连斩/大赦.
14. **Hero cards/mastery** (16 heroes × Q/W/E/R, costs 1/1/2/3, tuple
    shapes, E@3/R@6, M3/M5/M7 branches): all values/names designed;
    M7A R-card-at-start balance; Aphelios cards weapon-themed without
    weapon-queue state; Evelynn R execute per-target.
15. **Exclusive equipment list** (≥18) not yet designed/implemented;
    hero AI profiles not done.

### Traits / personalities / objectives
16. **30 role traits**: designed ZH/EN names, per-level values, proc
    cadences, synergy/collection costs.
17. **10 career personalities**: designed names, record metrics, sqrt
    curve + cap, settlement conversions (e.g. Aggressive +2 attack/layer),
    SR registration rarity, VisionScore objective-participation proxy.
18. **Objectives**: Baron Power +15 attack/+10 armor/+150 HP/+3 speed,
    15 rounds; 6 dragon-soul effects + designed ZH names, unlock at 2
    dragon wins; recon lamp cost 1 / every 15 rounds / reveal 8 rounds
    (+10% vulnerability, −5 speed, slow).

### Live Reactions / MatchAI / small blocks
19. **Live content**: 759 original ZH+EN records (templates/families, not
    5,000 expanded lines); density 2/4/8, opacity/volume defaults;
    Rival Fans default ON (differs from original); bounty threshold 200;
    objective "soon" = 15 s/round estimate; MVP kills/damage proxy.
20. **MatchAI profiles**: Ordinary/Hell/Aggressive/Defensive weights for
    draft/item/card/map models; draft retune multipliers.
21. **Small blocks**: medal headroom +3 (matches original); TeamForever
    idempotence changes vs original stacking; Anti-AI detection
    heuristic (unrecorded-acquisition) may differ from original trigger
    rate.

## Verification summary

- Compile (Phase 7, 2026-12-09): `build.sh` exit 0, **zero warnings**
  (MatchAI CS0649s resolved by the Phase 7B adapters), DLL 569,344
  bytes, SHA-256
  `ba075943151baaaad92bd17477ec80e532f270b717ce11821671eec073b510b6`,
  `mod.json` `0.7.0-phase7`, dist 785 files / ~149 MB. Packages held at
  Li's request; no Phase 7 zips created.
- Safety audit (Phase 7): no network/process/registry/reflection/
  P-Invoke APIs in `src/`; `UnityWebRequest` only in a comment + one
  log string; file IO only via `SafeModFile` (mod-folder-contained,
  extension-allowlisted; Phase 7D adds a capped atomic JSON write for
  Live anti-repeat history, same containment rules).
- Localization (Phase 7): ZH/EN key parity every file (ModOptions
  100/language incl. AgentSwapExperiment; UnitStatus +37 HeroAbilities
  carrier statuses/language, no conflicts).
- Self-tests: Live (settings/tracker/momentum/content/director/WAV/
  bounty/FX/music/post-match), Heroes (pool filter, per-hero models),
  MatchAI (draft/item/card/map/compat), Traits (validation/models) —
  pure logic only, not shipped behaviour proof.
- Localization: ZH/EN key parity every file (ModOptions 99/language);
  Live placeholders allowlisted; GUID uniqueness checked across `src/`.
- Compile (Phase 8, 2026-12-09): `build.sh` exit 0, **zero warnings**,
  DLL 581,120 bytes, SHA-256
  `ca77336acc95d460584423b2fd8917020b68af79bad8ee0d5fd422392e8a394f`,
  `mod.json` `0.8.0-phase8`, dist 785 files / 114,106,179 bytes
  (Assets/Live 87,222,527 = Fx 53,190,657 + Music OGG 27,691,263 +
  Audio 6,340,607; Portrait 22,318,180; Texture 3,594,235).
  References added: `System.dll`,
  `UnityEngine.UnityWebRequestModule.dll`,
  `UnityEngine.UnityWebRequestAudioModule.dll`. SVG pipeline runs in
  `build.sh` before the Texture copy (180 SVGs generated, 180 PNGs
  rasterized, 0 failed; manifest-only, user art untouched);
  `tools/.pylibs/` (~25 MB vendored CairoSVG) is build-machine-only
  and must be excluded from any source packaging. Packages held at
  Li's request; no Phase 8 zips created.
- Safety audit (Phase 8): no HttpClient/sockets/process/registry/
  reflection/P-Invoke in `src/`; exactly one `UnityWebRequest` call
  site (allowlisted `file://` OGG music in `LiveAudio`, invariants
  above); file IO only via `SafeModFile`. Localization ZH/EN parity
  verified every file; all dist localization JSON parses.
- Packages (Phase 6): core 3,348,547 B / 211 entries (no
  Portrait/Assets); lite 60,956,264 B / 688 entries (no
  Portrait/Music); full 144,644,559 B / 749 entries (split into 7
  parts ≤24 MB for delivery, reassembly SHA-256 verified);
  source r2 (no reference material/dist). Same DLL hash in
  core/lite/full, verified from each zip.

## Open items before calling it done

1. (Done Phase 6: Shuangjin/Essa + cards/mastery. Done Phase 7: hero
   ability effectors, exclusive equipment, MatchAI adapters +
   default-OFF agent-swap experiment, Live toolbar/history. Done
   Phase 8: Kayn form unlock, SVG art pipeline, OGG music.
   Phase 9: Harmony Compat layer; `mod.json` `0.9.0-phase9`.)
2. Li's in-game test pass (`docs/TESTING.md`) and veto decisions above,
   Harmony approved Phase 9; agent-swap experiment now optional.
3. Replace personal-use assets before any sharing (portraits, Live
   FX/music, 31 item icons + status/card textures) or keep strictly
   personal.
- Compile (Phase 9, 2026-12-10): `build.sh` exit 0, **zero warnings**,
  DLL 605,696 bytes, SHA-256
  `84de5380ffc4f916c8cae9f749f40d859bae3e90f59e59b17dc035bb7a530f9f`,
  deterministic (two builds byte-identical), `mod.json`
  `0.9.0-phase9`, dist 787 files / 116,618,207 bytes. Harmony
  v2.4.3 `0Harmony.dll` (2,485,248 B, SHA-256
  `8ac54fdf0fab257148d68bc744d67609b74554ee72a4f3452e32030eaad009c6`)
  + MIT license packaged in `Dll/GodfatherAio/`, first in
  `dllPaths`. Registry merge: proof + 5 MatchAI + HeroHooks group =
  7 registry entries; MatchAI/HeroHooks toggles not re-registered.
  Packages held; no Phase 9 zips.
- Safety audit (Phase 9): Harmony/`AccessTools` grep hits only in
  `Blocks/Compat/` and `Blocks/MatchAI/MatchAiHarmonyPatches.cs`;
  no HttpClient/sockets/process/registry/P-Invoke in `src/` (own
  `*Registry` classes excepted); exactly one `UnityWebRequest` call
  site (allowlisted `file://` OGG, invariants above); file IO only
  via `SafeModFile`; localization ZH/EN parity every file
  (ModOptions 107/language).

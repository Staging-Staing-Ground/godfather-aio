# Static analysis: Live Reactions (3840366469) + Portraits (3554213202)

Date: 2026-12-08. Method: file inventory, JSON parsing/counts, PNG/WAV headers,
DLL ASCII/UTF-16 strings and referenced-type names only. **No DLL/executable was
run.** No dialogue lines or assets are reproduced here; category/key names and
counts only. This is for a clean-room, personal-use AIO: all toggles ON by
default (including Rival Fans), Chinese first + English, Korean optional,
new save, game + all DLC.

## Executive summary

- **Live Reactions is not a text pack.** It is a full presentation subsystem:
  event polling/tracking, FairyGUI overlay injection, danmaku lane layout,
  post-match surfaces, commentator/audience dialogue selection, rival-fan
  momentum/highlights, frame-sequence event FX, bounty aura, crowd audio, and
  four-phase match music. One 227,840-byte DLL drives everything.
- Content volume is heavily templated/combinatorial: each language has 5,000
  live lines in 25 categories, but a `Families` map collapses them to 500
  families (ZH) or 125 families (EN/KO). A clean-room version does **not** need
  5,000 hand-written lines per language to feel equivalent; it needs a good
  template/family/history system plus a smaller original corpus.
- **Portraits are trivial by comparison:** data-only, no DLL, no settings.
  19 portrait sets under one category folder, each with exactly
  `full_`, `head_`, `hex_` PNGs at fixed dimensions.
- UnityWebRequest in the Live DLL is almost certainly for **local audio
  loading**: `UnityWebRequestMultimedia.GetAudioClip`,
  `DownloadHandlerAudioClip`, audio extensions (`.wav/.ogg/.mp3`), path-safety
  strings, and **zero URL strings** (`http://`, `https://`, `file://`, `www.`
  all absent). Strings alone cannot prove no remote use (URLs could be
  constructed/reflected), but there is no positive evidence of networking.

---

## 1. Live Reactions — inventory

`mod.json`: name 嘴强王者 现场弹幕与赛后锐评 / "Mouth Kings Post Match Banter",
version 1.13.6, no dependencies, one DLL:
`Dll/MouthKingsRotation/MouthKingsRotation.dll`
(SHA-256 `b450ecab313989e0cc2712a87fc431e1ef64e458210b2af09acffa8c623c398e`).

496 files, 90,859,806 bytes total:

| Area | Files | Bytes | Contents |
|---|---:|---:|---|
| Music | 5 | 27,691,481 | 4 OGG tracks + manifest |
| Atmosphere/H3 | 217 | 23,417,353 | 7 event frame sequences × 31 PNG |
| KillFx/Celebrations | 94 | 14,498,213 | 3 multikill celebration sequences × 31 PNG + manifest |
| BountyAura | 32 | 9,837,492 | 31-frame aura sequence + manifest |
| Atmosphere (root) | 12 | 6,350,075 | 10 crowd WAVs, manifest, credits |
| KillFx 2/3/4/5 | 124 | 5,627,278 | 4 multikill sequences × 31 PNG |
| DanmakuLanguages/Korean | 2 | 1,112,796 | Live + Postmatch JSON |
| DanmakuLanguages/English | 2 | 909,512 | Live + Postmatch JSON |
| Root JSON | 3 | 1,264,225 | ZH LiveDanmaku, PostmatchDanmaku, DialoguePools |
| Localization/Chinese | 2 | 106,810 | Event.json, MVPComment.json |
| DLL | 1 | 227,840 | MouthKingsRotation.dll |

By extension: 465 PNG, 15 JSON, 10 WAV, 4 OGG, 1 TXT, 1 DLL. No PDB, no
source, no config INI/XML. All runtime state/settings are therefore either
in-DLL defaults or JSON the DLL writes itself (see §5).

Frame sequences are uniformly 31 frames. Dimensions: H3 events and KillFx
tiers 800×800; BountyAura 928×928; celebrations 1056×608 (3-kill) and
1216×672 (4/5-kill). Manifests declare 30 FPS, so each clip is ~1.03 s.

## 2. Live Reactions — data schemas and counts

### 2.1 LiveDanmaku.json (ZH root; EN/KO under DanmakuLanguages/)

Schema: `{Version, [Language|Composition], Lines, Families, Reactions,
[Headlines, UnknownPlayer, UnknownHero, Hold]}`. All three languages report
Version 1.8.2. ZH root has a `Composition` string instead of
`Language/Headlines/Unknown*/Hold`; EN/KO have the latter set. That asymmetry
suggests ZH is the source bank and EN/KO are generated/derived banks with
extra fallback labels, or the loader treats root as ZH implicitly.

`Lines`: **25 categories × 200 lines = 5,000 per language.**
Categories: `ambient, first, kill, hot, carry, legendary, multi, damage30,
damage40, damage50, tower, firsttower, outertower, innertower, dragon,
dragon_stack, pioneer, pioneer_stack, colossus, colossus_stack, dragon_soon,
pioneer_soon, colossus_soon, ace, shutdown`.

Placeholder tokens (occurrence counts): ZH uses `{team}` 3660, `{name}` 2740,
`{hero}` 1220, `{count}` 760, `{share}` 400, `{kills}` 100. EN/KO use
`{team}` 4400, `{name}` 4000, `{kills}`/`{share}`/`{count}` 1200 each and no
`{hero}`. So the EN/KO banks are structurally parallel but not literal
translations of the ZH templates.

`Families`: map from each of the 5,000 lines to a family id like
`ambient:0`. ZH: **500 unique families, exactly 10 lines each**. EN/KO:
**125 unique families, exactly 40 lines each**. This is an anti-repetition
device: pick/avoid by family so near-identical templated variants don't repeat
back-to-back. It also confirms the 5,000 lines are combinatorial expansions
of far fewer templates.

`Reactions`: **66 pools** = 22 moods × (base, `_chant`, `_reply`). Moods:
`idle, tension, cheer, hype, shock, godlike, output, push, dragon, pioneer,
colossus, ace, finish, despair, comeback, panic, relief, laugh, cheeky,
final_ahead, final_behind, final_even`. ZH: 17 pools × 35 + 49 pools × 20 =
**1,575**. EN/KO: 66 × 10 = **660** each. The chant/reply split implies
call-and-response sequencing in the rival/crowd director, not just random
one-liners.

`Headlines` (EN/KO only): 13 keys (`our_shutdown, first, multi, legendary,
firsttower, dragon, pioneer, colossus, ace, shutdown, finish, collapse,
comeback`), 1–3 lines each, 26 total. Presumably highlighted/pinned messages.

### 2.2 PostmatchDanmaku.json (×3 languages, identical structure)

Schema: `{Version, [Language, UnknownPlayer, Ours, Theirs], Topics,
Reactions}` (ZH root omits the bracketed labels).

`Topics`: **23 topics** (`win, lose, mvp, comments, replay, damage, taken,
gold, team_curve, hero_curve, athletes, hidden, manic, upset`, three
Chinese-meme topic keys retained untranslated in EN/KO, `group, swim, bracket,
series, interview, rewards`). Each topic is a list of 4–5 groups; each group
is a list of exactly 4 strings. Totals per language: 94 groups, **376 nested
strings**. The group-of-4 shape suggests a scripted mini-thread (e.g.
opener + replies) rather than independent lines. `Reactions`: flat list of
**60** strings. Placeholders: `{name}` dominant, plus `{series}, {kda},
{score}, {kp}, {winner}, {loser}, {share}, {gold}, {taken}, {damage}` —
i.e. post-match generation is stat-driven (KDA, KP, damage share, gold,
damage taken, series score).

### 2.3 DialoguePools.json (ZH only, root)

Schema: `{Pools: [{Id, Commentator, Condition, Keys, Lines}]}` —
**500 pools, 2,830 lines total** (415 pools × 6 lines, 85 × 4).
631 unique `Keys` across pools (403 pools have 1 key, 63 have 2, 34 have 3);
keys presumably bind pools to game text/setting ids.

Commentators: 17 named personas × 10 pools each = 170 pools (Id prefix `CCP`),
plus audience （观众） 330 pools (prefix `AUD`). Conditions are human-readable
ZH rule labels, ~110 distinct: performance tiers, MVP/SVP, pentakill,
damage-share ≥40%, zero-death, high-assist, role-specific MVP/perfect-score,
economy extremes, card-usage extremes, matchup (lane-opponent) comparisons,
random score-adjustment interactions, first blood/tower, participation rate,
equipment counts, etc. The single most common condition (144 pools) is
"reuse the base game's generic evaluation tier", i.e. much of this layer
re-skins vanilla commentator evaluation rather than inventing new triggers.

Placeholders: `{athlete}` 1644, `{club1}/{club2}` 18 each, `{hero}` 15,
small numbers of `{athlete2}, {location}, {threshold}, {coach}, {league},
{roundLimit}`.

**There is no EN/KO DialoguePools.** For our ZH-first + EN scope, commentator
pools are the biggest original-writing gap if we want EN parity here; the
danmaku banks already have EN structure to mirror.

### 2.4 Localization/Chinese/Event.json and MVPComment.json

These look like **overrides of base-game localization tables**, not mod-private
data: flat `{id: {Description}}` maps.

- `Event.json`: **147 entries**, ids `INT####_#` (98) and `INT####_#_#` (49) —
  interview/event text. Placeholders `{club}, {Athlete}, {Athlete1..5},
  {hero1..3}, {coach}` and rich-text color tags `[blue_c], [red_c],
  [ev_color], [crit_color]`.
- `MVPComment.json`: **659 entries**, id families `UC#_#` (358),
  `CC#_#_#` (119), `CCP_G#_#` (85), `CCP_#_#_#` (85), `CCP_#_#_#_#` (12).
  `{athlete}` appears 299 times.

Note the overlap: DialoguePools references 631 unique keys while
MVPComment defines 659 ids — the DLL likely injects/rewrites these setting
objects at `OnSettingObjectLoaded` (strings include
`UnitMvpSelectionCommentatorCommentSettingObject`, `TextBlockSettingObject`,
`KillTipSettingObject`, `LanguagePackSettingObject`) and/or rotates which
pool feeds a given key ("Rotation" in the DLL name). Clean-room implication:
we should define our own commentator/audience selection over the game's
setting objects, with our own ids where the API allows, rather than copying
their id mapping wholesale. Whether vanilla ids must be reused to hook the
existing UI is an API question for the Managed assemblies.

### 2.5 Manifests (FX/audio)

- `Atmosphere/manifest.json`: `{Enabled: true, Clips[7]}`; clip =
  `{Id, Kinds[], Fps, AnchorX, AnchorY, VisibleWidth, VisibleHeight,
  Frames[31]}`. Ids/kind mapping: `firstblood→[firstblood]`,
  `dragon→[dragon, colossus, contested_dragon, contested_colossus]`,
  `cyan_blades→[pioneer, contested_pioneer, spree_3, spree_4]`,
  `crimson_blades→[spree_5, spree_6]`,
  `ivory_wings→[spree_7, spree_8, ace, final, mvp, victory, defeat]`,
  `tower→[firsttower, tower]`, `climax→[comeback]`. Anchors/sizes are
  viewport fractions — resolution-independent overlay placement.
- `KillFx/manifest.json`: `{Enabled: true, Clips[4]}` keyed by `Kills` 2–5,
  same anchor/size/frames shape (no Id/Kinds).
- `KillFx/Celebrations/manifest.json`: `{Clips[3]}` for kills 3–5 with Ids
  `h3_multi_{3,4,5}_celebration`. Frame filenames step by 2
  (`f_00001, f_00003, …, f_00061`) — 31 of 61 source frames kept.
- `BountyAura/manifest.json`: `{Clips[2]}` (`blue`/`red`, `Red` bool,
  `TopFade 0.08`, rect `X/Y/W/H` fractions, 31 frames stepping by 2). Both
  colors reference the **same** `blue_master` frames; red is presumably a
  runtime tint/shader. DLL strings confirm a shared-master rule ("Both colors
  must share one H3 master and geometry").
- `Music/manifest.json`: `{CrossfadeSeconds: 1.25, Sets[1]}`; one set with
  four phase tracks: `BP, Player, Enemy, Inner` (draft / player turn / enemy
  turn / inner fight, by name and DLL `MatchMusicPhase` types).

### 2.6 Audio inventory

Crowd WAVs (all stereo 44.1 kHz 16-bit): `murmur` 7.0 s, `cheer_big_0..2`
4.4 s each (distinct hashes, same length), `applause` 3.8 s, `sigh` 3.4 s,
`cheer_soft_0..2` 2.4 s each, `gasp` 1.33 s. Credits file attributes crowd
cheer/gasp to CC BY 4.0 sources and sigh to CC0, with processing notes, and
states brief accents call the game's own Wwise events at runtime (no Wwise
bank shipped). Music: 4 OGGs, 14.0/8.5/2.8/2.4 MB (BP/Enemy/Inner/Player);
no credits for music in the package — treat as not reusable; our version
needs user-supplied or original/licensed tracks, or reuse of the game's
native BGM system only.

## 3. Live Reactions — DLL architecture implied by strings

Referenced assemblies/types: `Assembly-CSharp`, FairyGUI (`GImage`,
`GTextField`, `NTexture`), UnityEngine Core/Audio/ImageConversion/
UnityWebRequest(+Audio) modules, Newtonsoft.Json, and game namespaces
`GameMain.{AthleteSystem, BattleSystem, ClubSystem, FightSystem, MatchSystem,
MusicSystem, Procedure, UnitSystem(+MVPSelection)}`, `GameMainUI`,
`Utility.{SettingSystem, GameSystem.LocalizationSystem, FSMSystem,
DataStructure.SmartCollection, GeneralObject}`.

Mod entry hooks present: `OnModInit`, `OnSettingObjectLoaded`,
`OnGameEntered`, `OnBattleEntered`, `OnBattleExited` on a `ModScrptBase`
subclass. Beyond hooks it clearly **polls**: log strings mention
`pollMs=80`, `realTimePollMs=50`, surface/language polling timestamps.
Subsystem type names map cleanly to features:

- **Danmaku**: `DanmakuEngine, DanmakuOverlay, DanmakuLaneLayout/LaneSlot,
  DanmakuLibrary, DanmakuLocale, DanmakuHistory/HistoryPool, DanmakuSettings,
  DanmakuStyle, DanmakuFade, DanmakuArea, DanmakuMessage`. Log strings:
  persistent root layer, text non-touchable (click-through), toolbar 310×72
  in 2 rows, density button cycling 2/4/8, large messages span two lanes,
  bottom 48% of viewport reserved (card area kept clear), 16% edge fade,
  player-perspective coloring.
- **Rival fans**: `RivalCrowdDirector, RivalCrowdExpansion, RivalCrowdLines,
  RivalEventLines, RivalMomentum, RivalNumbersTracker/Cue,
  RivalObjectiveTracker/Cue, RivalVictoryTracker/Cue, RivalInk,
  RivalOutline, RivalButtonPattern, RivalRedTeam`, highlight bookkeeping
  (`rivalSinceHighlight`, `UpdateRivalHighlights`). Some rival line pools are
  **embedded in the DLL** as pipe-separated strings (not in JSON) — a
  clean-room version should put these in data files for auditability.
- **Events**: `MatchEventTracker/Frame/Cue, TeamEventFrame, RivalFightFrame,
  BattleRecorder`, getters for club kills, damage totals, kill streaks,
  pioneer counts/countdowns, first-tower winner, MVP athlete. UI surface
  names: `UI_C_BattleData_MainUI, UI_C_BattleMain_Settlement, UI_C_Mvp,
  UI_View_MiniEvent, UI_C_Battle_KillTip(+Icon)`, `BattleMainUI`,
  `BattleResultManager`, `ClubAffairAfterBattleInterview`.
- **FX**: `BountyAura{Bank,Clip,Frames,Rule,View}`, `KillFx{Bank,Clip,Gate}`,
  `MultiKillCelebration`, `NativeAnnouncementPlacement`,
  `NativeKillFx` — native kill-tip UI is used as an underlay/anchor rather
  than replaced.
- **Audio/music**: `StadiumAudio, MatchMusic{Bank,Phase,PhaseResolver,
  Preference,Set}, MusicBlend, MusicTurnReader, CardPlayMusicSession`,
  hooks into `GameMain.MusicSystem`, `MainMenuUI.BgmButton`, native BGM
  settings entry (`CustomBgmSettingsEntry`, `MouthKings_MatchMusicSetting`)
  with restore-to-default. Crowd audio volume follows the game's SFX volume
  (`ConfigVolume`, `effectAudioVolume`).
- **Settings/state files** the DLL reads/writes (names in strings):
  `MouthKingsDanmaku.json` (settings), `MouthKingsDanmakuHistory.json`
  (anti-repeat history), `MouthKingsMusic.json` (preference),
  `MouthKingsAtmosphere.json`, `MouthKingsRotation.json`; path fields
  `settingsPath, historyPath, preferencePath, statePath, modDirectory`,
  plus `Application.persistentDataPath`. So settings persist outside the
  Workshop folder, in the game's persistent data area.

Validation strings show the loader is defensive about its own data:
"Expected 5000 rare analysis lines and 66 crowd reaction pools",
"Expected 170 commentator pools", "Expected four native multi-kill FX clips",
"Expected H3 celebrations for three/four/five kills", path-escape checks
("Kill FX path escapes package", "Celebration path escapes package",
"Bounty frame escapes package", `SafePath`), "Invalid music filename",
"Ambiguous text routing", "Game text API changed", "Native music API
changed". Multiple `… unavailable` / `… stopped safely` / `disabled safely`
log paths imply per-subsystem try/catch isolation — a good pattern for our
AIO toggles: one failing block must not take down the rest.

## 4. Settings / toggles inferred

From UI/help strings and field names (original defaults where stated):

| Setting | Evidence | Original default | AIO default |
|---|---|---|---|
| Chat/danmaku toggle | "Toggle chat…", `Toggle`, `Enabled` | on (implied) | ON |
| Density | button cycles 2/4/8, `Density` | unknown | ON, mid density |
| Opacity | "Starts at 100% opacity", `Opacity` | 100% | 100% |
| Crowd audio | "Crowd ON/OFF", `ToggleAudio` | on (implied) | ON |
| Rival fans | "Rival fans (OFF by default)", `ToggleBloodthirsty` | **OFF** | **ON** (per user decision) |
| Match music | "Enable match music", native BGM settings entry | opt-in via settings | ON |
| Event FX (H3/KillFx) | manifest `Enabled: true` | on | ON |
| Language | `DanmakuLanguages`, auto from game language (`RefreshLanguage`, `CurrentLanguageKey`) | follows game | ZH first, EN; KO optional |
| History/anti-repeat | `DanmakuHistory`, history file | always | always |

Note the rival-fans help text implies turning rival mode off returns to
"normal chat" while effects stay enabled — i.e. rival is a mode layered on
the danmaku engine, not a separate overlay. Our toggle tree should mirror
that: `LiveReactions.Danmaku` parent, `RivalFans` child mode.

## 5. Suspicious-capability review (strings only)

Present: file IO (`ReadAllText/Bytes`, `WriteAllText`, `FileStream`,
`DirectoryInfo.GetFiles`, `CreateDirectory`), `persistentDataPath`,
reflection (`GetField/GetMethod/GetProperty/Invoke`, `System.Reflection`),
`SHA256` (likely asset/settings integrity or history hashing), Regex,
Newtonsoft.Json, UnityWebRequest audio (above), `Environment` (single
generic reference; no `GetEnvironmentVariable` string).

Absent: any URL (`http://`, `https://`, `file://`, `www.`), `HttpClient`,
`WebRequest` (non-Unity), `Socket/TcpClient/UdpClient`, `DownloadString`,
`Upload*`, `Process`, `powershell`, `cmd.exe`, `DllImport`, `kernel32`,
`shell32`, `Registry`, `Application.OpenURL`, Base64 decode, crypto
encrypt/decrypt, zip/gzip. `DownloadHandler` hits are Unity's audio download
handler types, consistent with local-file `GetAudioClip`.

Assessment: capability profile matches the advertised feature set (read mod
assets, write settings/history, reflect into game UI/API, load local audio).
Reflection + file write + UnityWebRequest are dual-use in principle, and
strings cannot prove absence of constructed URLs or reflected calls — but
there is no positive indicator of networking, process execution, credential
access, or persistence outside game settings/history files. For our AIO:
ban UnityWebRequest entirely if the game API offers a local audio path, or
restrict it to `file://` URIs under the mod folder with the same
path-escape validation; keep reflection behind a small, audited adapter.

## 6. Portraits (3554213202) — inventory and conventions

`mod.json`: 碧蓝航线X死或生 / "Azur Lane x Dead or Alive", version 1.0.0,
**`dllPaths: []`**, no dependencies. Pure data pack.

58 files, 22,318,475 bytes: 57 PNG + mod.json. Structure is exactly:

```
Portrait/
  Athlete_F/
    <PortraitId>/
      full_<PortraitId>.png    1024×2048, 8-bit RGBA
      head_<PortraitId>.png     256×256,  8-bit RGBA
      hex_<PortraitId>.png      256×256,  8-bit RGBA
```

19 portrait ids, all under `Athlete_F` only (no Athlete_M/Coach/Assistant
folders in this pack). Every folder has exactly the three files; folder name
== filename suffix in all 19 cases. Ids are CamelCase character+variant
names, some with underscores/parentheses (e.g. a `Kasumi_(Venus_Vacation)…`
pair) and variant suffixes like `Summer`, `WithoutBG`, `Hot_Springs`.
Size split: full 18,465,628 B; head 1,941,653 B; hex 1,910,899 B.

Implications for the AIO:

- Toggle = include/exclude (or rename) the `Portrait/Athlete_F/<id>` folders
  at packaging/install time; there is no code or settings surface. If the
  game only scans portrait folders at startup/new-save, that matches the
  user's "toggles apply on new run" decision.
- Clean-room: build the folder/naming/dimension structure and let the user
  drop in their personally-downloaded PNGs; do not redistribute the art.
  Validate on import: exact prefixes, folder==suffix, dimensions, RGBA.
- New-save-only scope avoids worrying about athletes in existing saves
  referencing portrait ids that a disabled toggle removed.

## 7. Clean-room build plan for these two blocks

Live Reactions, in dependency order:

1. **Adapter layer** over game API (battle state, events, MVP, settlement,
   interview surfaces, music system, localization) — reflection confined
   here, with "API changed → disable subsystem safely" fallbacks.
2. **Event tracker**: poll battle state (~50–100 ms) + hooks; derive the 25
   live categories, objective countdowns (`*_soon`), streaks, damage-share
   thresholds (30/40/50), shutdown/ace/finish/comeback/collapse.
3. **Danmaku engine**: FairyGUI overlay, click-through, lane layout with
   two-lane large messages, density 2/4/8, opacity, bottom-reserved card
   area, edge fade, family-based anti-repeat + persisted history.
4. **Content schema** (ours, ZH first + EN): categories as above; template
   lines with placeholders `{team},{name},{hero},{count},{share},{kills}`;
   `Families` dedupe map; reactions 22 moods × base/chant/reply; headlines;
   postmatch topics as 4-string threads + stat placeholders. Target far
   fewer than 5,000 lines/language — rely on templates/families. KO: schema
   supports it; content optional/later.
5. **Commentator/audience pools**: condition evaluator over post-match stats
   (tiers, MVP/SVP, role, economy, cards, matchup), 17-persona structure is
   theirs — use our own persona count/names; ZH first, EN second.
6. **Rival fans mode** (ON by default in AIO): red/blue coloring, momentum,
   numbers/objective/victory cues, highlights pinned from normal flow,
   chant/reply sequencing. Lines in data files, not embedded in DLL.
7. **FX**: manifest-driven frame sequences (31 frames @30 FPS, viewport-
   fraction anchors) for event kinds, multikill tiers 2–5, celebrations
   3–5, bounty aura with runtime red tint from one master. Original or
   user-supplied frames; do not reuse theirs.
8. **Audio**: crowd one-shots/loops with bounded overlap, volume from game
   SFX setting; four-phase match music with ~1.25 s crossfade and
   restore-native-default. Licensed/original/user-supplied audio only;
   crowd credits show CC BY/CC0 sourcing is a viable route.
9. **Settings**: JSON in persistent data path, per-subsystem toggles all ON,
   density/opacity persisted, history persisted; every subsystem isolated
   so a failure disables only itself.

Portraits: packaging-time folder inclusion + import validation as in §6.

Open API questions (need Managed assemblies / Mod Tool project): exact
FairyGUI surface names and lifecycle, setting-object injection points for
commentator text, native music/BGM API, Wwise event access for accents,
portrait scan timing, and whether danmaku overlay can attach without
reflection into private fields.

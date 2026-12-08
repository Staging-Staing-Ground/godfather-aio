# Godfather AIO — Live Reactions （现场弹幕） + Portraits: design & data schema

Status: design skeleton, 2026-12-08. Clean-room: based only on
`MODLIST_SPEC.md` decisions and the schema/count analysis in
`analysis-live-portraits.md`. No dialogue lines, assets, ids, or code from the
reference mod are reused. All sample lines in `data/live/` are original and
marked as samples.

Decisions applied: personal use only; **Chinese first + English** (Korean
schema-ready, content later/optional); **every toggle ON by default, including
Rival Fans**; toggles need only take effect on a new run unless on-the-go is
trivial; new save + game + all DLC; no network, no downloads, no process
launching, no obfuscation, source shipped with the DLL.

---

## 1. Goals / non-goals

Goals (functional parity of *experience*, not of content):

- Live danmaku during battle + post-match settlement, click-through, never
  covering the card area.
- Rival-fans mode layered on the same engine: two-sided banter, momentum,
  pinned highlights, chant/reply sequencing.
- Event FX frame sequences (first blood/tower, objectives, sprees, multikills,
  ace, comeback, bounty aura) anchored resolution-independently.
- Crowd audio accents + four-phase match music with crossfade and clean
  restore of native BGM behaviour.
- Commentator/audience post-match evaluation, interview and MVP-comment text
  selection driven by match stats.
- Portrait pack structure + validation so the user can drop in their own PNGs.

Non-goals: copying the reference corpus/assets; Korean content at launch;
mid-save toggling of content that a save may reference; any network feature.

## 2. Architecture overview

```
ModScrptBase hooks
  OnModInit ──────────────► register options, load settings + data banks
  OnSettingObjectLoaded ──► inject commentator/interview/MVP text settings
  OnGameEntered ──────────► resolve language, warm caches, reset history scope
  OnBattleEntered ────────► start BattleSession (tracker + overlay + audio)
  OnBattleExited ─────────► stop session, hand stats to PostmatchDirector

BattleSession
  GameAdapter      (only place reflection is allowed; see §3)
  EventTracker     (poll + hook hybrid; emits MatchEvent, see §4)
  ReactionDirector (event -> mood/category -> line selection, pacing, §5)
  DanmakuOverlay   (FairyGUI, lanes, rendering, §6)
  RivalDirector    (momentum, highlights, chant/reply, §7)
  FxPlayer         (manifest frame sequences, §8)
  CrowdAudio       (one-shots/loop, §9)
  MatchMusic       (4-phase crossfade, §10)
PostmatchDirector  (threads, topics, commentators, interviews, §12)
ContentBank        (templates/families/pools, history/anti-repeat, §11)
SettingsStore      (JSON in persistentDataPath, §13)
```

Every subsystem is constructed inside its own try/catch and exposes
`Enabled` + `Healthy`. A failure logs once, disables only that subsystem, and
the rest of the block (and AIO) keeps running. This mirrors the reference
mod's evident "disabled safely" pattern and is a hard requirement, because
this block touches the most fragile surface (private UI/API).

## 3. Game adapter (reflection quarantine)

All reflection into game types/fields lives in one `GameAdapter` class with a
small typed surface, e.g.:

- `TryGetBattleSnapshot(out BattleSnapshot)` — phase, round, team kills,
  damage totals, streaks, objective state/countdowns, first-tower winner,
  bounty per athlete, MVP candidate, settlement/interview surface presence.
- `TryGetSurface(SurfaceKind)` — battle main UI, settlement, MVP, kill-tip,
  interview; returns FairyGUI component or null.
- `Music` — current native BGM state, set/restore custom phase track,
  read native BGM/SFX volume settings.
- `Localization.CurrentLanguage` — game language key.
- `TextSettings` — register/replace commentator, interview, MVP-comment
  setting objects (exact injection point TBD from Managed assemblies).

Rules: resolve members once at init, cache delegates; if any required member
is missing (game update), mark dependent subsystems unhealthy instead of
throwing per-frame. No reflection anywhere else in the block. No Harmony
patching planned for this block; polling + official hooks first (see §4).
If a needed signal is only reachable via patching, that is a design-review
decision, not an implementation detail.

## 4. Event model: hooks + polling hybrid

Official hooks give lifecycle only (battle entered/exited), not in-battle
events, so the tracker polls a snapshot and diffs it:

- Poll interval: 80 ms normal, 50 ms while a fight/inner phase is active
  (matches the reference mod's observed cadence; cheap snapshot, no allocs in
  steady state — reuse buffers, diff value fields).
- Diffing emits typed `MatchEvent`s: `FirstBlood, Kill, MultiKill(n),
  Spree(n), Shutdown, Ace, Tower(first/outer/inner), Dragon, DragonStack,
  Pioneer, PioneerStack, Colossus, ColossusStack, ObjectiveSoon(kind),
  DamageShareThreshold(30/40/50), Comeback, Collapse, Finish, BountyHigh`.
- Each event carries: side (player/enemy/neutral), athlete/hero display
  names, counts (kills, stacks), damage share, round, timestamp, and a
  priority (headline > major > minor > ambient).
- Debounce/coalesce: multiple kills in one poll window collapse into the
  highest multikill event plus at most one ordinary kill line; objective
  "soon" events fire once per countdown crossing.
- Ambient heartbeat: if no event for N seconds (density-dependent), emit an
  `Ambient` tick so chat never feels dead; suppressed during settlement.
- Post-match: on battle exit, freeze final stats into `MatchSummary`
  (winner, score, per-athlete KDA/KP/damage/taken/gold/share, MVP/SVP,
  series score if available) for §12.

Why not pure hooks/Harmony: fewer moving parts, survives game updates
better, and 50–80 ms latency is invisible for crowd reactions. Cost: snapshot
field discovery depends on Managed assemblies (open question, §16).

## 5. Reaction director (pacing & selection)

- Input: `MatchEvent` stream. Output: `ChatMessage` queue for the overlay.
- Mapping: event → (danmaku category, mood). Categories keep the 25-way
  split found in analysis (`ambient, first, kill, hot, carry, legendary,
  multi, damage30/40/50, tower, firsttower, outertower, innertower, dragon,
  dragon_stack, pioneer, pioneer_stack, colossus, colossus_stack,
  dragon_soon, pioneer_soon, colossus_soon, ace, shutdown`) because it is a
  good event taxonomy; the *lines* are ours.
- Burst shaping per density setting (§13): each event spawns a small burst
  (headline 3–6 messages staggered 120–400 ms, minor 1–2, ambient 1),
  capped by a token bucket so teamfights don't flood lanes.
- Selection: weighted random over templates in category, filtered by
  anti-repeat history (§11), then placeholder filling (`{team} {name}
  {hero} {count} {share} {kills}`), then optional chant/reply follow-up
  from the mood's reaction pools (§7, §11).
- Side perspective: messages are coloured/styled from the player's
  perspective in normal mode; in Rival mode each message has an explicit
  allegiance (§7).
- Fallbacks: unknown athlete/hero names use localised fallback labels from
  the bank (`unknownPlayer`, `unknownHero`); a category with no lines in the
  active language falls back ZH → EN → silent skip (never raw template text).

## 6. Danmaku overlay (FairyGUI)

- One persistent, non-touchable (click-through) root layer attached above
  battle UI, below modal dialogs if the surface API allows ordering;
  created lazily on first battle, hidden (not destroyed) between battles.
- Layout: lanes across the top ~52% of the viewport; **bottom 48% reserved**
  for cards/hand. Lane height from font size; large/headline messages may
  span two lanes. 16% horizontal edge fade. Resolution-independent: all
  geometry in viewport fractions, recomputed on resize.
- Motion: right-to-left scroll at per-message speed jitter; lane allocator
  prevents overlap (a lane is free when the previous message's tail has
  cleared the entry zone). Highlight messages (§7) pin at a side rail
  instead of scrolling.
- Style: font size/weight tiers (normal, chant, headline), side colours,
  outline/shadow for readability, global opacity from settings (default
  100%). Text fields pooled; textures none (pure text) — cheap.
- Toolbar: small in-battle control cluster (chat on/off, density cycle
  2/4/8, opacity step, crowd audio, rival fans) — all also in mod options;
  toolbar changes persist immediately (on-the-go trivial here).
- Safety: if surface attach fails, danmaku disables itself; FX/audio/music
  continue independently.

## 7. Rival fans & momentum

Rival mode is a *mode of the danmaku engine*, not a second overlay
(toggle `LiveReactions.RivalFans`, **ON by default** in AIO).

- Two allegiances (player side / enemy side) with distinct colours; every
  message generated in rival mode is assigned a side, including ambient
  banter (weighted by momentum).
- Momentum: scalar in [-1, +1] from the player's perspective. Kills,
  objectives, towers, multikills push it toward the scoring side with
  diminishing returns; it decays toward 0 over ~20–30 s. Momentum drives:
  ambient side weighting, chant probability, mood selection
  (`final_ahead/behind/even` near match end), and crowd-audio intensity.
- Numbers/objective/victory cues: when a side is outnumbered in a fight,
  takes an objective, or closes the game, the *losing* side gets reply/
  despair pools and the winning side gets chant pools — call-and-response:
  a chant message has a probability to schedule a reply from the other
  side 0.8–2 s later.
- Highlights: every ~10 rival messages, the strongest recent message per
  side is promoted to a pinned highlight (max 2 per side, replaced by
  newer stronger ones, cleared on battle exit). Headline events
  (first blood, ace, shutdown, finish, comeback/collapse, objectives)
  can pin immediately.
- Turning rival off mid-battle returns to normal single-perspective chat;
  FX/audio unaffected. (On-the-go trivial: director flag only.)

## 8. Event FX (frame sequences)

Manifest-driven, data-only; no FX logic hard-coded per clip.

- Clip kinds: `firstblood, firsttower, tower, dragon, pioneer, colossus,
  contested_*, spree_3..8, ace, comeback, final, mvp, victory, defeat`,
  multikill tiers 2–5, celebrations 3–5, bounty aura.
- Format: PNG frame sequence, default 31 frames @ 30 FPS (~1.03 s),
  viewport-fraction anchor + visible size, optional tint, blend, z-order
  relative to native kill-tip announcement (native UI stays as underlay;
  we never hide it).
- Player: pooled `GImage`s, frames preloaded lazily per kind and cached;
  at most 2 concurrent clips (new headline pre-empts minor); click-through
  always; card area exclusion via anchor validation in the manifest loader.
- Bounty aura: athletes with bounty ≥ 200 get a looping aura clip anchored
  to their portrait, one master sequence, enemy side via runtime tint.
  Position tracking polls portrait bounds at FX tick rate; if bounds are
  unavailable, aura disables safely.
- Assets: original or user-supplied frames only. Loader validates: frame
  files exist under the mod folder (path-escape check), count matches
  manifest, dimensions consistent; invalid clip = skipped + logged, never
  fatal. Schema example: `data/live/fx-manifest.example.json`.

## 9. Crowd audio (no network, minimal file access)

- Cues: `murmur` loop (low, momentum-scaled), `cheer_soft`, `cheer_big`,
  `applause`, `gasp`, `sigh` one-shots mapped from events/moods, with
  per-cue cooldowns and a max-voices cap (e.g. 4) to avoid stacking mush.
- Volume follows the game's SFX volume setting × user crowd volume (§13).
- Loading: **UnityWebRequest is banned by default.** Preferred order:
  1. Game/mod API local-audio loader if one exists.
  2. Decode WAV ourselves (PCM WAV is trivial; ship crowd audio as WAV) into
     an `AudioClip` via `AudioClip.Create` + `SetData` — zero web stack.
  3. Only if OGG is required: `UnityWebRequestMultimedia.GetAudioClip`
     restricted to `file://` URIs constructed from a validated absolute path
     under the mod folder, with an allowlist check that rejects any URI not
     starting with that exact prefix. No other UnityWebRequest use anywhere.
- All file reads go through one `SafeModFile` helper: resolves under mod
  folder, rejects `..`/absolute escapes, extension allowlist
  (`.json .png .wav .ogg .txt`). Audio must be original, CC0/CC-BY with
  credits file, or user-supplied (personal use).

## 10. Match music (4-phase)

- Phases: `BP` (draft), `Player` (player turn), `Enemy` (enemy turn),
  `Inner` (inner fight). Phase resolver reads battle state via adapter;
  transitions crossfade over 1.25 s (manifest-configurable).
- Integration: prefer the game's native BGM/custom-BGM settings entry so
  volume/mute behaviour stays native; store the user's previous native
  preference and **restore it** when the block is disabled or the game
  exits a battle. If native integration is unavailable, fall back to our
  own two `AudioSource`s at native BGM volume — and if that also fails,
  music disables safely.
- Tracks: user-supplied or licensed/original only (reference music has no
  credits and is not reusable). Manifest schema:
  `data/live/audio-manifest.example.json`. Missing track for a phase =
  keep previous phase playing, log once.
- Toggle `LiveReactions.MatchMusic` ON by default; turning off restores
  native BGM immediately (on-the-go trivial).

## 11. Content system: templates, families, history (ZH first + EN)

The reference banks expand ~500 ZH families into 5,000 lines; we invert
that: author templates + slot vocabularies, expand at runtime.

### 11.1 Template model

A line is a template with placeholders and slot pools:

```json
{ "id": "kill.001", "family": "kill:praise",
  "zh": "{name}这波{verb}得太干净了", "en": "{name} cleaned that up so well",
  "slots": { "verb": { "zh": ["收", "打"], "en": ["played"] } },
  "weight": 1.0, "tags": ["positive"] }
```

- One record carries both languages (ZH primary, EN required for launch
  categories, KO optional field later) — keeps parity auditable in one file
  instead of parallel banks drifting apart.
- Placeholders: `{team} {name} {hero} {count} {share} {kills}` live;
  post-match adds `{kda} {kp} {score} {winner} {loser} {gold} {taken}
  {damage} {series}`; dialogue adds `{athlete} {athlete2} {club1} {club2}
  {coach} {league} {roundLimit} {threshold} {location}`.
- Slot pools (verbs, adjectives, openers, closers) multiply variety:
  e.g. 40 templates × 6 openers × 8 closers ≈ 1,920 surface forms per
  category from 54 authored strings. Target corpus: ~35–60 templates per
  live category, ~15–25 per reaction pool — roughly 1,200–1,800 authored
  ZH strings + EN equivalents, feeling larger than the reference bank.
- `family` groups near-identical templates; anti-repeat works at family
  level first, exact-string level second.

### 11.2 Anti-repeat history

- In-memory: last N families/messages per category (ring buffer), cooldown
  weights instead of hard bans (a family seen recently is down-weighted,
  not impossible — avoids starvation in small categories).
- Persisted: lightweight history JSON in persistentDataPath (family ids +
  timestamps only, capped size) so consecutive matches don't open with the
  same lines. Corrupt/missing history = start fresh, never fatal.
- Deterministic seed option for testing (settings `DebugSeed`, default off).

### 11.3 Reaction pools (moods)

22 moods × (`base`, `chant`, `reply`) as in analysis (`idle, tension, cheer,
hype, shock, godlike, output, push, dragon, pioneer, colossus, ace, finish,
despair, comeback, panic, relief, laugh, cheeky, final_ahead, final_behind,
final_even`). Same template record shape; mood pools may omit placeholders.
Chant = short rhythmic lines suitable for repetition; reply = comebacks
addressed to the other side (rival mode) or self-deprecating (normal mode).

### 11.4 Headlines

Small pool keyed by event kind (`first, multi, legendary, firsttower,
dragon, pioneer, colossus, ace, shutdown, finish, collapse, comeback,
our_shutdown`) for pinned/highlight rendering; larger font, two-lane span.

## 12. Commentators, audience, interviews, post-match

### 12.1 Commentator/audience pools

- Our own personas (count/names ours; 17 is their structure, not a
  requirement — start with 8–12 distinct voices + generic audience).
  Persona = `{id, nameZh, nameEn, style tags, catchphrase slots}`.
- Pool = `{id, personaId|"audience", condition, keys[], templates[]}`.
  `condition` is a structured predicate over `MatchSummary`, not a free-text
  label: e.g. `{ "mvp": true, "damageShareGte": 0.4 }`,
  `{ "deathsEq": 0, "role": "support" }`, `{ "tier": "S" }` (reuse vanilla
  evaluation tier where the API exposes it — the single biggest condition
  class in the reference data).
- Selection: evaluate all pools, prefer most specific match, weighted random
  among ties, anti-repeat by pool id. ZH first; EN templates in same record.
- Injection: via setting objects at `OnSettingObjectLoaded` if the API
  requires vanilla ids to hook existing UI; our pool ids stay namespaced
  (`aio.live.*`) regardless. Exact mechanism = open API question (§16).

### 12.2 Post-match threads & topics

- Topics keep the useful taxonomy (win/lose/mvp/damage/taken/gold/curves/
  athletes/upset/bracket/series/interview/rewards…), each topic = list of
  **threads**; a thread = exactly 4 messages rendered as a mini
  conversation (opener + 3 replies, alternating allegiance in rival mode).
- Topic activation from `MatchSummary` (e.g. `damage` topic only if someone
  crossed a share threshold), then 1 thread per active topic, stat
  placeholders filled. Plus a flat `reactions` pool for settlement-screen
  ambient chat.
- Schema + samples: `data/live/postmatch.example.json`.

### 12.3 Interviews & MVP comments

- Interview entries keyed by our ids with condition + placeholders
  (`{club} {athlete} {coach} {hero}`…), rich-text colour tags passed through
  only from an allowlist (`[blue_c] [red_c] [ev_color] [crit_color]`) —
  data files must not inject arbitrary markup.
- MVP comment pools by persona + condition (as §12.1), short form.
- Schema + samples: `data/live/dialogue-pools.example.json`.

## 13. Toggle tree & settings

All booleans default **true**. Values in brackets are defaults.

```
LiveReactions.Enabled
├─ Danmaku
│  ├─ RivalFans            (mode; ON by default per user decision)
│  ├─ Headlines            (pinned highlights)
│  └─ PostmatchChat
├─ Commentary              (commentator/audience pools)
├─ Interviews              (interview + MVP-comment text)
├─ EventEffects
│  ├─ KillFx               (multikill tiers + celebrations)
│  └─ BountyAura
├─ CrowdAudio
├─ MatchMusic
└─ Portraits.Enabled       (sibling block; packaging-time, see §14)
   └─ AzurLaneDoA          (user-supplied pack)

Settings (values, persisted):
  Density        [4]        2 | 4 | 8   (messages scale)
  Opacity        [1.0]      0.2 .. 1.0
  CrowdVolume    [1.0]      0 .. 1, multiplies game SFX volume
  MusicVolume    [1.0]      0 .. 1, multiplies game BGM volume
  Language       [auto]     auto | zh | en   (ko later)
  ToolbarVisible [true]
  DebugSeed      [0]        0 = random
```

- Persistence: one JSON in persistentDataPath (`GodfatherAIO.Live.json`),
  written atomically (temp + replace), versioned with migration stub.
  History in a separate capped JSON. Nothing written into the mod folder.
- Toggle timing: Danmaku/RivalFans/FX/Audio/Music/opacity/density apply
  on-the-go (director/overlay flags). Commentary/Interviews text injection
  and Portraits apply on new run/save (setting objects/portrait scan) —
  consistent with the user's new-run decision.
- Disabled block = registers nothing: no overlay, no polling, no setting
  injection, native BGM untouched.

## 14. Portrait pack toggle & validation

Data-only block; structure mirrors the game's expected layout:

```
Portrait/<Category>/<PortraitId>/
  full_<PortraitId>.png   1024×2048 RGBA
  head_<PortraitId>.png    256×256  RGBA
  hex_<PortraitId>.png     256×256  RGBA
```

Categories: `Athlete_F`, `Athlete_M`, `Coach_F`, `Coach_M`, `Assistant`
(only those the game scans; confirm from Managed/API). The reference pack
ships 19 sets under `Athlete_F` only.

- Toggle mechanics: packaging/install-time include/exclude of pack folders
  (rename to `<Pack>.disabled` or omit from the AIO content folder).
  Per-pack toggle (`Portraits.<Pack>.Enabled`, default ON); per-portrait
  enable list optional later. Applies on new run (portrait scan timing TBD).
- Import validation (run by our packaging script and, cheaply, at mod init
  in debug): folder name == filename suffix; exactly the three files;
  PNG signature + IHDR dimensions + RGBA; no extra executables/scripts in
  pack; total size reported. Invalid set = skipped + logged with reason,
  never fatal, never partially registered.
- Clean-room: we ship structure, validator, and manifest schema only.
  Art is user-supplied from their own download for personal use; the AIO
  package must not redistribute it. Manifest example:
  `data/live/portraits.manifest.example.json`.

## 15. Data files (skeleton in `data/live/`)

| File | Purpose |
|---|---|
| `README.md` | How to read/extend the skeleton; sample-content warning |
| `settings.example.json` | Toggle tree + settings with defaults (§13) |
| `danmaku-templates.example.json` | Live categories, templates, slots, families, headlines, fallbacks |
| `reactions.example.json` | Mood pools base/chant/reply |
| `postmatch.example.json` | Topics, 4-message threads, reactions |
| `dialogue-pools.example.json` | Personas, commentator/audience pools, interview/MVP entries |
| `fx-manifest.example.json` | Frame-sequence clips, anchors, kinds |
| `audio-manifest.example.json` | Crowd cues + 4-phase music, credits |
| `portraits.manifest.example.json` | Pack declaration + validation expectations |

Conventions: UTF-8 JSON, `version` field per file, ids namespaced
`aio.live.*`, every text record `{zh, en}` (ko optional), `_comment` fields
allowed in skeleton only. Loader validates schema version, placeholder
names against the allowlist per context, and file paths via `SafeModFile`;
unknown fields ignored (forward-compatible), missing required fields skip
that record with a log line.

## 16. Open API questions (need Managed assemblies)

1. Battle snapshot fields: kills/streaks/damage/objective countdowns/bounty/
   phase — public getters or reflection-only?
2. FairyGUI surface names/lifecycle for battle, settlement, MVP, kill-tip,
   interview; layer ordering vs modals; resize events.
3. Setting-object injection for commentator/interview/MVP text: must vanilla
   ids be reused, or can new ids bind to existing UI?
4. Native music/BGM API: custom track entry, phase/turn signal, volume and
   restore semantics; Wwise accent events accessible?
5. Portrait scan timing and category list; are portrait ids referenced in
   saves (new-save-only scope makes this low-risk)?
6. Mod options API shape (bool/enum/slider) for density/opacity in-game.
7. Localization: current-language key values; rich-text tag allowlist.

## 17. Build order

1. Adapter + snapshot + event tracker (log-only mode) — prove signals.
2. Content loader + template/family/history engine + settings store.
3. Overlay + lanes + director (normal mode), toolbar.
4. Rival director (momentum/highlights/chant-reply).
5. FX player + bounty aura (placeholder original frames first).
6. Crowd audio (WAV decode path) + match music with restore.
7. Post-match director + commentator/interview injection.
8. Portrait packaging + validator.
9. Content pass: ZH corpus to target counts, EN parity, playtest pacing.

Each step ships behind its toggle, default ON, with safe-disable on error.

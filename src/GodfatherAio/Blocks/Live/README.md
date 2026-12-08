# Blocks/Live — Live Reactions (Phase 2C engine + 3C integration + 4C completion + 7D polish)

Clean-room code and text. Options in `AioOptions.cs` (grouped, all default
ON incl. RivalFans; density/opacity/volumes are int range sliders), hooks in
`GodfatherAioScript.cs` (init / battle entered / start / exited). Poll tick =
FairyGUI `Timers.inst.AddUpdate`, throttled 50–80 ms. Any Live exception
safe-disables Live for that battle only; each subsystem (danmaku, FX, audio,
panel) also fails independently. No network, no process launching, no
reflection, no P/Invoke, no UnityWebRequest anywhere in this block.

**Phase 4C** completed the previously inert pieces: post-match chat panel,
commentary/interview/MVP pool engine, FX frame-sequence player, crowd audio
+ 4-phase music, highlight-rail rendering, bounty signal workaround, and a
large original content expansion. Binary assets (FX frames, crowd WAVs,
music) are user-supplied for the personal build — see
`ASSETS-PROVENANCE.md` for the copy mapping, music OGG→WAV conversion, and
credits. Missing assets make only that clip/cue/phase inert.

**Phase 7D** polish: in-battle toolbar (density/opacity/mute/collapse,
session overrides that yield to options-menu changes), persisted
anti-repeat history (`Data/Live/history.json`, family ids + rendered-line
hashes only, atomic capped write via SafeModFile), enemy-turn music from
the public `BattleTeam.IsOperating` signal, and overlay ordering below
modals/popups with game-font/stroke/edge-fade/resize handling.

## Files

| File | What |
|---|---|
| `LiveSettings.cs` | Toggle tree (all ON incl. RivalFans) + density/opacity/volumes/language, normalisation. Pure data. |
| `LiveEvents.cs` | Side/priority/event taxonomy, `LiveEvent`, `BattleSnapshot`, `ISnapshotSource`, `MatchSummary`. |
| `SnapshotDiffTracker.cs` | Poll-and-diff tracker: first blood, kill/multikill coalescing, ace, shutdown, streaks, damage-share tiers, towers, objective stacks + soon warnings, bounty, comeback/collapse, ambient heartbeat. |
| `ContentEngine.cs` | Templates/slots/`ContentBank`, allowlisted placeholder rendering, weighted picking, anti-repeat history. |
| `LiveContentExpansion.cs` | Phase 4C embedded original ZH+EN records: extra category/headline/reaction templates (incl. 7 new moods), 10 personas, commentary/MVP/interview/thread/reaction dialogue. Merged over the JSON bank at load; also keeps Live working if JSON is missing. |
| `RivalMomentum.cs` | Momentum scalar [-1,1], decay, chant/reply probabilities, mood selection. |
| `DanmakuDirector.cs` | Burst shaping, token bucket, chant/reply, headline pinning, `LaneAllocator`, `HighlightRail` state. |
| `SafeModFile.cs` | Only filesystem door: mod-folder containment, extension allowlist; Phase 7D adds the sole write path (`.json`/`.txt`, 256 KB cap, atomic temp+replace). No network. |
| `LiveUiAdapter.cs` | FairyGUI danmaku surface: click-through scrolling lanes + highlight rails, ordering below modals/popups (`LiveOverlayOrdering`), game font + stroke/shadow, per-message edge fade, resize relayout, measured text width. `ILiveAudio` seam. |
| `LiveToolbar.cs` | In-battle toolbar: density ×2/4/8, opacity cycle, mute/unmute, collapse handle; top-centre, auto-dim, ZH/EN labels, below modals. |
| `LiveHistoryStore.cs` | Anti-repeat persistence: hand-written JSON subset at `Data/Live/history.json` via SafeModFile only; hashes, never line text/names; corrupt/newer files ignored. |
| `LiveContentLoader.cs` | Parses `Data/Live/content.zh-en.json` via SafeModFile (Newtonsoft), validates, skips invalid records. |
| `LiveGameAdapter.cs` | Public-API snapshot adapter (ILSpy-verified, no reflection). Bounty = gold-drop growth above first-observed baseline (`C_Data.GoldDropBeingKilledGetValue()`). |
| `PostmatchEngine.cs` | Pure post-match director: condition-scored commentary/MVP/interview selection, topic threads, reactions → ordered panel script with reveal delays. |
| `PostmatchPanel.cs` | FairyGUI settlement-side panel: timed line reveal, scroll/dim, auto-fade + self-detach. Click-through. |
| `FxManifest.cs` | Pure clip catalogue + event→clip / event→crowd-cue mapping, music phase resolver + equal-power crossfade maths. |
| `FxPlayer.cs` | Frame-sequence player: SafeModFile PNGs → `Texture2D.LoadImage` → pooled `GImage`s, max 2 concurrent, headline pre-emption, looping bounty auras on side rails (enemy red-tinted). |
| `WavDecoder.cs` | Clean-room RIFF/WAV decoder (PCM 8/16/24/32 + float32) + `BountyTracker` baseline logic. OGG deliberately not decoded. |
| `LiveAudio.cs` | Crowd cues (variants, cooldowns, voice cap, murmur loop) + 4-phase music (BP/Player/Enemy/Inner, 1.25 s crossfade) via `AudioClip.Create/SetData`. WAV only. |
| `LiveBlock.cs` | Session coordinator wiring all subsystems; post-match panel outlives battle detach on the same timer. |
| `LiveSelfTests.cs` / `LivePhase4SelfTests.cs` / `LivePhase7SelfTests.cs` | Pure-logic checks (not shipped in DLL). Phase 7 covers toolbar cycles/mute, enemy-turn music, edge-fade/font maths, history round-trip/corruption, contained atomic write. |
| `ASSETS-PROVENANCE.md` | Personal-use asset provenance, copy mapping, music conversion, credits, parent build checklist. |

Content: `data/live/content.zh-en.json` (266 records) **plus** the embedded
Phase 4C expansion in `LiveContentExpansion.cs` (see
`EmbeddedRecordCount`; ZH primary + EN paired throughout).

## Build integration still needed from parent (build.sh untouched in 7D)

Phase 4C sources/references/assets were integrated by the parent. For
Phase 7D the parent must add two sources to build.sh's explicit list:
`LiveToolbar.cs`, `LiveHistoryStore.cs` (self-test files stay out; no new
references needed). Until then the build fails on LiveBlock references.

Verified by compiling **all** sources to a temp DLL with the build.sh
reference set and running the pure self-tests in a console harness (see
parent report). In-game behaviour still untested.

## Remaining unknowns / inert paths

1. **Music Enemy phase** (solved 7D): `BattleTeam.IsOperating` is public
   and true for exactly that team's operation phase; adapter maps it to
   `BattleSnapshot.OperatingSide`. Native BGM is still never touched (no
   verified pause/restore API), so music is additive — possible
   double-music until native integration is confirmed in-game.
2. **Music OGG**: not decoded by design; phases stay inert until WAVs are
   packaged (conversion documented). Crowd WAVs work as-is.
3. **Bounty aura placement**: side rails, not portrait-anchored (portrait
   bounds are not public API). Bounty signal is gold-drop growth above
   baseline; late first poll inflates baseline (safe direction).
4. **Overlay ordering/font** (addressed 7D, in-game unverified): roots
   keep `sortingOrder` 0 and re-seat below the first modal Window (or stay
   put under popups); `UIConfig.defaultFont` + stroke/shadow; 16% edge
   fade; resize relayout; toolbar shipped. Exact battle-UI sibling names
   remain unknown — ordering is relative to modals/popups only.
5. **Commentary/interview injection into vanilla UI**: not attempted; our
   pools render in our own post-match panel instead (no setting-object
   injection, no vanilla id reuse).
6. **Persistence**: anti-repeat history persists (7D, hashes only);
   toolbar overrides are session-only and options remain the durable
   settings store.
7. Objective countdowns are rounds (15 s/round estimate); MVP is a
   kills/damage proxy; first-tower latched by observation.

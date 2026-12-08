using System;
using System.Collections.Generic;
using FairyGUI;
using GameMain.BattleSystem;
using UnityEngine;
using Utility.GameSystem.LocalizationSystem;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Live Reactions session coordinator (Phase 3C integration).
    ///
    /// Wiring: GodfatherAioScript calls Init once, OnBattleEntered /
    /// OnBattleStart to attach, OnBattleExited to detach. Polling runs on
    /// FairyGUI's per-frame update timer (Timers.inst.AddUpdate — the
    /// tick hook; there is no per-frame mod hook in ModScrptBase).
    /// Snapshot poll is throttled to ~80 ms (50 ms in fight); the overlay
    /// scroll animation ticks every frame.
    ///
    /// Safe-disable contract: every entry point and every tick catches all
    /// exceptions. A failure disables Live for the rest of that battle
    /// (timer removed, overlay detached, one warning logged) and can never
    /// break the battle or the other AIO blocks. Content is loaded lazily
    /// on first battle via SafeModFile only; missing/corrupt content
    /// disables Live only.
    ///
    /// Settings are re-read from mod options at each battle start (toggle
    /// changes take effect next battle, per design; density/opacity also
    /// refresh live every ~1 s since that is trivial here).
    ///
    /// Phase 4C completion: post-match chat panel, commentary/interview/
    /// MVP pool engine (original content), FX frame-sequence player,
    /// crowd WAV + 4-phase OGG music (single allowlisted file:// UnityWebRequest in LiveAudio),
    /// highlight-rail rendering, bounty aura via gold-drop baseline.
    /// Phase 7D polish: in-battle toolbar (density/opacity/mute, session
    /// overrides), persisted anti-repeat history (family ids + rendered
    /// hashes only, SafeModFile atomic write), enemy-turn music via the
    /// public BattleTeam.IsOperating signal, overlay ordering below
    /// modals/popups, game-font/stroke/edge-fade/resize handling.
    /// Still inert/unknown: native BGM integration (music is additive),
    /// portrait-anchored aura placement (side rails instead). See README.
    /// </summary>
    internal static class LiveBlock
    {
        private static string _modFolder;
        private static ContentBank _bank;
        private static bool _bankLoadAttempted;

        private static Battle _battle;
        private static LiveSettings _settings;
        private static LiveGameAdapter _adapter;
        private static SnapshotDiffTracker _tracker;
        private static RivalMomentum _momentum;
        private static DanmakuDirector _director;
        private static LaneAllocator _lanes;
        private static FairyGuiDanmakuSurface _surface;
        private static LiveToolbar _toolbar;
        // Anti-repeat history is shared across battles in the session and
        // persisted to Data/Live/history.json (Phase 7D).
        private static readonly AntiRepeatHistory _history =
            new AntiRepeatHistory();
        private static bool _historyLoaded;
        // Toolbar session overrides: survive the 1 s options refresh and
        // battle changes; an actual options-menu change clears them.
        private static bool _hasDensityOverride;
        private static int _densityOverride;
        private static bool _hasOpacityOverride;
        private static float _opacityOverride;
        private static bool _audioMuted;
        private static bool _toolbarCollapsed;
        private static int _lastOptionsDensity = -1;
        private static float _lastOptionsOpacity = -1f;
        private static FxPlayer _fx;
        private static LiveAudio _audio;
        private static PostmatchPanel _panel;
        private static bool _panelTicking;
        private static BattleSnapshot _snapshot;
        private static bool _attached;
        private static bool _disabledThisBattle;
        private static double _clock;          // battle-clock seconds (unscaled)
        private static float _pollAccumulator;
        private static float _settingsAccumulator;
        private static readonly List<LiveEvent> EventBuffer = new List<LiveEvent>();

        public static void Init(string modFolder)
        {
            try
            {
                if (!string.IsNullOrEmpty(modFolder))
                    _modFolder = modFolder;
                Debug.Log("[GodfatherAIO][Live] Live Reactions registered (content loads on first battle).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Init failed, Live disabled: " + ex.Message);
                _disabledThisBattle = true;
            }
        }

        public static void OnBattleEntered(Battle battle)
        {
            Attach(battle);
        }

        public static void OnBattleStart(Battle battle)
        {
            // Idempotent: covers battles where Entered fired before options
            // were readable, or re-entry after a transient disable.
            if (!_attached && !_disabledThisBattle)
                Attach(battle);
        }

        public static void OnBattleExited(Battle battle)
        {
            bool panelShown = false;
            try
            {
                if (_attached && _adapter != null && _settings != null
                    && (_settings.PostmatchChatActive
                        || _settings.CommentaryActive
                        || _settings.InterviewsActive))
                {
                    MatchSummary summary = _adapter.BuildSummary();
                    Debug.Log("[GodfatherAIO][Live] Match finished: winner=" + summary.Winner +
                              " kills " + summary.PlayerKills + "-" + summary.EnemyKills +
                              " mvp=" + (summary.MvpName ?? "?") + ".");
                    var director = new PostmatchDirector(
                        LiveContentExpansion.Personas(),
                        LiveContentExpansion.Dialogue(),
                        _settings.DebugSeed);
                    List<PostmatchLine> script = director.BuildPanel(
                        summary, _settings, _settings.Language);
                    _panel = new PostmatchPanel();
                    panelShown = _panel.Show(script, _settings.Opacity);
                    if (!panelShown) _panel = null;
                }
            }
            catch (Exception)
            {
                // Summary/panel are best-effort; detach must always run.
                panelShown = false;
                _panel = null;
            }
            Detach(keepPanelTimer: panelShown);
            _disabledThisBattle = false;
        }

        private static void Attach(Battle battle)
        {
            try
            {
                if (_attached || battle == null) return;
                if (string.IsNullOrEmpty(_modFolder))
                    _modFolder = AioOptions.ModFolderPath;

                // A lingering post-match panel from the last battle goes away.
                if (_panel != null) { _panel.Detach(); _panel = null; }
                _panelTicking = false;

                _settings = ReadSettings();
                ApplyToolbarOverrides(_settings);
                if (!_settings.Enabled)
                {
                    Debug.Log("[GodfatherAIO][Live] Disabled by options for this battle.");
                    return;
                }

                if (!_bankLoadAttempted)
                {
                    _bankLoadAttempted = true;
                    _bank = LiveContentLoader.Load(_modFolder);
                    if (_bank == null) _bank = new ContentBank();
                    // Embedded Phase 4C expansion merges over the JSON bank;
                    // it also keeps Live functional if the JSON is missing.
                    LiveContentExpansion.MergeInto(_bank);
                }

                _battle = battle;
                _adapter = new LiveGameAdapter(battle);
                _tracker = new SnapshotDiffTracker();
                _momentum = new RivalMomentum();
                if (!_historyLoaded)
                {
                    _historyLoaded = true;
                    LiveHistoryStore.Load(_modFolder, _history);
                }
                var engine = new TemplateEngine(_bank, _history, _settings.DebugSeed);
                _director = new DanmakuDirector(_settings, engine, _momentum);
                _lanes = new LaneAllocator(10, _settings.DebugSeed != 0 ? new System.Random(_settings.DebugSeed) : new System.Random());
                _snapshot = new BattleSnapshot();
                _clock = 0;
                _pollAccumulator = 0f;
                _settingsAccumulator = 0f;
                EventBuffer.Clear();

                if (_settings.DanmakuActive)
                {
                    _surface = new FairyGuiDanmakuSurface();
                    _surface.Attach();
                    _surface.SetOpacity(_settings.Opacity);
                }
                if (_settings.EventEffects)
                {
                    _fx = new FxPlayer(_modFolder);
                    _fx.Attach();
                }
                if (_settings.CrowdAudioActive || _settings.MatchMusicActive)
                {
                    _audio = new LiveAudio(_modFolder, _settings);
                    _audio.Attach();
                    _audio.SetPhase(MusicPhase.Bp);
                }

                if (_settings.ToolbarVisible || _toolbarCollapsed)
                {
                    _settings.ToolbarVisible = !_toolbarCollapsed;
                    _toolbar = new LiveToolbar(_settings, _settings.Language,
                                               OnToolbarChanged);
                    _toolbar.Attach();
                }

                Timers.inst.AddUpdate(OnTick);
                _attached = true;
                Debug.Log("[GodfatherAIO][Live] Overlay attached (density=" + _settings.Density +
                          ", opacity=" + _settings.Opacity.ToString("0.00") +
                          ", rival=" + _settings.RivalFans + ").");
            }
            catch (Exception ex)
            {
                DisableForBattle("attach failed", ex);
            }
        }

        private static void Detach()
        {
            Detach(keepPanelTimer: false);
        }

        private static void Detach(bool keepPanelTimer)
        {
            if (!keepPanelTimer)
            {
                try { Timers.inst.Remove(OnTick); }
                catch (Exception) { /* timer may not exist pre-init */ }
                if (_panel != null) { _panel.Detach(); _panel = null; }
                _panelTicking = false;
            }
            else
            {
                _panelTicking = true; // timer stays for panel reveal/fade
            }
            try { _toolbar?.Detach(); }
            catch (Exception) { /* toolbar teardown must not throw */ }
            _toolbar = null;
            // Persist anti-repeat history (best-effort; hashes only).
            if (_historyLoaded && !string.IsNullOrEmpty(_modFolder))
                LiveHistoryStore.Save(_modFolder, _history);
            try { _surface?.Detach(); }
            catch (Exception) { /* overlay teardown must not throw */ }
            try { _fx?.Detach(); }
            catch (Exception) { /* FX teardown must not throw */ }
            try { _audio?.StopAllAndRestoreNative(); }
            catch (Exception) { /* audio teardown must not throw */ }
            _fx = null;
            _audio = null;
            _attached = false;
            _battle = null;
            _adapter = null;
            _tracker = null;
            _momentum = null;
            _director = null;
            _lanes = null;
            _surface = null;
            _snapshot = null;
            EventBuffer.Clear();
        }

        private static void DisableForBattle(string what, Exception ex)
        {
            if (!_disabledThisBattle)
                Debug.LogWarning("[GodfatherAIO][Live] " + what +
                                 "; Live safe-disabled for this battle: " + ex.Message);
            _disabledThisBattle = true;
            Detach();
        }

        private static void OnTick(object param)
        {
            if (!_attached)
            {
                // Post-match panel outlives the battle session.
                if (_panelTicking && _panel != null)
                {
                    float pdt = Time.unscaledDeltaTime;
                    if (pdt < 0f) pdt = 0f;
                    if (pdt > 0.25f) pdt = 0.25f;
                    if (!_panel.Tick(pdt))
                    {
                        _panel = null;
                        _panelTicking = false;
                        try { Timers.inst.Remove(OnTick); }
                        catch (Exception) { /* already gone */ }
                    }
                }
                return;
            }
            try
            {
                float dt = Time.unscaledDeltaTime;
                if (dt < 0f) dt = 0f;
                if (dt > 0.25f) dt = 0.25f; // tab-out / hitch guard
                _clock += dt;

                // Live-refresh density/opacity ~1x/s (trivial OTG); other
                // toggles apply next battle.
                _settingsAccumulator += dt;
                if (_settingsAccumulator >= 1f)
                {
                    _settingsAccumulator = 0f;
                    LiveSettings fresh = ReadSettings();
                    // An options-menu change wins over a toolbar override;
                    // unchanged options leave the override in place.
                    if (_lastOptionsDensity >= 0
                        && fresh.Density != _lastOptionsDensity)
                        _hasDensityOverride = false;
                    if (_lastOptionsOpacity >= 0f
                        && Math.Abs(fresh.Opacity - _lastOptionsOpacity) > 0.001f)
                        _hasOpacityOverride = false;
                    _lastOptionsDensity = fresh.Density;
                    _lastOptionsOpacity = fresh.Opacity;
                    int oldDensity = _settings.Density;
                    float oldOpacity = _settings.Opacity;
                    _settings.Density = _hasDensityOverride
                        ? _densityOverride : fresh.Density;
                    _settings.Opacity = _hasOpacityOverride
                        ? _opacityOverride : fresh.Opacity;
                    _settings.CrowdVolume = fresh.CrowdVolume;
                    _settings.MusicVolume = fresh.MusicVolume;
                    _settings.AudioMuted = _audioMuted;
                    _settings.Normalize();
                    if (_surface != null) _surface.SetOpacity(_settings.Opacity);
                    if (_toolbar != null
                        && (_settings.Density != oldDensity
                            || Math.Abs(_settings.Opacity - oldOpacity) > 0.001f))
                        _toolbar.RefreshLabels();
                }

                _pollAccumulator += dt;
                float pollInterval = _snapshot != null && _snapshot.InFight ? 0.05f : 0.08f;
                if (_pollAccumulator >= pollInterval)
                {
                    _pollAccumulator = 0f;
                    Poll();
                }

                if (_surface != null && _settings.DanmakuActive)
                {
                    foreach (ChatMessage message in _director.DrainDue(_clock, 24))
                    {
                        if (message.Pinned) continue; // shown via highlight rail
                        // Width estimate only for lane spacing; surface clips.
                        float widthFraction = Math.Min(0.6f, 0.02f + (message.Text?.Length ?? 0) * 0.012f);
                        int lane = _lanes.TryReserve(_clock, widthFraction, message.Speed,
                                                     message.Priority >= LivePriority.Major);
                        if (lane < 0) continue; // lanes full: drop, chat is lossy
                        _surface.ShowScrolling(message, lane, _lanes.LaneCount);
                    }
                    if (_settings.HeadlinesActive)
                        _surface.ShowHighlights(_director.Highlights.For(LiveSide.Player),
                                                _director.Highlights.For(LiveSide.Enemy));
                    _surface.Tick(dt);
                }
                if (_fx != null) _fx.Tick(dt);
                if (_audio != null) _audio.Tick(dt);
                if (_toolbar != null) _toolbar.Tick(dt);
            }
            catch (Exception ex)
            {
                DisableForBattle("tick failed", ex);
            }
        }

        private static void Poll()
        {
            _adapter.ElapsedSeconds = _clock;
            if (!_adapter.TryGetSnapshot(_snapshot))
                return; // transient (draft/loading): idle, keep overlay
            _momentum.Tick(_clock);
            EventBuffer.Clear();
            _tracker.Poll(_snapshot, EventBuffer);
            foreach (LiveEvent ev in EventBuffer)
            {
                _director.OnEvent(ev, _settings.Language);
                if (_fx != null) _fx.OnEvent(ev, _settings);
                if (_audio != null)
                    _audio.OnEvent(ev, (float)Math.Abs(_momentum.Value));
            }
            if (_fx != null) _fx.SyncBountyAuras(_snapshot, _settings);
            if (_audio != null)
            {
                _audio.SetPhase(MusicPhaseResolver.Resolve(
                    _snapshot, _snapshot.TurnHint, battleEntered: true));
                _audio.SetMurmurLevel(
                    0.25f + 0.75f * (float)Math.Abs(_momentum.Value));
            }
        }

        private static void ApplyToolbarOverrides(LiveSettings settings)
        {
            _lastOptionsDensity = settings.Density;
            _lastOptionsOpacity = settings.Opacity;
            if (_hasDensityOverride) settings.Density = _densityOverride;
            if (_hasOpacityOverride) settings.Opacity = _opacityOverride;
            settings.AudioMuted = _audioMuted;
            settings.ToolbarVisible = !_toolbarCollapsed;
            settings.Normalize();
        }

        private static void OnToolbarChanged()
        {
            if (_settings == null) return;
            _hasDensityOverride = true;
            _densityOverride = _settings.Density;
            _hasOpacityOverride = true;
            _opacityOverride = _settings.Opacity;
            _audioMuted = _settings.AudioMuted;
            _toolbarCollapsed = !_settings.ToolbarVisible;
            if (_surface != null) _surface.SetOpacity(_settings.Opacity);
        }

        private static LiveSettings ReadSettings()
        {
            var settings = new LiveSettings
            {
                Enabled = AioOptions.Get(AioOptions.LiveEnabled),
                Danmaku = AioOptions.Get(AioOptions.LiveDanmaku),
                RivalFans = AioOptions.Get(AioOptions.LiveRivalFans),
                Headlines = AioOptions.Get(AioOptions.LiveHeadlines),
                PostmatchChat = AioOptions.Get(AioOptions.LivePostmatchChat),
                Commentary = AioOptions.Get(AioOptions.LiveCommentary),
                Interviews = AioOptions.Get(AioOptions.LiveInterviews),
                EventEffects = AioOptions.Get(AioOptions.LiveEventEffects),
                KillFx = AioOptions.Get(AioOptions.LiveKillFx),
                BountyAura = AioOptions.Get(AioOptions.LiveBountyAura),
                CrowdAudio = AioOptions.Get(AioOptions.LiveCrowdAudio),
                MatchMusic = AioOptions.Get(AioOptions.LiveMatchMusic),
                Density = AioOptions.GetRange(AioOptions.LiveDensity, 4),
                Opacity = AioOptions.GetRange(AioOptions.LiveOpacityPercent, 100) / 100f,
                CrowdVolume = AioOptions.GetRange(AioOptions.LiveCrowdVolumePercent, 100) / 100f,
                MusicVolume = AioOptions.GetRange(AioOptions.LiveMusicVolumePercent, 100) / 100f,
                Language = "auto",
            };
            settings.Normalize();
            try
            {
                settings.Language = settings.ResolveLanguage(LocalizationCenter.CurrentLanguageKey);
            }
            catch (Exception)
            {
                settings.Language = "zh"; // Chinese first fallback
            }
            return settings;
        }
    }
}

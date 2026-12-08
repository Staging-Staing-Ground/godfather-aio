using System;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Live Reactions settings model (Phase 2C skeleton, standalone).
    ///
    /// Design: design-live-reactions.md §13. Every boolean defaults ON,
    /// including RivalFans (user decision). This class is pure data +
    /// normalisation; persistence (JSON in persistentDataPath) and the
    /// in-game mod-options registration are integration work and deliberately
    /// NOT done here, so this file has no Unity/game dependencies and can be
    /// unit-tested anywhere.
    ///
    /// Toggle timing (per design): Danmaku/RivalFans/Headlines/EventEffects/
    /// CrowdAudio/MatchMusic and the value settings apply on-the-go.
    /// Commentary/Interviews (setting-object injection) and Portraits apply
    /// on a new run. Nothing here enforces that; the director checks flags
    /// at use time, which makes on-the-go the natural behaviour.
    /// </summary>
    public sealed class LiveSettings
    {
        // ---- Toggle tree (all default true) ----
        public bool Enabled = true;

        public bool Danmaku = true;
        public bool RivalFans = true;      // ON by default in AIO (differs from reference)
        public bool Headlines = true;      // pinned highlights
        public bool PostmatchChat = true;

        public bool Commentary = true;     // commentator/audience pools
        public bool Interviews = true;     // interview + MVP-comment text

        public bool EventEffects = true;
        public bool KillFx = true;         // multikill tiers + celebrations
        public bool BountyAura = true;

        public bool CrowdAudio = true;
        public bool MatchMusic = true;

        // ---- Value settings ----
        /// <summary>Message density scale. Allowed values: 2, 4, 8.</summary>
        public int Density = 4;

        /// <summary>Global danmaku opacity, 0.2..1.0.</summary>
        public float Opacity = 1.0f;

        /// <summary>Multiplier on the game's SFX volume for crowd cues, 0..1.</summary>
        public float CrowdVolume = 1.0f;

        /// <summary>Multiplier on the game's BGM volume for match music, 0..1.</summary>
        public float MusicVolume = 1.0f;

        /// <summary>"auto" | "zh" | "en" (ko later). Chinese is primary.</summary>
        public string Language = "auto";

        public bool ToolbarVisible = true;

        /// <summary>Toolbar mute (session override, Phase 7D): silences
        /// crowd + music without rewriting the stored volume sliders, so
        /// unmuting restores the previous levels exactly.</summary>
        public bool AudioMuted = false;

        /// <summary>0 = random. Non-zero seeds the picker for reproducible tests.</summary>
        public int DebugSeed = 0;

        public static LiveSettings Defaults()
        {
            return new LiveSettings();
        }

        /// <summary>
        /// Clamps/snaps every value into its legal range. Call after loading
        /// from disk or after a toolbar change. Never throws.
        /// </summary>
        public void Normalize()
        {
            Density = SnapDensity(Density);
            Opacity = Clamp(Opacity, 0.2f, 1.0f, 1.0f);
            CrowdVolume = Clamp(CrowdVolume, 0f, 1f, 1f);
            MusicVolume = Clamp(MusicVolume, 0f, 1f, 1f);
            Language = NormalizeLanguage(Language);
        }

        public static int SnapDensity(int value)
        {
            if (value <= 2) return 2;
            if (value <= 4) return 4;
            return 8;
        }

        /// <summary>Cycles 2 -> 4 -> 8 -> 2 (toolbar density button).</summary>
        public int CycleDensity()
        {
            Density = Density >= 8 ? 2 : Density * 2;
            return Density;
        }

        /// <summary>Cycles opacity 100 -> 75 -> 50 -> 35 -> 100 percent
        /// (toolbar opacity button). Snaps to the nearest step below the
        /// current value so option-slider values join the cycle cleanly.</summary>
        public float CycleOpacity()
        {
            if (Opacity > 0.875f) Opacity = 0.75f;
            else if (Opacity > 0.625f) Opacity = 0.50f;
            else if (Opacity > 0.425f) Opacity = 0.35f;
            else Opacity = 1.0f;
            return Opacity;
        }

        /// <summary>Toolbar mute toggle; returns the new muted state.</summary>
        public bool ToggleMute()
        {
            AudioMuted = !AudioMuted;
            return AudioMuted;
        }

        /// <summary>Volume actually applied to crowd cues (mute-aware).</summary>
        public float EffectiveCrowdVolume
        {
            get { return AudioMuted ? 0f : CrowdVolume; }
        }

        /// <summary>Volume actually applied to match music (mute-aware).</summary>
        public float EffectiveMusicVolume
        {
            get { return AudioMuted ? 0f : MusicVolume; }
        }

        public static string NormalizeLanguage(string value)
        {
            if (string.IsNullOrEmpty(value)) return "auto";
            string v = value.Trim().ToLowerInvariant();
            if (v == "zh" || v == "cn" || v == "chinese") return "zh";
            if (v == "en" || v == "english") return "en";
            return "auto";
        }

        /// <summary>
        /// Resolves the effective content language. "auto" follows the game
        /// language key when known; anything unrecognised falls back to
        /// Chinese (primary), matching the design's ZH -> EN -> silent rule
        /// at the line level.
        /// </summary>
        public string ResolveLanguage(string gameLanguageKey)
        {
            string lang = NormalizeLanguage(Language);
            if (lang != "auto") return lang;
            if (!string.IsNullOrEmpty(gameLanguageKey))
            {
                string key = gameLanguageKey.Trim().ToLowerInvariant();
                if (key.Contains("english") || key == "en") return "en";
                if (key.Contains("chinese") || key == "zh" || key.Contains("cn")) return "zh";
            }
            return "zh";
        }

        private static float Clamp(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        // ---- Effective-feature helpers (parent toggle AND child) ----
        // A disabled parent silences children without rewriting their stored
        // values, so re-enabling restores the user's previous choices.

        public bool DanmakuActive { get { return Enabled && Danmaku; } }
        public bool RivalActive { get { return DanmakuActive && RivalFans; } }
        public bool HeadlinesActive { get { return DanmakuActive && Headlines; } }
        public bool PostmatchChatActive { get { return Enabled && PostmatchChat; } }
        public bool CommentaryActive { get { return Enabled && Commentary; } }
        public bool InterviewsActive { get { return Enabled && Interviews; } }
        public bool KillFxActive { get { return Enabled && EventEffects && KillFx; } }
        public bool BountyAuraActive { get { return Enabled && EventEffects && BountyAura; } }
        public bool CrowdAudioActive { get { return Enabled && CrowdAudio; } }
        public bool MatchMusicActive { get { return Enabled && MatchMusic; } }

        /// <summary>
        /// Burst-size multiplier implied by density: 2 -> 0.5x, 4 -> 1x, 8 -> 2x.
        /// </summary>
        public float DensityScale
        {
            get { return SnapDensity(Density) / 4.0f; }
        }
    }
}

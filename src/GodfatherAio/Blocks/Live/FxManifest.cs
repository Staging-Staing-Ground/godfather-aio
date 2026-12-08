using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// One frame-sequence clip definition (design §8). Paths are relative
    /// to the mod folder and always resolved through SafeModFile; geometry
    /// is viewport fractions so placement is resolution-independent.
    /// FramePattern uses {0} for the 1-based frame number with the format
    /// in FrameNumberFormat (e.g. "0000" or step-2 "f_{0:00000}").
    /// </summary>
    public sealed class FxClipDef
    {
        public string Id;
        public string FramePattern;     // e.g. Assets/Live/Fx/H3/firstblood/{0:0000}.png
        public int FrameCount = 31;
        public int FrameStep = 1;       // filename step (celebrations/aura use 2)
        public int FrameStart = 1;
        public float Fps = 30f;
        public float AnchorX = 0.5f;    // centre, viewport fraction
        public float AnchorY = 0.42f;
        public float WidthFraction = 0.62f;
        public float HeightFraction = 0.34f;
        public bool Loop;
        public LivePriority Priority = LivePriority.Major;

        public string FramePath(int frameIndex)
        {
            int n = FrameStart + frameIndex * FrameStep;
            return string.Format(FramePattern, n);
        }

        public float DurationSeconds
        {
            get { return Fps > 0f ? FrameCount / Fps : 0f; }
        }
    }

    /// <summary>
    /// Built-in clip catalogue + event mapping. Asset layout mirrors the
    /// personal-use package described in ASSETS-PROVENANCE.md:
    ///   Assets/Live/Fx/H3/&lt;clip&gt;/0001..0031.png
    ///   Assets/Live/Fx/KillFx/&lt;2..5&gt;/0001..0031.png
    ///   Assets/Live/Fx/Celebrations/&lt;3..5&gt;/f_00001,f_00003,...
    ///   Assets/Live/Fx/BountyAura/blue_master/f_00001,f_00003,...
    /// Missing files simply make that clip inert (logged once).
    /// </summary>
    public static class FxManifest
    {
        public const string AuraClipId = "bounty_aura";

        private static FxClipDef H3(string id, string folder, float w, float h,
                                    LivePriority priority)
        {
            return new FxClipDef
            {
                Id = id,
                FramePattern = "Assets/Live/Fx/H3/" + folder + "/{0:0000}.png",
                WidthFraction = w,
                HeightFraction = h,
                Priority = priority,
            };
        }

        private static FxClipDef Kill(int kills)
        {
            return new FxClipDef
            {
                Id = "kill_" + kills,
                FramePattern = "Assets/Live/Fx/KillFx/" + kills + "/{0:0000}.png",
                WidthFraction = 0.46f,
                HeightFraction = 0.20f,
                AnchorY = 0.40f,
                Priority = LivePriority.Major,
            };
        }

        private static FxClipDef Celebration(int kills)
        {
            return new FxClipDef
            {
                Id = "celebration_" + kills,
                FramePattern = "Assets/Live/Fx/Celebrations/" + kills
                             + "/f_{0:00000}.png",
                FrameStep = 2,
                WidthFraction = 0.72f,
                HeightFraction = 0.52f,
                AnchorY = 0.42f,
                Priority = LivePriority.Headline,
            };
        }

        public static List<FxClipDef> BuiltInClips()
        {
            return new List<FxClipDef>
            {
                H3("firstblood", "firstblood", 0.72f, 0.39f, LivePriority.Headline),
                H3("tower", "tower", 0.66f, 0.36f, LivePriority.Major),
                H3("dragon", "dragon", 0.70f, 0.40f, LivePriority.Major),
                H3("crimson_blades", "crimson_blades", 0.70f, 0.40f, LivePriority.Major),
                H3("cyan_blades", "cyan_blades", 0.70f, 0.40f, LivePriority.Major),
                H3("ivory_wings", "ivory_wings", 0.76f, 0.46f, LivePriority.Headline),
                H3("climax", "climax", 0.76f, 0.46f, LivePriority.Headline),
                Kill(2), Kill(3), Kill(4), Kill(5),
                Celebration(3), Celebration(4), Celebration(5),
                new FxClipDef
                {
                    Id = AuraClipId,
                    FramePattern = "Assets/Live/Fx/BountyAura/blue_master/f_{0:00000}.png",
                    FrameStep = 2,
                    Loop = true,
                    WidthFraction = 0.11f,
                    HeightFraction = 0.16f,
                    Priority = LivePriority.Minor,
                },
            };
        }

        /// <summary>
        /// Event -> clip id, or null when the event has no FX. KillFx
        /// toggle gates multikill/celebration clips; EventEffects gates all
        /// (checked by caller via settings helpers).
        /// </summary>
        public static string ClipIdForEvent(LiveEvent ev, LiveSettings settings)
        {
            if (ev == null || settings == null || !settings.Enabled
                || !settings.EventEffects)
                return null;
            switch (ev.Kind)
            {
                case LiveEventKind.FirstBlood:
                    return "firstblood";
                case LiveEventKind.FirstTower:
                case LiveEventKind.Tower:
                case LiveEventKind.OuterTower:
                case LiveEventKind.InnerTower:
                    return "tower";
                case LiveEventKind.Dragon:
                case LiveEventKind.DragonStack:
                    return "dragon";
                case LiveEventKind.Pioneer:
                case LiveEventKind.PioneerStack:
                case LiveEventKind.Colossus:
                case LiveEventKind.ColossusStack:
                    return ev.Side == LiveSide.Enemy ? "cyan_blades" : "crimson_blades";
                case LiveEventKind.MultiKill:
                    if (!settings.KillFx) return null;
                    if (ev.Count >= 3)
                        return "celebration_" + Math.Min(5, ev.Count);
                    return "kill_2";
                case LiveEventKind.Legendary:
                case LiveEventKind.HotStreak:
                    return ev.Count >= 7 ? "ivory_wings" : "crimson_blades";
                case LiveEventKind.Ace:
                case LiveEventKind.Finish:
                    return "ivory_wings";
                case LiveEventKind.Comeback:
                case LiveEventKind.Collapse:
                    return "climax";
                case LiveEventKind.Shutdown:
                    return "cyan_blades";
                default:
                    return null;
            }
        }

        /// <summary>Crowd-audio cue for an event, or null. Pure mapping.</summary>
        public static string CrowdCueForEvent(LiveEvent ev)
        {
            if (ev == null) return null;
            switch (ev.Kind)
            {
                case LiveEventKind.FirstBlood:
                case LiveEventKind.Ace:
                case LiveEventKind.Legendary:
                case LiveEventKind.Comeback:
                    return "cheer_big";
                case LiveEventKind.MultiKill:
                    return ev.Count >= 3 ? "cheer_big" : "cheer_soft";
                case LiveEventKind.Kill:
                case LiveEventKind.HotStreak:
                case LiveEventKind.Carry:
                case LiveEventKind.DamageShare:
                    return "cheer_soft";
                case LiveEventKind.Dragon:
                case LiveEventKind.Pioneer:
                case LiveEventKind.Colossus:
                case LiveEventKind.FirstTower:
                case LiveEventKind.Tower:
                case LiveEventKind.OuterTower:
                case LiveEventKind.InnerTower:
                    return "applause";
                case LiveEventKind.Shutdown:
                case LiveEventKind.Collapse:
                    return ev.Side == LiveSide.Player ? "cheer_big" : "gasp";
                case LiveEventKind.BountyHigh:
                    return "gasp";
                case LiveEventKind.Finish:
                    return ev.Side == LiveSide.Player ? "cheer_big" : "sigh";
                default:
                    return null;
            }
        }
    }

    /// <summary>Four match-music phases (design §10).</summary>
    public enum MusicPhase
    {
        None = 0,
        Bp,      // draft / pre-battle
        Player,  // player turn / planning
        Enemy,   // enemy turn
        Inner,   // inner fight
    }

    /// <summary>
    /// Pure phase resolution + crossfade maths. Phase 7D: the adapter now
    /// supplies a real turn signal (BattleTeam.IsOperating, public), carried
    /// on the snapshot as OperatingSide/TurnHint; an explicit turnHint
    /// argument still wins when non-zero (tests / future signals).
    /// turnHint: 1 = player, 2 = enemy, 0 = unknown (then Player planning
    /// music outside fights, never a fabricated Enemy turn).
    /// </summary>
    public static class MusicPhaseResolver
    {
        public static MusicPhase Resolve(BattleSnapshot snap, int turnHint,
                                         bool battleEntered)
        {
            if (!battleEntered) return MusicPhase.None;
            if (snap == null) return MusicPhase.Bp;
            if (snap.Finished) return MusicPhase.None;
            if (snap.InFight) return MusicPhase.Inner;
            if (snap.Round <= 0 && snap.Athletes.Count == 0)
                return MusicPhase.Bp;
            int hint = turnHint != 0 ? turnHint : snap.TurnHint;
            if (hint == 2) return MusicPhase.Enemy;
            return MusicPhase.Player;
        }

        public static string TrackFileName(MusicPhase phase)
        {
            switch (phase)
            {
                case MusicPhase.Bp: return "BP";
                case MusicPhase.Player: return "Player";
                case MusicPhase.Enemy: return "Enemy";
                case MusicPhase.Inner: return "Inner";
                default: return null;
            }
        }

        /// <summary>
        /// Equal-power crossfade gains at t in [0,1]:
        /// out = cos(t*pi/2), in = sin(t*pi/2). Constant perceived power.
        /// </summary>
        public static void CrossfadeGains(float t, out float fadeOut,
                                          out float fadeIn)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            double angle = t * Math.PI / 2.0;
            fadeOut = (float)Math.Cos(angle);
            fadeIn = (float)Math.Sin(angle);
        }
    }
}

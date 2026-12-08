using System;
using System.Collections.Generic;
using System.IO;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Phase 7D pure-logic checks (not shipped in the DLL): toolbar
    /// setting cycles/mute, enemy-turn music resolution, edge-fade/font
    /// maths, anti-repeat history persistence round-trip + corruption
    /// tolerance, SafeModFile contained atomic write.
    /// </summary>
    public static class LivePhase7SelfTests
    {
        public static List<string> RunAll()
        {
            var failures = new List<string>();
            ToolbarSettings(failures);
            EnemyTurnMusic(failures);
            LayoutMath(failures);
            HistoryPersistence(failures);
            SafeWrite(failures);
            return failures;
        }

        private static void Check(List<string> failures, bool condition,
                                  string name)
        {
            if (!condition) failures.Add(name);
        }

        private static void ToolbarSettings(List<string> f)
        {
            var s = new LiveSettings();
            Check(f, Math.Abs(s.CycleOpacity() - 0.75f) < 0.001f,
                "toolbar: opacity 100->75");
            Check(f, Math.Abs(s.CycleOpacity() - 0.50f) < 0.001f,
                "toolbar: opacity 75->50");
            Check(f, Math.Abs(s.CycleOpacity() - 0.35f) < 0.001f,
                "toolbar: opacity 50->35");
            Check(f, Math.Abs(s.CycleOpacity() - 1.0f) < 0.001f,
                "toolbar: opacity 35->100");
            s.Opacity = 0.9f;
            Check(f, Math.Abs(s.CycleOpacity() - 0.75f) < 0.001f,
                "toolbar: slider value joins opacity cycle");

            s.CrowdVolume = 0.6f;
            s.MusicVolume = 0.8f;
            Check(f, s.ToggleMute() && s.EffectiveCrowdVolume == 0f
                     && s.EffectiveMusicVolume == 0f,
                "toolbar: mute silences crowd+music");
            Check(f, !s.ToggleMute()
                     && Math.Abs(s.EffectiveCrowdVolume - 0.6f) < 0.001f
                     && Math.Abs(s.EffectiveMusicVolume - 0.8f) < 0.001f,
                "toolbar: unmute restores stored volumes");
        }

        private static BattleSnapshot Snap(LiveSide operating, bool inFight)
        {
            var snap = new BattleSnapshot
            {
                Round = 3,
                InFight = inFight,
                OperatingSide = operating,
            };
            snap.Athletes.Add(new AthleteSnapshot { Id = "a" });
            return snap;
        }

        private static void EnemyTurnMusic(List<string> f)
        {
            Check(f, Snap(LiveSide.Enemy, false).TurnHint == 2,
                "music: enemy operating -> hint 2");
            Check(f, Snap(LiveSide.Player, false).TurnHint == 1,
                "music: player operating -> hint 1");
            Check(f, Snap(LiveSide.Neutral, false).TurnHint == 0,
                "music: neutral operating -> hint 0");
            Check(f, MusicPhaseResolver.Resolve(
                        Snap(LiveSide.Enemy, false), 0, true)
                     == MusicPhase.Enemy,
                "music: enemy team phase -> Enemy track");
            Check(f, MusicPhaseResolver.Resolve(
                        Snap(LiveSide.Player, false), 0, true)
                     == MusicPhase.Player,
                "music: player team phase -> Player track");
            Check(f, MusicPhaseResolver.Resolve(
                        Snap(LiveSide.Neutral, false), 0, true)
                     == MusicPhase.Player,
                "music: unknown turn -> Player (no fabrication)");
            Check(f, MusicPhaseResolver.Resolve(
                        Snap(LiveSide.Enemy, true), 0, true)
                     == MusicPhase.Inner,
                "music: fight overrides enemy turn -> Inner");
            Check(f, MusicPhaseResolver.Resolve(
                        Snap(LiveSide.Player, false), 2, true)
                     == MusicPhase.Enemy,
                "music: explicit hint wins over snapshot");
        }

        private static void LayoutMath(List<string> f)
        {
            Check(f, LiveLayoutMath.EdgeFadeAlpha(1920f, 200f, 1920f) == 0f,
                "fade: 0 at right edge");
            Check(f, LiveLayoutMath.EdgeFadeAlpha(960f, 200f, 1920f) == 1f,
                "fade: 1 mid-screen");
            Check(f, LiveLayoutMath.EdgeFadeAlpha(-200f, 200f, 1920f) == 0f,
                "fade: 0 past left edge");
            float entering = LiveLayoutMath.EdgeFadeAlpha(1800f, 200f, 1920f);
            Check(f, entering > 0f && entering < 1f,
                "fade: partial while entering");
            float exiting = LiveLayoutMath.EdgeFadeAlpha(-100f, 200f, 1920f);
            Check(f, exiting > 0f && exiting < 1f,
                "fade: partial while exiting");
            Check(f, Math.Abs(LiveLayoutMath.FontScale(1080f) - 1f) < 0.001f,
                "font: 1080p scale 1");
            Check(f, Math.Abs(LiveLayoutMath.FontScale(720f) - 0.8f) < 0.001f,
                "font: small window clamps to 0.8");
            Check(f, Math.Abs(LiveLayoutMath.FontScale(2160f) - 1.4f) < 0.001f,
                "font: huge window clamps to 1.4");
            Check(f, Math.Abs(LiveLayoutMath.FontScale(0f) - 1f) < 0.001f,
                "font: unknown height scale 1");
        }

        private static void HistoryPersistence(List<string> f)
        {
            var history = new AntiRepeatHistory();
            history.Record("fam.a", "小明打得漂亮");
            history.Record("fam.b", "小明打得漂亮");
            history.Record("fam.a", "另一句弹幕");
            string json = LiveHistoryStore.Serialize(history);
            Check(f, json.IndexOf("小明", StringComparison.Ordinal) < 0
                     && json.IndexOf("弹幕", StringComparison.Ordinal) < 0,
                "history: persisted file contains no line text/names");
            Check(f, json.Contains("fam.a") && json.Contains("\"version\":1"),
                "history: families + version persisted");

            var restored = new AntiRepeatHistory();
            Check(f, LiveHistoryStore.TryDeserialize(json, restored),
                "history: round-trip parses");
            Check(f, Math.Abs(restored.FamilyFactor("fam.a")
                              - history.FamilyFactor("fam.a")) < 0.001f,
                "history: family counts survive round-trip");
            Check(f, Math.Abs(restored.RenderedFactor("小明打得漂亮")
                              - history.RenderedFactor("小明打得漂亮")) < 0.001f,
                "history: rendered hash counts survive round-trip");
            Check(f, restored.RenderedFactor("从未出现过") == 1f,
                "history: unseen line not down-weighted");

            var untouched = new AntiRepeatHistory();
            untouched.Record("keep.me", "x");
            Check(f, !LiveHistoryStore.TryDeserialize("not json", untouched)
                     && untouched.FamilyFactor("keep.me") < 1f,
                "history: corrupt input rejected, history untouched");
            Check(f, !LiveHistoryStore.TryDeserialize(
                        "{\"version\":99,\"families\":[],\"rendered\":[]}",
                        untouched),
                "history: newer version rejected");
            Check(f, !LiveHistoryStore.TryDeserialize(null, untouched),
                "history: null rejected");
            Check(f, !LiveHistoryStore.TryDeserialize(
                        "{\"version\":1,\"families\":[\"a\"],\"rendered\":[}",
                        untouched),
                "history: truncated array rejected");

            // Escaping round-trip for hostile family ids.
            var weird = new AntiRepeatHistory();
            weird.Record("a\"b\\c\nd", "line");
            var weirdBack = new AntiRepeatHistory();
            Check(f, LiveHistoryStore.TryDeserialize(
                        LiveHistoryStore.Serialize(weird), weirdBack)
                     && weirdBack.FamilyFactor("a\"b\\c\nd") < 1f,
                "history: escaped family ids round-trip");
        }

        private static void SafeWrite(List<string> f)
        {
            string root = Path.Combine(Path.GetTempPath(),
                "aio-live-selftest-" + Guid.NewGuid().ToString("N"));
            try
            {
                var safe = new SafeModFile(root);
                Check(f, safe.WriteTextAtomic(
                        "Data/Live/history.json", "{\"version\":1}"),
                    "safewrite: contained json write succeeds");
                Check(f, safe.ReadText("Data/Live/history.json")
                         == "{\"version\":1}",
                    "safewrite: written content reads back");
                Check(f, safe.WriteTextAtomic(
                        "Data/Live/history.json", "{\"version\":1,\"x\":2}"),
                    "safewrite: atomic replace over existing file");
                Check(f, !File.Exists(Path.Combine(root,
                        "Data", "Live", "history.json.tmp")),
                    "safewrite: no temp file left behind");
                Check(f, !safe.WriteTextAtomic("../escape.json", "x"),
                    "safewrite: .. escape rejected");
                Check(f, !safe.WriteTextAtomic("/abs.json", "x"),
                    "safewrite: absolute path rejected");
                Check(f, !safe.WriteTextAtomic("payload.dll", "x"),
                    "safewrite: dll extension rejected");
                Check(f, !safe.WriteTextAtomic("Data/Live/x.png", "x"),
                    "safewrite: png write rejected (json/txt only)");
                Check(f, !safe.WriteTextAtomic("Data/Live/big.json",
                        new string('x', SafeModFile.MaxWriteBytes + 1)),
                    "safewrite: oversized write rejected");

                // Full store round-trip through the filesystem door.
                var history = new AntiRepeatHistory();
                history.Record("fam.z", "hello");
                Check(f, LiveHistoryStore.Save(root, history),
                    "safewrite: history store saves");
                var loaded = new AntiRepeatHistory();
                Check(f, LiveHistoryStore.Load(root, loaded)
                         && loaded.FamilyFactor("fam.z") < 1f,
                    "safewrite: history store loads");
            }
            finally
            {
                try { if (Directory.Exists(root)) Directory.Delete(root, true); }
                catch (Exception) { /* temp cleanup best-effort */ }
            }
        }
    }
}

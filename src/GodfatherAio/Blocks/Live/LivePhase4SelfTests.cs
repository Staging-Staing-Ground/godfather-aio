using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Phase 4C pure-logic self-tests: WAV decoding, bounty baseline,
    /// post-match director, FX/crowd mapping, music phase/crossfade, and
    /// embedded content expansion counts/validity. No Unity/game APIs;
    /// runnable from a console harness over the pure Live sources.
    /// </summary>
    public static class LivePhase4SelfTests
    {
        public static List<string> RunAll()
        {
            var failures = new List<string>();
            WavPcm16Stereo(failures);
            WavPcm24AndFloat(failures);
            WavRejectsGarbage(failures);
            BountyBaseline(failures);
            FxAndCrowdMapping(failures);
            MusicPhaseAndCrossfade(failures);
            ContentExpansionCounts(failures);
            PostmatchPanelScript(failures);
            PostmatchConditions(failures);
            return failures;
        }

        private static void Check(List<string> failures, bool condition, string name)
        {
            if (!condition) failures.Add(name);
        }

        // ---- WAV ----

        private static byte[] MakeWav(int format, int channels, int rate,
                                      int bits, byte[] data)
        {
            var bytes = new List<byte>();
            void Tag(string t) { foreach (char c in t) bytes.Add((byte)c); }
            void U32(uint v)
            {
                bytes.Add((byte)v); bytes.Add((byte)(v >> 8));
                bytes.Add((byte)(v >> 16)); bytes.Add((byte)(v >> 24));
            }
            void U16(int v) { bytes.Add((byte)v); bytes.Add((byte)(v >> 8)); }
            Tag("RIFF"); U32((uint)(36 + data.Length)); Tag("WAVE");
            Tag("fmt "); U32(16); U16(format); U16(channels); U32((uint)rate);
            U32((uint)(rate * channels * bits / 8));
            U16(channels * bits / 8); U16(bits);
            Tag("data"); U32((uint)data.Length);
            bytes.AddRange(data);
            return bytes.ToArray();
        }

        private static void WavPcm16Stereo(List<string> f)
        {
            // Frames: (0, 16384), (-32768, 32767)
            byte[] data = { 0, 0, 0, 64, 0, 128, 255, 127 };
            DecodedAudio audio = WavDecoder.Decode(MakeWav(1, 2, 44100, 16, data));
            Check(f, audio != null && audio.Channels == 2
                     && audio.SampleRate == 44100 && audio.Frames == 2,
                  "wav: pcm16 stereo header");
            Check(f, audio != null
                     && Math.Abs(audio.Samples[0]) < 0.001f
                     && Math.Abs(audio.Samples[1] - 0.5f) < 0.001f
                     && Math.Abs(audio.Samples[2] + 1f) < 0.001f
                     && audio.Samples[3] > 0.999f,
                  "wav: pcm16 sample values");
        }

        private static void WavPcm24AndFloat(List<string> f)
        {
            byte[] pcm24 = { 0, 0, 64 }; // 0x400000 = +0.5
            DecodedAudio a = WavDecoder.Decode(MakeWav(1, 1, 22050, 24, pcm24));
            Check(f, a != null && Math.Abs(a.Samples[0] - 0.5f) < 0.001f,
                  "wav: pcm24 value");
            // float32 0.25 = 0x3E800000 little-endian
            byte[] flt = { 0, 0, 128, 62 };
            DecodedAudio b = WavDecoder.Decode(MakeWav(3, 1, 48000, 32, flt));
            Check(f, b != null && Math.Abs(b.Samples[0] - 0.25f) < 0.001f,
                  "wav: float32 value");
        }

        private static void WavRejectsGarbage(List<string> f)
        {
            Check(f, WavDecoder.Decode(null) == null, "wav: null rejected");
            Check(f, WavDecoder.Decode(new byte[10]) == null,
                  "wav: short rejected");
            byte[] ogg = new byte[64];
            ogg[0] = (byte)'O'; ogg[1] = (byte)'g';
            ogg[2] = (byte)'g'; ogg[3] = (byte)'S';
            Check(f, WavDecoder.Decode(ogg) == null,
                  "wav: ogg container rejected (documented)");
            Check(f, WavDecoder.Decode(MakeWav(6, 1, 44100, 8, new byte[4])) == null,
                  "wav: unsupported format rejected");
        }

        // ---- Bounty ----

        private static void BountyBaseline(List<string> f)
        {
            var tracker = new BountyTracker();
            Check(f, tracker.Observe("a", 300) == 0,
                  "bounty: first observation is baseline");
            Check(f, tracker.Observe("a", 300) == 0,
                  "bounty: no growth, no bounty");
            Check(f, tracker.Observe("a", 550) == 250,
                  "bounty: growth above baseline");
            Check(f, tracker.Observe("a", 280) == 0,
                  "bounty: baseline moves down, never negative");
            Check(f, tracker.Observe("a", 480) == 200,
                  "bounty: regrowth from lowered baseline");
            Check(f, tracker.Observe("b", 900) == 0,
                  "bounty: per-athlete baselines");
            Check(f, tracker.Observe(null, 900) == 0
                     && tracker.Observe("a", -1) == 0,
                  "bounty: invalid input safe");
        }

        // ---- FX / crowd mapping ----

        private static void FxAndCrowdMapping(List<string> f)
        {
            var settings = LiveSettings.Defaults();
            var multi3 = new LiveEvent(LiveEventKind.MultiKill, LiveSide.Player)
            { Count = 3 };
            Check(f, FxManifest.ClipIdForEvent(multi3, settings)
                     == "celebration_3",
                  "fx: triple kill celebration");
            var multi2 = new LiveEvent(LiveEventKind.MultiKill, LiveSide.Player)
            { Count = 2 };
            Check(f, FxManifest.ClipIdForEvent(multi2, settings) == "kill_2",
                  "fx: double kill clip");
            settings.KillFx = false;
            Check(f, FxManifest.ClipIdForEvent(multi3, settings) == null,
                  "fx: KillFx toggle gates multikill");
            settings.KillFx = true;
            settings.EventEffects = false;
            Check(f, FxManifest.ClipIdForEvent(
                      new LiveEvent(LiveEventKind.FirstBlood, LiveSide.Player),
                      settings) == null,
                  "fx: EventEffects parent gates all");
            settings.EventEffects = true;
            Check(f, FxManifest.CrowdCueForEvent(
                      new LiveEvent(LiveEventKind.Ace, LiveSide.Player))
                     == "cheer_big",
                  "crowd: ace big cheer");
            Check(f, FxManifest.CrowdCueForEvent(
                      new LiveEvent(LiveEventKind.Finish, LiveSide.Enemy))
                     == "sigh",
                  "crowd: defeat sigh");
            // Frame path formatting incl. step-2 sequences.
            FxClipDef aura = null;
            foreach (FxClipDef def in FxManifest.BuiltInClips())
                if (def.Id == FxManifest.AuraClipId) aura = def;
            Check(f, aura != null
                     && aura.FramePath(0).EndsWith("f_00001.png")
                     && aura.FramePath(1).EndsWith("f_00003.png")
                     && aura.Loop,
                  "fx: aura step-2 frame paths");
        }

        // ---- Music ----

        private static void MusicPhaseAndCrossfade(List<string> f)
        {
            var snap = new BattleSnapshot { Round = 3 };
            snap.Athletes.Add(new AthleteSnapshot { Id = "a" });
            Check(f, MusicPhaseResolver.Resolve(snap, 0, true)
                     == MusicPhase.Player,
                  "music: planning phase defaults Player");
            Check(f, MusicPhaseResolver.Resolve(snap, 2, true)
                     == MusicPhase.Enemy,
                  "music: turn hint Enemy");
            snap.InFight = true;
            Check(f, MusicPhaseResolver.Resolve(snap, 0, true)
                     == MusicPhase.Inner,
                  "music: fight phase Inner");
            snap.InFight = false;
            snap.Finished = true;
            Check(f, MusicPhaseResolver.Resolve(snap, 0, true)
                     == MusicPhase.None,
                  "music: finished stops");
            Check(f, MusicPhaseResolver.Resolve(null, 0, true)
                     == MusicPhase.Bp,
                  "music: pre-snapshot BP");
            float fadeOut, fadeIn;
            MusicPhaseResolver.CrossfadeGains(0f, out fadeOut, out fadeIn);
            Check(f, Math.Abs(fadeOut - 1f) < 0.001f && fadeIn < 0.001f,
                  "music: crossfade start");
            MusicPhaseResolver.CrossfadeGains(0.5f, out fadeOut, out fadeIn);
            Check(f, Math.Abs(fadeOut * fadeOut + fadeIn * fadeIn - 1f) < 0.001f,
                  "music: equal-power midpoint");
            MusicPhaseResolver.CrossfadeGains(1f, out fadeOut, out fadeIn);
            Check(f, fadeOut < 0.001f && Math.Abs(fadeIn - 1f) < 0.001f,
                  "music: crossfade end");
        }

        // ---- Content expansion ----

        private static void ContentExpansionCounts(List<string> f)
        {
            var bank = new ContentBank();
            LiveContentExpansion.MergeInto(bank);
            Check(f, bank.Categories.Count == 25,
                  "content: 25 categories present");
            bool eachAtLeast4 = true;
            foreach (KeyValuePair<string, List<LineTemplate>> kv in bank.Categories)
                if (kv.Value.Count < 4) eachAtLeast4 = false;
            Check(f, eachAtLeast4, "content: >=4 templates per category");
            Check(f, bank.Reactions.Count >= 22,
                  "content: >=22 moods");
            List<LivePersona> personas = LiveContentExpansion.Personas();
            List<DialogueRecord> dialogue = LiveContentExpansion.Dialogue();
            Check(f, personas.Count == 10, "content: 10 personas");
            int commentary = 0, mvp = 0, questions = 0, answers = 0,
                threads = 0, reactions = 0;
            var ids = new HashSet<string>();
            bool idsUnique = true, bilingual = true;
            foreach (DialogueRecord rec in dialogue)
            {
                if (!ids.Add(rec.Id)) idsUnique = false;
                if (string.IsNullOrEmpty(rec.Zh)
                    || string.IsNullOrEmpty(rec.En)) bilingual = false;
                switch (rec.Kind)
                {
                    case "commentary": commentary++; break;
                    case "mvp": mvp++; break;
                    case "interview_q": questions++; break;
                    case "interview_a": answers++; break;
                    case "thread": threads++; break;
                    case "reaction": reactions++; break;
                }
            }
            Check(f, idsUnique, "content: dialogue ids unique");
            Check(f, bilingual, "content: dialogue ZH+EN paired");
            Check(f, commentary >= 50 && mvp >= 30
                     && questions >= 20 && questions == answers
                     && threads >= 80 && reactions >= 30,
                  "content: dialogue section counts");
            Check(f, LiveContentExpansion.EmbeddedRecordCount >= 300,
                  "content: expansion adds >=300 records");
        }

        // ---- Post-match ----

        private static MatchSummary SampleSummary()
        {
            var summary = new MatchSummary
            {
                Winner = LiveSide.Player,
                PlayerKills = 24,
                EnemyKills = 19,
                PlayerTeamName = "星尘",
                EnemyTeamName = "夜幕",
                MvpName = "阿澈",
                MvpHero = "影刃",
            };
            summary.Athletes.Add(new AthleteSnapshot
            {
                Id = "p1", Side = LiveSide.Player, Name = "阿澈",
                Hero = "影刃", Kills = 11, Deaths = 0, Assists = 6,
                DamageShare = 0.44f, Bounty = 250, Alive = true,
            });
            summary.Athletes.Add(new AthleteSnapshot
            {
                Id = "p2", Side = LiveSide.Player, Name = "小满",
                Hero = "潮汐", Kills = 3, Deaths = 4, Assists = 14,
                DamageShare = 0.12f, Alive = true,
            });
            summary.Athletes.Add(new AthleteSnapshot
            {
                Id = "e1", Side = LiveSide.Enemy, Name = "寒鸦",
                Hero = "霜语", Kills = 8, Deaths = 6, Assists = 4,
                DamageShare = 0.33f, Alive = false,
            });
            return summary;
        }

        private static void PostmatchPanelScript(List<string> f)
        {
            var director = new PostmatchDirector(
                LiveContentExpansion.Personas(),
                LiveContentExpansion.Dialogue(), 42);
            List<PostmatchLine> script = director.BuildPanel(
                SampleSummary(), LiveSettings.Defaults(), "zh");
            Check(f, script.Count >= 12, "postmatch: script has substance");
            Check(f, script.Count > 0 && script[0].Kind == "header",
                  "postmatch: header first");
            bool hasCommentary = false, hasMvp = false,
                 hasInterview = false, hasThread = false;
            bool delaysMonotonic = true, noRawBraces = true;
            float last = -1f;
            foreach (PostmatchLine line in script)
            {
                if (line.Kind == "commentary") hasCommentary = true;
                if (line.Kind == "mvp") hasMvp = true;
                if (line.Kind == "interview") hasInterview = true;
                if (line.Kind == "thread") hasThread = true;
                if (line.RevealDelaySeconds < last) delaysMonotonic = false;
                last = line.RevealDelaySeconds;
                if (line.Text != null && line.Text.Contains("{"))
                    noRawBraces = false;
            }
            Check(f, hasCommentary && hasMvp && hasInterview && hasThread,
                  "postmatch: all sections present");
            Check(f, delaysMonotonic, "postmatch: reveal delays monotonic");
            Check(f, noRawBraces, "postmatch: no raw placeholders");

            // English script also renders cleanly.
            var directorEn = new PostmatchDirector(
                LiveContentExpansion.Personas(),
                LiveContentExpansion.Dialogue(), 7);
            List<PostmatchLine> scriptEn = directorEn.BuildPanel(
                SampleSummary(), LiveSettings.Defaults(), "en");
            bool enClean = scriptEn.Count >= 12;
            foreach (PostmatchLine line in scriptEn)
                if (line.Text != null && line.Text.Contains("{")) enClean = false;
            Check(f, enClean, "postmatch: EN script clean");

            // Toggles: commentary/interviews off leaves chat only.
            LiveSettings settings = LiveSettings.Defaults();
            settings.Commentary = false;
            settings.Interviews = false;
            var director2 = new PostmatchDirector(
                LiveContentExpansion.Personas(),
                LiveContentExpansion.Dialogue(), 42);
            List<PostmatchLine> chatOnly = director2.BuildPanel(
                SampleSummary(), settings, "zh");
            bool noCommentary = true;
            foreach (PostmatchLine line in chatOnly)
                if (line.Kind == "commentary" || line.Kind == "mvp"
                    || line.Kind == "interview") noCommentary = false;
            Check(f, noCommentary && chatOnly.Count > 1,
                  "postmatch: toggles honoured");
        }

        private static void PostmatchConditions(List<string> f)
        {
            MatchSummary s = SampleSummary();
            Check(f, PostmatchDirector.ConditionScore("win", s) > 0,
                  "condition: win matches");
            Check(f, PostmatchDirector.ConditionScore("lose", s) < 0,
                  "condition: lose rejected");
            Check(f, PostmatchDirector.ConditionScore("mvp_carry", s) >= 5,
                  "condition: mvp_carry specific");
            Check(f, PostmatchDirector.ConditionScore("damage40", s) > 0,
                  "condition: damage40 matches");
            Check(f, PostmatchDirector.ConditionScore("nonsense", s) < 0,
                  "condition: unknown code never matches");
            List<string> topics = PostmatchDirector.ActiveTopics(s);
            Check(f, topics.Contains("win") && topics.Contains("mvp")
                     && topics.Contains("damage"),
                  "condition: active topics");
        }
    }
}

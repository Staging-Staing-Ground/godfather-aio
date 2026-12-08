using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Console-free pure-logic checks for the Live skeleton. Call
    /// <see cref="RunAll"/> from a test harness or a debug mod option;
    /// returns the list of failure descriptions (empty = all passed).
    /// No Unity/game APIs, deterministic seeds throughout.
    /// </summary>
    public static class LiveSelfTests
    {
        public static List<string> RunAll()
        {
            List<string> failures = new List<string>();
            SettingsDefaults(failures);
            SettingsNormalize(failures);
            TrackerFirstBloodAndKill(failures);
            TrackerMultiKillCoalesce(failures);
            TrackerAceAndShutdown(failures);
            TrackerObjectiveSoonAndStack(failures);
            TrackerDamageShareTiers(failures);
            MomentumPushDecay(failures);
            TemplateRenderAndFallbacks(failures);
            AntiRepeatDownWeights(failures);
            DirectorBurstAndDrain(failures);
            LaneAllocatorReserves(failures);
            HighlightRailCaps(failures);
            SafeModFileRejectsEscapes(failures);
            return failures;
        }

        private static void Check(List<string> failures, bool condition, string name)
        {
            if (!condition) failures.Add(name);
        }

        private static void SettingsDefaults(List<string> f)
        {
            LiveSettings s = LiveSettings.Defaults();
            Check(f, s.Enabled && s.Danmaku && s.RivalFans && s.Headlines
                     && s.PostmatchChat && s.Commentary && s.Interviews
                     && s.EventEffects && s.KillFx && s.BountyAura
                     && s.CrowdAudio && s.MatchMusic,
                  "settings: every toggle defaults ON incl RivalFans");
            Check(f, s.Density == 4 && Math.Abs(s.Opacity - 1f) < 0.001f,
                  "settings: density 4, opacity 1");
            Check(f, s.RivalActive && s.KillFxActive, "settings: effective helpers on");
            s.Danmaku = false;
            Check(f, !s.RivalActive && s.RivalFans,
                  "settings: parent off silences child without rewriting it");
        }

        private static void SettingsNormalize(List<string> f)
        {
            LiveSettings s = new LiveSettings
            {
                Density = 3,
                Opacity = 5f,
                CrowdVolume = -1f,
                MusicVolume = float.NaN,
                Language = "ENGLISH",
            };
            s.Normalize();
            Check(f, s.Density == 4, "normalize: density snaps 3->4");
            Check(f, Math.Abs(s.Opacity - 1f) < 0.001f, "normalize: opacity clamps");
            Check(f, Math.Abs(s.CrowdVolume) < 0.001f, "normalize: crowd volume clamps");
            Check(f, Math.Abs(s.MusicVolume - 1f) < 0.001f, "normalize: NaN volume falls back");
            Check(f, s.Language == "en", "normalize: language canonicalised");
            Check(f, new LiveSettings().ResolveLanguage("ChineseSimplified") == "zh",
                  "language: auto follows game zh");
            Check(f, new LiveSettings().ResolveLanguage(null) == "zh",
                  "language: auto fallback is zh (primary)");
            Check(f, s.CycleDensity() == 8 && s.CycleDensity() == 2,
                  "density cycle 4->8->2");
        }

        private static AthleteSnapshot Athlete(string id, LiveSide side, int kills)
        {
            return new AthleteSnapshot
            {
                Id = id,
                Side = side,
                Name = id,
                Hero = "Hero" + id,
                Kills = kills,
                Alive = true,
            };
        }

        private static BattleSnapshot Snap(double t, params AthleteSnapshot[] athletes)
        {
            BattleSnapshot s = new BattleSnapshot
            {
                TimeSeconds = t,
                PlayerTeamName = "我们队",
                EnemyTeamName = "对面队",
            };
            s.Athletes.AddRange(athletes);
            int pk = 0, ek = 0;
            foreach (AthleteSnapshot a in athletes)
            {
                if (a.Side == LiveSide.Player) pk += a.Kills; else ek += a.Kills;
            }
            s.PlayerKills = pk;
            s.EnemyKills = ek;
            return s;
        }

        private static bool HasKind(List<LiveEvent> events, LiveEventKind kind)
        {
            foreach (LiveEvent e in events) if (e.Kind == kind) return true;
            return false;
        }

        private static void TrackerFirstBloodAndKill(List<string> f)
        {
            SnapshotDiffTracker tracker = new SnapshotDiffTracker();
            List<LiveEvent> events = new List<LiveEvent>();
            tracker.Poll(Snap(0, Athlete("p1", LiveSide.Player, 0),
                                 Athlete("e1", LiveSide.Enemy, 0)), events);
            Check(f, events.Count == 0, "tracker: first snapshot is baseline only");

            tracker.Poll(Snap(10, Athlete("p1", LiveSide.Player, 1),
                                  Athlete("e1", LiveSide.Enemy, 0)), events);
            Check(f, HasKind(events, LiveEventKind.FirstBlood),
                  "tracker: first kill is FirstBlood");
            Check(f, !HasKind(events, LiveEventKind.Kill),
                  "tracker: first blood not double-reported as Kill");

            events.Clear();
            tracker.Poll(Snap(20, Athlete("p1", LiveSide.Player, 1),
                                  Athlete("e1", LiveSide.Enemy, 1)), events);
            Check(f, HasKind(events, LiveEventKind.Kill)
                     && !HasKind(events, LiveEventKind.FirstBlood),
                  "tracker: second kill is plain Kill");
        }

        private static void TrackerMultiKillCoalesce(List<string> f)
        {
            SnapshotDiffTracker tracker = new SnapshotDiffTracker();
            List<LiveEvent> events = new List<LiveEvent>();
            tracker.Poll(Snap(0, Athlete("p1", LiveSide.Player, 1)), events);
            tracker.Poll(Snap(5, Athlete("p1", LiveSide.Player, 4)), events);
            int multi = 0, kill = 0, count = 0;
            foreach (LiveEvent e in events)
            {
                if (e.Kind == LiveEventKind.MultiKill) { multi++; count = e.Count; }
                if (e.Kind == LiveEventKind.Kill) kill++;
            }
            Check(f, multi == 1 && count == 3 && kill == 0,
                  "tracker: 3 kills in one window coalesce to MultiKill(3)");
        }

        private static void TrackerAceAndShutdown(List<string> f)
        {
            SnapshotDiffTracker tracker = new SnapshotDiffTracker();
            List<LiveEvent> events = new List<LiveEvent>();
            List<AthleteSnapshot> before = new List<AthleteSnapshot>();
            List<AthleteSnapshot> after = new List<AthleteSnapshot>();
            for (int i = 0; i < 5; i++)
            {
                before.Add(Athlete("e" + i, LiveSide.Enemy, 0));
                AthleteSnapshot dead = Athlete("e" + i, LiveSide.Enemy, 0);
                dead.Alive = false;
                if (i == 0) dead.Bounty = 0;
                after.Add(dead);
            }
            AthleteSnapshot starBefore = Athlete("e0", LiveSide.Enemy, 6);
            starBefore.Bounty = 350;
            starBefore.Streak = 6;
            before[0] = starBefore;
            AthleteSnapshot starAfter = Athlete("e0", LiveSide.Enemy, 6);
            starAfter.Alive = false;
            after[0] = starAfter;
            before.Add(Athlete("p1", LiveSide.Player, 2));
            after.Add(Athlete("p1", LiveSide.Player, 3));

            tracker.Poll(Snap(0, before.ToArray()), events);
            tracker.Poll(Snap(8, after.ToArray()), events);
            Check(f, HasKind(events, LiveEventKind.Ace), "tracker: team wipe is Ace");
            Check(f, HasKind(events, LiveEventKind.Shutdown),
                  "tracker: high-bounty death is Shutdown");
        }

        private static void TrackerObjectiveSoonAndStack(List<string> f)
        {
            SnapshotDiffTracker tracker = new SnapshotDiffTracker();
            List<LiveEvent> events = new List<LiveEvent>();
            BattleSnapshot s0 = Snap(0, Athlete("p1", LiveSide.Player, 0));
            s0.PlayerDragonStacks = 0;
            s0.DragonSoonIn = 60f;
            tracker.Poll(s0, events);

            BattleSnapshot s1 = Snap(40, Athlete("p1", LiveSide.Player, 0));
            s1.PlayerDragonStacks = 0;
            s1.DragonSoonIn = 15f;
            tracker.Poll(s1, events);
            Check(f, HasKind(events, LiveEventKind.ObjectiveSoon),
                  "tracker: dragon soon fires inside window");

            events.Clear();
            BattleSnapshot s2 = Snap(45, Athlete("p1", LiveSide.Player, 0));
            s2.PlayerDragonStacks = 0;
            s2.DragonSoonIn = 10f;
            tracker.Poll(s2, events);
            Check(f, !HasKind(events, LiveEventKind.ObjectiveSoon),
                  "tracker: objective soon does not repeat");

            BattleSnapshot s3 = Snap(60, Athlete("p1", LiveSide.Player, 0));
            s3.PlayerDragonStacks = 1;
            tracker.Poll(s3, events);
            Check(f, HasKind(events, LiveEventKind.Dragon),
                  "tracker: first dragon take");
            events.Clear();
            BattleSnapshot s4 = Snap(300, Athlete("p1", LiveSide.Player, 0));
            s4.PlayerDragonStacks = 2;
            tracker.Poll(s4, events);
            Check(f, HasKind(events, LiveEventKind.DragonStack),
                  "tracker: second dragon is stack event");
        }

        private static void TrackerDamageShareTiers(List<string> f)
        {
            SnapshotDiffTracker tracker = new SnapshotDiffTracker();
            List<LiveEvent> events = new List<LiveEvent>();
            AthleteSnapshot a0 = Athlete("p1", LiveSide.Player, 3);
            a0.DamageShare = 0.20f;
            tracker.Poll(Snap(0, a0), events);
            AthleteSnapshot a1 = Athlete("p1", LiveSide.Player, 5);
            a1.DamageShare = 0.45f;
            tracker.Poll(Snap(60, a1), events);
            int tier = 0;
            foreach (LiveEvent e in events)
                if (e.Kind == LiveEventKind.DamageShare) tier = e.Tier;
            Check(f, tier == 40, "tracker: 45% share fires damage40 once");
            events.Clear();
            AthleteSnapshot a2 = Athlete("p1", LiveSide.Player, 6);
            a2.DamageShare = 0.46f;
            tracker.Poll(Snap(90, a2), events);
            Check(f, !HasKind(events, LiveEventKind.DamageShare),
                  "tracker: same tier does not refire");
        }

        private static void MomentumPushDecay(List<string> f)
        {
            RivalMomentum m = new RivalMomentum();
            LiveEvent ace = new LiveEvent(LiveEventKind.Ace, LiveSide.Player)
            {
                TimeSeconds = 100,
            };
            m.Apply(ace);
            double afterAce = m.Value;
            Check(f, afterAce > 0.3 && afterAce <= 1.0, "momentum: ace pushes player side");
            m.Tick(100 + RivalMomentum.DecayTauSeconds);
            Check(f, m.Value < afterAce * 0.45 && m.Value > 0,
                  "momentum: decays toward 0 with tau");
            LiveEvent enemyKill = new LiveEvent(LiveEventKind.Kill, LiveSide.Enemy)
            {
                TimeSeconds = 200,
            };
            double before = m.Value;
            m.Apply(enemyKill);
            Check(f, m.Value < before, "momentum: enemy kill pulls back");
            Check(f, m.PlayerAmbientWeight >= 0.12 && m.PlayerAmbientWeight <= 0.88,
                  "momentum: ambient weight capped");
        }

        private static ContentBank TinyBank()
        {
            ContentBank bank = new ContentBank();
            bank.Categories["kill"] = new List<LineTemplate>
            {
                new LineTemplate
                {
                    Id = "aio.live.kill.t1",
                    Family = "kill:test",
                    Zh = "{name}这波{verb}得漂亮，{team}起势了",
                    En = "{name} played that beautifully, {team} surging",
                    Slots =
                    {
                        {
                            "verb",
                            new SlotPool
                            {
                                Zh = { "打" },
                                En = { "played" },
                            }
                        },
                    },
                },
            };
            return bank;
        }

        private static void TemplateRenderAndFallbacks(List<string> f)
        {
            TemplateEngine engine = new TemplateEngine(TinyBank(), new AntiRepeatHistory(), 42);
            Dictionary<string, string> vars = new Dictionary<string, string>
            {
                { "name", "小明" },
                { "team", "红队" },
            };
            string zh = engine.PickAndRender(engine.Bank.Category("kill"), "zh", vars);
            Check(f, zh != null && zh.Contains("小明") && zh.Contains("打得漂亮")
                     && !zh.Contains("{"),
                  "template: zh render with slot + vars");
            string en = engine.PickAndRender(engine.Bank.Category("kill"), "en", vars);
            Check(f, en != null && en.Contains("played that beautifully"),
                  "template: en render");
            string fallback = engine.PickAndRender(
                engine.Bank.Category("kill"), "zh", new Dictionary<string, string>());
            Check(f, fallback != null && fallback.Contains("这位选手")
                     && fallback.Contains("这边"),
                  "template: unknown name/team fall back to localised labels");

            LineTemplate bad = new LineTemplate
            {
                Id = "bad", Family = "bad", Zh = "x{notallowed}y", En = "x{notallowed}y",
            };
            string renderedBad = engine.Render(bad, "zh", null);
            Check(f, renderedBad == "xy", "template: unknown placeholder never leaks raw");
        }

        private static void AntiRepeatDownWeights(List<string> f)
        {
            AntiRepeatHistory history = new AntiRepeatHistory();
            Check(f, Math.Abs(history.FamilyFactor("a") - 1f) < 0.001f,
                  "history: unseen family full weight");
            history.Record("a", "line1");
            Check(f, history.FamilyFactor("a") < 0.4f,
                  "history: seen family down-weighted");
            Check(f, Math.Abs(history.FamilyFactor("b") - 1f) < 0.001f,
                  "history: other families unaffected");
        }

        private static void DirectorBurstAndDrain(List<string> f)
        {
            ContentBank bank = TinyBank();
            bank.Categories["ace"] = new List<LineTemplate>
            {
                new LineTemplate
                {
                    Id = "aio.live.ace.t1", Family = "ace:test",
                    Zh = "团灭！{team}打穿了", En = "ACE! {team} blew it open",
                },
            };
            bank.Headlines["ace"] = new List<LineTemplate>
            {
                new LineTemplate
                {
                    Id = "aio.live.headline.ace.t1", Family = "headline:ace",
                    Zh = "团灭——{team}势不可挡", En = "ACE — {team} unstoppable",
                },
            };
            TemplateEngine engine = new TemplateEngine(bank, new AntiRepeatHistory(), 7);
            DanmakuDirector director = new DanmakuDirector(
                LiveSettings.Defaults(), engine, new RivalMomentum());
            LiveEvent ace = new LiveEvent(LiveEventKind.Ace, LiveSide.Player)
            {
                TimeSeconds = 50,
                Team = "红队",
            };
            director.OnEvent(ace, "zh");
            Check(f, director.QueuedCount >= 3, "director: headline event bursts");
            Check(f, director.Highlights.For(LiveSide.Player).Count
                     + director.Highlights.For(LiveSide.Enemy).Count == 1,
                  "director: ace pins exactly one highlight (either rail)");
            List<ChatMessage> due = director.DrainDue(50, 100);
            Check(f, due.Count >= 1 && due[0].Priority == LivePriority.Headline,
                  "director: first message due immediately, headline first");
            List<ChatMessage> later = director.DrainDue(60, 100);
            Check(f, due.Count + later.Count >= 3, "director: staggered rest drains later");
        }

        private static void LaneAllocatorReserves(List<string> f)
        {
            LaneAllocator lanes = new LaneAllocator(4, new Random(1));
            int first = lanes.TryReserve(0, 0.3f, 0.16f, false);
            Check(f, first >= 0, "lanes: first reservation succeeds");
            // Fill every lane at t=0 with wide messages.
            int reserved = 1;
            for (int i = 0; i < 6; i++)
                if (lanes.TryReserve(0, 0.3f, 0.16f, false) >= 0) reserved++;
            Check(f, reserved <= 4, "lanes: never over-allocates lanes");
            int afterClear = lanes.TryReserve(100, 0.3f, 0.16f, false);
            Check(f, afterClear >= 0, "lanes: free again after tail clears");
            Check(f, lanes.LaneCenterY(0) < LaneAllocator.UsableHeightFraction,
                  "lanes: stay in top 52% (card area reserved)");
        }

        private static void HighlightRailCaps(List<string> f)
        {
            HighlightRail rail = new HighlightRail();
            for (int i = 0; i < 5; i++)
            {
                rail.Pin(new ChatMessage
                {
                    Text = "m" + i,
                    Side = LiveSide.Player,
                    Priority = LivePriority.Headline,
                    DueTime = i,
                });
            }
            Check(f, rail.For(LiveSide.Player).Count == HighlightRail.MaxPerSide,
                  "highlights: capped at 2 per side");
            rail.Clear();
            Check(f, rail.For(LiveSide.Player).Count == 0, "highlights: clear works");
        }

        private static void SafeModFileRejectsEscapes(List<string> f)
        {
            SafeModFile safe = new SafeModFile(
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), "godfather-aio-test-mod"));
            Check(f, safe.Resolve("data/live/content.zh-en.json") != null,
                  "safefile: normal relative json allowed");
            Check(f, safe.Resolve("../secret.json") == null, "safefile: .. rejected");
            Check(f, safe.Resolve("a/../../secret.json") == null,
                  "safefile: nested .. rejected");
            Check(f, safe.Resolve("/etc/passwd.json") == null, "safefile: absolute rejected");
            Check(f, safe.Resolve("C:\\windows\\evil.json") == null,
                  "safefile: drive path rejected");
            Check(f, safe.Resolve("https://example.com/x.json") == null,
                  "safefile: URI rejected");
            Check(f, safe.Resolve("payload.exe") == null, "safefile: exe extension rejected");
            Check(f, safe.Resolve("payload.dll") == null, "safefile: dll extension rejected");
            string uri = safe.TryGetFileUri("audio/cheer.wav");
            Check(f, uri != null && uri.StartsWith("file://", StringComparison.Ordinal),
                  "safefile: file uri only from validated path");
            Check(f, safe.TryGetFileUri("../cheer.wav") == null,
                  "safefile: no uri for escapes");
        }
    }
}

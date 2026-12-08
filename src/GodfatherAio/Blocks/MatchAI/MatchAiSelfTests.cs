using System;
using System.Collections.Generic;
using UnityEngine;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>Pure-logic self-tests: no game state touched. Run at
    /// OnModInit like HeroesBlock.RunSelfTests.</summary>
    internal static class MatchAiSelfTests
    {
        private static bool Check(bool cond, string name)
        {
            if (!cond)
                Debug.LogWarning("[GodfatherAIO][MatchAI] Self-test failed: " + name);
            return cond;
        }

        public static bool Run()
        {
            try
            {
                return DraftTests() && ItemTests() && CardTests() &&
                       MapTests() && CompatTests() && AdapterTests();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI] Self-tests threw: " +
                                 ex.Message);
                return false;
            }
        }

        private static DraftCandidate Hero(string key, string role,
                                           int mastery, int enemyMastery)
        {
            var c = new DraftCandidate
            {
                HeroKey = key, Slug = key.ToLowerInvariant(),
                BestMastery = mastery, EnemyBestMastery = enemyMastery,
            };
            c.Roles.Add(role);
            return c;
        }

        private static bool DraftTests()
        {
            DraftProfile p = AiProfiles.Ordinary.Draft;

            // Disabled / unimplemented heroes are never drafted.
            var disabled = Hero("AIO_HERO_AHRI", "mid", 7, 7);
            disabled.Enabled = false;
            var legal = Hero("HERO001", "mid", 1, 0);
            var pickCtx = new DraftContext { Action = DraftActionKind.Pick };
            DraftDecision d = DraftAi.Decide(
                new List<DraftCandidate> { disabled, legal }, pickCtx, p);
            if (!Check(d != null && d.Choice == legal, "draft disabled exclusion"))
                return false;

            // Ban targets enemy mastery + OP, not our mastery.
            var threat = Hero("HERO002", "mid", 0, 7);
            threat.OpTier = 4;
            var harmless = Hero("HERO003", "mid", 7, 0);
            var banCtx = new DraftContext { Action = DraftActionKind.Ban };
            d = DraftAi.Decide(new List<DraftCandidate> { harmless, threat },
                               banCtx, p);
            if (!Check(d.Choice == threat, "ban enemy mastery/OP")) return false;

            // Role need beats a duplicate-role hero of equal mastery.
            var dup = Hero("HERO004", "mid", 3, 0);
            var need = Hero("HERO005", "jug", 3, 0);
            pickCtx.OurFilledRoles.Add("mid");
            d = DraftAi.Decide(new List<DraftCandidate> { dup, need },
                               pickCtx, p);
            if (!Check(d.Choice == need, "pick role need")) return false;

            // Counter relation breaks a mastery tie.
            var counter = Hero("HERO006", "top", 2, 0);
            counter.RelationTo["ENEMY1"] = DraftRelation.CounterStrong;
            var plain = Hero("HERO007", "top", 2, 0);
            var ctx2 = new DraftContext { Action = DraftActionKind.Pick };
            ctx2.EnemyPicks.Add("ENEMY1");
            d = DraftAi.Decide(new List<DraftCandidate> { plain, counter },
                               ctx2, p);
            if (!Check(d.Choice == counter, "pick counter")) return false;

            // Nothing legal -> null, not a crash.
            d = DraftAi.Decide(new List<DraftCandidate> { disabled },
                               pickCtx, p);
            return Check(d == null, "draft no legal candidate");
        }

        private static bool ItemTests()
        {
            ItemProfile p = AiProfiles.Ordinary.Items;
            var ctx = new ItemContext
            {
                HeroSlug = "janna", Role = "sup", Gold = 2000,
                OrdinarySlotsUsed = 0, MapRound = 5,
            };
            var support = new ItemCandidate
            {
                ItemId = "aio.item.locket", Slug = "locket", Price = 1600,
                Category = "support", Hp = 300, Presence = 25,
                SupportActive = true,
            };
            support.Tags.Add("support-active");
            var pricey = new ItemCandidate
            {
                ItemId = "aio.item.pricey", Slug = "pricey", Price = 5000,
                Category = "warrior", Attack = 200,
            };
            ItemDecision d = ItemAi.Decide(
                new List<ItemCandidate> { pricey, support }, ctx, p);
            if (!Check(d.Choice == support, "item affordability/support"))
                return false;

            // Last-slot lock: Guardian-Angel-style item illegal in slot 1,
            // legal in slot 3.
            var ga = new ItemCandidate
            {
                ItemId = "aio.item.guardian_angel", Slug = "ga", Price = 1800,
                Category = "defense", SlotRule = ItemSlotRule.Last, Hp = 400,
            };
            string why;
            if (!Check(!ItemAi.IsLegal(ga, ctx, out why), "last-slot lock early"))
                return false;
            ctx.OrdinarySlotsUsed = 2;
            if (!Check(ItemAi.IsLegal(ga, ctx, out why), "last-slot lock slot3"))
                return false;

            // Exclusive owner mismatch is illegal; owner match is legal
            // even with ordinary slots full.
            var excl = new ItemCandidate
            {
                ItemId = "aio.exclusive.janna", Slug = "janna_excl",
                Price = 1800, Category = "special",
                SlotRule = ItemSlotRule.Exclusive, OwnerHeroSlug = "janna",
            };
            ctx.OrdinarySlotsUsed = 3;
            if (!Check(ItemAi.IsLegal(excl, ctx, out why), "exclusive owner"))
                return false;
            ctx.HeroSlug = "ahri";
            if (!Check(!ItemAi.IsLegal(excl, ctx, out why), "exclusive mismatch"))
                return false;

            // Support-active timing thresholds.
            if (!Check(ItemAi.ShouldFireSupportActive("shield", 0.30, 3, 1.0, p),
                       "shield active low HP")) return false;
            if (!Check(!ItemAi.ShouldFireSupportActive("shield", 0.90, 3, 1.0, p),
                       "shield active hold")) return false;
            return Check(ItemAi.ShouldFireSupportActive("engage", 0.9, 4, 1.10, p),
                         "engage active");
        }

        private static bool CardTests()
        {
            CardProfile p = AiProfiles.Ordinary.Cards;
            var cheap = new CardCandidate
            {
                CardId = "c1", Cost = 1, ExpectedDamage = 300,
            };
            cheap.ComboTags.Add("setup");
            var finisher = new CardCandidate
            {
                CardId = "c2", Cost = 2, ExpectedDamage = 200,
                KillProbability = 0.8,
            };
            finisher.ComboTags.Add("setup");
            var dud = new CardCandidate
            {
                CardId = "c3", Cost = 3, ExpectedDamage = 10,
            };
            var ctx = new CardContext { Energy = 3, StateVersion = 7 };
            CardPlan plan = CardAi.Plan(
                new List<CardCandidate> { dud, finisher, cheap }, ctx, p);
            if (!Check(!plan.EndTurn && plan.Cards.Count == 2 &&
                       plan.TotalCost <= 3, "card plan combo within energy"))
                return false;

            // Revalidation: same version ok, bumped version invalid.
            if (!Check(CardAi.Revalidate(plan, 0, ctx), "revalidate same state"))
                return false;
            ctx.StateVersion = 8;
            if (!Check(!CardAi.Revalidate(plan, 0, ctx), "revalidate stale plan"))
                return false;

            // Nothing worth playing -> end turn.
            var ctx2 = new CardContext { Energy = 3, StateVersion = 1 };
            CardPlan pass = CardAi.Plan(
                new List<CardCandidate> { dud }, ctx2, p);
            return Check(pass.EndTurn, "card plan end turn");
        }

        private static bool MapTests()
        {
            MapProfile p = AiProfiles.Ordinary.Map;
            var ctx = new MapContext { TeamPowerRatio = 1.20 };
            var dragon = new MapAction
            {
                Id = "dragon", Kind = MapActionKind.Objective,
                WinProbability = 0.75, ObjectiveValue = 80, TravelCells = 2,
            };
            var idle = new MapAction { Id = "hold", Kind = MapActionKind.Hold };
            MapDecision d = MapAi.Decide(
                new List<MapAction> { idle, dragon }, ctx, p);
            if (!Check(d.Choice == dragon, "map objective when ahead"))
                return false;

            // Behind + low win chance: don't contest.
            ctx.TeamPowerRatio = 0.80;
            dragon.WinProbability = 0.25;
            dragon.DeathRisk = 0.5;
            d = MapAi.Decide(new List<MapAction> { idle, dragon }, ctx, p);
            if (!Check(d.Choice == idle, "map decline losing objective"))
                return false;

            // Evelynn belief: miss zeroes + renormalises, hit collapses,
            // diffusion spreads again.
            var belief = new EvelynnBelief(new[] { "j1", "j2", "j3", "j4" });
            belief.OnReconMiss("j1");
            if (!Check(belief.Probability("j1") == 0.0 &&
                       Math.Abs(belief.Probability("j2") - 1.0 / 3.0) < 1e-9,
                       "belief miss renormalise")) return false;
            belief.OnReconHit("j3");
            if (!Check(belief.MostLikelyCell() == "j3" &&
                       belief.Probability("j3") == 1.0, "belief hit collapse"))
                return false;
            belief.Tick(0.5);
            if (!Check(belief.Probability("j3") < 1.0 &&
                       belief.Probability("j3") > 0.25, "belief diffusion"))
                return false;

            // Ambush belief prices a jungle move below holding.
            var ctx2 = new MapContext
            {
                TeamPowerRatio = 1.0, EvelynnInMatch = true,
            };
            var risky = new MapAction
            {
                Id = "invade", Kind = MapActionKind.Move,
                TravelCells = 1, ExpectedGold = 100, AmbushBelief = 0.9,
            };
            d = MapAi.Decide(new List<MapAction> { idle, risky }, ctx2, p);
            return Check(d.Choice == idle, "map ambush risk priced");
        }

        private static bool CompatTests()
        {
            if (!Check(CompatFixes.Classify(true, false, false, false) ==
                       DamageClass.Attack, "classify attack")) return false;
            if (!Check(CompatFixes.Classify(false, true, false, false) ==
                       DamageClass.Ability, "classify ability")) return false;
            if (!Check(CompatFixes.Classify(true, false, false, true) ==
                       DamageClass.Indirect, "classify knock-on indirect"))
                return false;
            if (!Check(!CompatFixes.CanCrit("aio.ability.viego.r",
                                            DamageClass.Ability),
                       "viego R never crits")) return false;
            if (!Check(CompatFixes.CanCrit("aio.ability.yone.q",
                                           DamageClass.Ability),
                       "yone Q crit exception")) return false;
            return Check(CompatFixes.TriggersOnHit("aio.ability.kindred.q",
                                                   DamageClass.Ability),
                         "kindred Q on-hit exception");
        }

        private static bool AdapterTests()
        {
            // Phase 7B: experiment toggle key is the documented one and
            // registered default-OFF in MatchAiOptions.Register (cannot
            // assert current value here: Li may have enabled it).
            if (!Check(MatchAiOptions.AgentSwapExperiment ==
                       "Content.MatchAI.AgentSwapExperiment",
                       "agentswap toggle key"))
                return false;
            if (!Check(Math.Abs(MatchAiAdapters.WinProbability(1.0) - 0.5) < 1e-9,
                       "win probability even"))
                return false;
            if (!Check(MatchAiAdapters.WinProbability(1.5) >
                       MatchAiAdapters.WinProbability(0.7),
                       "win probability monotonic"))
                return false;
            if (!Check(MatchAiAdapters.RoleName(
                           GameMain.UnitSystem.HeroRoleFlags.Mid) == "mid",
                       "role name mapping"))
                return false;
            var items = MatchAiAdapters.ItemCandidates();
            if (!Check(items.Count == 93, "adapter item candidates 93"))
                return false;
            bool guardianLast = false, supportActive = false;
            foreach (ItemCandidate c in items)
            {
                if (c.Slug == "guardian_angel")
                    guardianLast = c.SlotRule == ItemSlotRule.Last;
                if (c.SupportActive) supportActive = true;
                if (!Check(c.Category != null && c.Price > 0,
                           "adapter item fields " + c.Slug))
                    return false;
            }
            if (!Check(guardianLast, "guardian angel last-slot in adapter"))
                return false;
            return Check(supportActive, "support actives tagged in adapter");
        }
    }
}

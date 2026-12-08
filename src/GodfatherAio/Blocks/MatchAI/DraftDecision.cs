using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    internal enum DraftActionKind { Ban, Pick }

    /// <summary>Relation of a candidate hero to an already-drafted hero.
    /// Mirrors the game's HeroBPRelationTypes vocabulary (restraint /
    /// synergy / rejection tiers) without depending on its enum values.</summary>
    internal enum DraftRelation
    {
        None, CounterWeak, Counter, CounterStrong,
        SynergyWeak, Synergy, SynergyStrong, Rejection
    }

    internal sealed class DraftCandidate
    {
        public string HeroKey;
        public string Slug;
        public bool Enabled = true;      // toggle state (disabled = never drafted)
        public bool Implemented = true;  // unimplemented = never drafted
        public bool Available = true;    // not banned/picked already
        public HashSet<string> Roles = new HashSet<string>(); // top/jug/mid/adc/sup
        public int BestMastery;          // best athlete on the deciding team
        public int SecondMastery;
        public int EnemyBestMastery;     // best athlete on the opposing team
        public int EnemySecondMastery;
        public int OpTier;               // version/meta strength tier
        public bool IsCoreHero;          // signature hero of an athlete
        public int PickedCountThisSeries;
        public Dictionary<string, DraftRelation> RelationTo =
            new Dictionary<string, DraftRelation>(); // keyed by drafted hero key
    }

    internal sealed class DraftContext
    {
        public DraftActionKind Action;
        public List<string> OurPicks = new List<string>();
        public List<string> EnemyPicks = new List<string>();
        public HashSet<string> OurFilledRoles = new HashSet<string>();
        public bool Hell;
    }

    internal sealed class DraftDecision
    {
        public DraftCandidate Choice;
        public double Score;
        public List<string> Reasons = new List<string>();
    }

    /// <summary>
    /// Pure draft scoring model. This is the decision layer we own; how it
    /// is *applied* in game depends on the API boundary (see
    /// docs/matchai-traits-objectives.md): officially we can only retune
    /// BanPickAISettingObject weights and filter pools at registration;
    /// substituting AgentAI.Co_Action decisions needs Compat/Harmony.
    /// </summary>
    internal static class DraftAi
    {
        private static double RelationFactor(DraftRelation r)
        {
            switch (r)
            {
                case DraftRelation.CounterWeak:
                case DraftRelation.SynergyWeak: return 0.6;
                case DraftRelation.Counter:
                case DraftRelation.Synergy: return 0.8;
                case DraftRelation.CounterStrong:
                case DraftRelation.SynergyStrong: return 1.0;
                default: return 0.0;
            }
        }

        private static bool IsCounter(DraftRelation r)
        {
            return r == DraftRelation.CounterWeak ||
                   r == DraftRelation.Counter ||
                   r == DraftRelation.CounterStrong;
        }

        private static bool IsSynergy(DraftRelation r)
        {
            return r == DraftRelation.SynergyWeak ||
                   r == DraftRelation.Synergy ||
                   r == DraftRelation.SynergyStrong;
        }

        public static double Score(DraftCandidate c, DraftContext ctx,
                                   DraftProfile p, List<string> reasons)
        {
            if (c == null || !c.Enabled || !c.Implemented || !c.Available)
                return double.NegativeInfinity;

            double score = 0.0;
            if (ctx.Action == DraftActionKind.Ban)
            {
                score += p.BanBaseWeight;
                score += c.EnemyBestMastery * p.BanMasteryWeight;
                score += c.EnemySecondMastery * p.BanSecondMasteryWeight;
                if (c.OpTier > p.BanOpThreshold)
                    score += (c.OpTier - p.BanOpThreshold) * p.BanOpWeight;
                foreach (string ours in ctx.OurPicks)
                {
                    DraftRelation r;
                    if (c.RelationTo.TryGetValue(ours, out r) && IsCounter(r))
                    {
                        score += RelationFactor(r) * p.BanCounterWeight;
                        if (reasons != null) reasons.Add("counters " + ours);
                    }
                }
                foreach (string theirs in ctx.EnemyPicks)
                {
                    DraftRelation r;
                    if (c.RelationTo.TryGetValue(theirs, out r) && IsSynergy(r))
                    {
                        score += RelationFactor(r) * p.BanSynergyWeight;
                        if (reasons != null) reasons.Add("synergy-denial " + theirs);
                    }
                }
                if (c.IsCoreHero)
                {
                    score += p.CoreHeroWeight;
                    if (reasons != null) reasons.Add("enemy core hero");
                }
            }
            else
            {
                score += p.PickBaseWeight;
                score += c.BestMastery * p.PickMasteryWeight;
                score += c.SecondMastery * p.PickSecondMasteryWeight;
                if (c.OpTier > p.PickOpThreshold)
                    score += (c.OpTier - p.PickOpThreshold) * p.PickOpWeight;
                if (c.IsCoreHero) score += p.CoreHeroWeight;

                bool fillsNeed = false, duplicates = false;
                foreach (string role in c.Roles)
                {
                    if (ctx.OurFilledRoles.Contains(role)) duplicates = true;
                    else fillsNeed = true;
                }
                if (fillsNeed)
                {
                    score += p.PickRoleNeedWeight;
                    if (reasons != null) reasons.Add("fills role need");
                }
                else if (duplicates)
                {
                    score -= p.PickRoleDuplicatePenalty;
                    if (reasons != null) reasons.Add("role duplicate");
                }
                if (c.Roles.Count > 1)
                    score += (c.Roles.Count - 1) * p.FlexWeight;

                foreach (string theirs in ctx.EnemyPicks)
                {
                    DraftRelation r;
                    if (c.RelationTo.TryGetValue(theirs, out r) && IsCounter(r))
                    {
                        score += RelationFactor(r) * p.PickCounterWeight;
                        if (reasons != null) reasons.Add("counters " + theirs);
                    }
                }
                foreach (string ours in ctx.OurPicks)
                {
                    DraftRelation r;
                    if (!c.RelationTo.TryGetValue(ours, out r)) continue;
                    if (IsSynergy(r))
                    {
                        score += RelationFactor(r) * p.PickSynergyWeight;
                        if (reasons != null) reasons.Add("synergy " + ours);
                    }
                    else if (r == DraftRelation.Rejection)
                    {
                        score -= p.PickRejectionPenalty;
                        if (reasons != null) reasons.Add("rejection " + ours);
                    }
                }
            }

            // Series decay: repeated picks/bans get less attractive.
            if (c.PickedCountThisSeries > 0)
                score *= Math.Pow(p.PickedCountDecay, c.PickedCountThisSeries);
            return score;
        }

        /// <summary>Deterministic argmax; ties break by hero key so tests
        /// and replays are stable. Returns null when nothing is legal.</summary>
        public static DraftDecision Decide(IList<DraftCandidate> candidates,
                                           DraftContext ctx, DraftProfile p)
        {
            DraftDecision best = null;
            foreach (DraftCandidate c in candidates)
            {
                var reasons = new List<string>();
                double s = Score(c, ctx, p, reasons);
                if (double.IsNegativeInfinity(s)) continue;
                if (best == null || s > best.Score + 1e-9 ||
                    (Math.Abs(s - best.Score) <= 1e-9 &&
                     string.CompareOrdinal(c.HeroKey, best.Choice.HeroKey) < 0))
                {
                    best = new DraftDecision
                    {
                        Choice = c, Score = s, Reasons = reasons
                    };
                }
            }
            return best;
        }
    }
}

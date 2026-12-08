using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    internal sealed class CardCandidate
    {
        public string CardId;
        public int Cost;
        public bool Usable = true;        // legal targets exist right now
        public bool IsSupportActive;
        public bool IsDerived;
        public double ExpectedDamage;
        public double ExpectedHeal;
        public double ExpectedShield;
        public double KillProbability;    // 0..1
        public double ObjectiveValue;     // tower/dragon/baron pressure
        public int DrawCount;
        public double SetupValue;         // buffs/debuffs, future payoff
        public HashSet<string> ComboTags = new HashSet<string>();
    }

    internal sealed class CardContext
    {
        public int Energy;
        public int StateVersion;          // bump on any board change
        public double TeamPowerRatio = 1.0;
    }

    internal sealed class CardPlan
    {
        public List<CardCandidate> Cards = new List<CardCandidate>();
        public int TotalCost;
        public double Score;
        public int PlannedAtStateVersion;
        public bool EndTurn;
    }

    /// <summary>
    /// Bounded beam-search card planner. Pure logic: the game's own
    /// CardAI (AIHelper/AIPlanSearchHelper) does plan search internally
    /// and exposes no mod substitution point, so officially this model
    /// informs card data (cardAIType/battleCardAIType classification and
    /// value tables); direct plan substitution would need Compat/Harmony
    /// on BattleTeamAgentScriptAI.Co_OnTeamPhaseAction.
    /// Plans carry the state version they were computed at and must be
    /// revalidated before each card is played (plan revalidation).
    /// </summary>
    internal static class CardAi
    {
        public static double CardValue(CardCandidate c, CardProfile p)
        {
            return c.ExpectedDamage * p.DamageWeight +
                   c.ExpectedHeal * p.HealWeight +
                   c.ExpectedShield * p.ShieldWeight +
                   c.KillProbability * p.KillWeight +
                   c.ObjectiveValue * p.ObjectiveWeight / 10.0 +
                   c.DrawCount * p.DrawWeight +
                   c.SetupValue * p.SetupWeight -
                   c.Cost * p.CostPenalty;
        }

        private sealed class Node
        {
            public List<CardCandidate> Cards = new List<CardCandidate>();
            public HashSet<string> Used = new HashSet<string>();
            public int Cost;
            public double Score;
        }

        public static CardPlan Plan(IList<CardCandidate> hand,
                                    CardContext ctx, CardProfile p)
        {
            var beam = new List<Node> { new Node() };
            Node best = beam[0];

            for (int depth = 0; depth < p.MaxPlanCards; depth++)
            {
                var next = new List<Node>();
                foreach (Node node in beam)
                {
                    foreach (CardCandidate c in hand)
                    {
                        if (!c.Usable || node.Used.Contains(c.CardId)) continue;
                        if (node.Cost + c.Cost > ctx.Energy) continue;

                        double combo = 0.0;
                        foreach (CardCandidate prev in node.Cards)
                            foreach (string tag in c.ComboTags)
                                if (prev.ComboTags.Contains(tag))
                                    combo += p.ComboTagWeight;

                        var child = new Node
                        {
                            Cards = new List<CardCandidate>(node.Cards) { c },
                            Cost = node.Cost + c.Cost,
                            Score = node.Score + CardValue(c, p) + combo,
                        };
                        foreach (string usedId in node.Used)
                            child.Used.Add(usedId);
                        child.Used.Add(c.CardId);
                        next.Add(child);
                    }
                }
                if (next.Count == 0) break;
                next.Sort((a, b) => b.Score.CompareTo(a.Score));
                if (next.Count > p.BeamWidth)
                    next.RemoveRange(p.BeamWidth, next.Count - p.BeamWidth);
                beam = next;
                if (beam[0].Score > best.Score) best = beam[0];
            }

            bool endTurn = best.Cards.Count == 0 ||
                           best.Score < p.EndTurnThreshold;
            return new CardPlan
            {
                Cards = endTurn ? new List<CardCandidate>() : best.Cards,
                TotalCost = endTurn ? 0 : best.Cost,
                Score = best.Score,
                PlannedAtStateVersion = ctx.StateVersion,
                EndTurn = endTurn,
            };
        }

        /// <summary>
        /// Revalidate before playing the next card of a plan: state must
        /// not have changed since planning, the card must still be usable
        /// and affordable. Any failure invalidates the whole plan.
        /// </summary>
        public static bool Revalidate(CardPlan plan, int nextIndex,
                                      CardContext ctx)
        {
            if (plan == null || plan.EndTurn) return false;
            if (nextIndex < 0 || nextIndex >= plan.Cards.Count) return false;
            if (ctx.StateVersion != plan.PlannedAtStateVersion) return false;
            CardCandidate c = plan.Cards[nextIndex];
            return c.Usable && c.Cost <= ctx.Energy;
        }
    }
}

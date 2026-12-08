using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    internal enum MapActionKind
    {
        Hold, Move, Poke, Push, Fight, Objective, Retreat, Recon
    }

    internal sealed class MapAction
    {
        public string Id;
        public MapActionKind Kind;
        public int TravelCells;
        public double WinProbability;     // for Fight/Objective contests
        public double ObjectiveValue;     // dragon/baron/tower, 0..~100
        public double ExpectedGold;
        public double ExpectedExp;
        public double LanePressure;       // 0..1
        public double DeathRisk;          // 0..1
        public double AmbushBelief;       // P(Evelynn here), 0..1
        public double ReconHitProbability;
    }

    internal sealed class MapContext
    {
        public double TeamPowerRatio = 1.0; // ours / enemy
        public double LowestAllyHpFraction = 1.0;
        public bool Ahead { get { return TeamPowerRatio > 1.05; } }
        public bool Behind { get { return TeamPowerRatio < 0.95; } }
        public bool EvelynnInMatch;
        public bool EvelynnRevealed;
    }

    internal sealed class MapDecision
    {
        public MapAction Choice;
        public double Score;
        public List<string> Reasons = new List<string>();
    }

    /// <summary>
    /// Belief distribution over jungle cells for a stealthed Evelynn.
    /// Observation model: recon-lamp hit collapses belief onto the cell;
    /// a miss zeroes that cell and renormalises; each map round belief
    /// diffuses toward uniform (she moves). Pure logic, deterministic.
    /// </summary>
    internal sealed class EvelynnBelief
    {
        private readonly Dictionary<string, double> _p =
            new Dictionary<string, double>();

        public EvelynnBelief(IEnumerable<string> jungleCells)
        {
            var cells = new List<string>(jungleCells);
            if (cells.Count == 0) return;
            double uniform = 1.0 / cells.Count;
            foreach (string c in cells) _p[c] = uniform;
        }

        public double Probability(string cell)
        {
            double v;
            return _p.TryGetValue(cell, out v) ? v : 0.0;
        }

        public string MostLikelyCell()
        {
            string best = null;
            double bestP = -1.0;
            foreach (KeyValuePair<string, double> kv in _p)
            {
                if (kv.Value > bestP ||
                    (Math.Abs(kv.Value - bestP) < 1e-12 &&
                     string.CompareOrdinal(kv.Key, best) < 0))
                {
                    best = kv.Key;
                    bestP = kv.Value;
                }
            }
            return best;
        }

        public void OnReconHit(string cell)
        {
            var keys = new List<string>(_p.Keys);
            foreach (string k in keys) _p[k] = (k == cell) ? 1.0 : 0.0;
            if (!_p.ContainsKey(cell)) _p[cell] = 1.0;
        }

        public void OnReconMiss(string cell)
        {
            if (!_p.ContainsKey(cell)) return;
            _p[cell] = 0.0;
            Renormalise();
        }

        /// <summary>She was seen (fight/poke) at a cell: strong but not
        /// certain evidence, since she may have moved since.</summary>
        public void OnSeenAt(string cell, double confidence)
        {
            if (!_p.ContainsKey(cell)) return;
            double rest = 1.0 - confidence;
            double others = 0.0;
            foreach (KeyValuePair<string, double> kv in _p)
                if (kv.Key != cell) others += kv.Value;
            var keys = new List<string>(_p.Keys);
            foreach (string k in keys)
            {
                _p[k] = (k == cell)
                    ? confidence
                    : (others > 0 ? _p[k] / others * rest : rest / Math.Max(1, keys.Count - 1));
            }
        }

        /// <summary>Per-round diffusion toward uniform.</summary>
        public void Tick(double diffusion)
        {
            if (_p.Count == 0) return;
            double uniform = 1.0 / _p.Count;
            var keys = new List<string>(_p.Keys);
            foreach (string k in keys)
                _p[k] = _p[k] * (1.0 - diffusion) + uniform * diffusion;
            Renormalise();
        }

        private void Renormalise()
        {
            double sum = 0.0;
            foreach (double v in _p.Values) sum += v;
            if (sum <= 0)
            {
                var keys = new List<string>(_p.Keys);
                foreach (string k in keys) _p[k] = 1.0 / keys.Count;
                return;
            }
            var ks = new List<string>(_p.Keys);
            foreach (string k in ks) _p[k] /= sum;
        }
    }

    /// <summary>
    /// Pure map-decision model: fight/objective valuation with snowball
    /// and comeback terms, ambush-risk pricing from the Evelynn belief,
    /// and recon-lamp targeting. Officially there is no mod hook into
    /// map movement decisions (BattleTeamAgentScriptAI owns the phase);
    /// this is the model a Compat hook would call, and the spec for
    /// valuing objectives in card/item decisions meanwhile.
    /// </summary>
    internal static class MapAi
    {
        public static double Score(MapAction a, MapContext ctx,
                                   MapProfile p, List<string> reasons)
        {
            double score = 0.0;
            score -= a.TravelCells * p.TravelPenaltyPerCell;
            score += a.ExpectedGold * p.GoldWeight;
            score += a.ExpectedExp * p.ExpWeight;
            score += a.LanePressure * p.LanePressureWeight;
            score -= a.DeathRisk * p.DeathRiskPenalty;

            switch (a.Kind)
            {
                case MapActionKind.Fight:
                case MapActionKind.Objective:
                {
                    double win = a.WinProbability;
                    score += win * p.FightWinWeight;
                    score -= (1.0 - win) * p.FightLosePenalty;
                    score += a.ObjectiveValue / 100.0 * p.ObjectiveWeight;
                    if (ctx.Ahead)
                    {
                        score += p.SnowballWeight * win;
                        if (reasons != null) reasons.Add("snowball");
                    }
                    if (ctx.Behind && a.Kind == MapActionKind.Objective)
                    {
                        score += p.ComebackWeight * win;
                        if (reasons != null) reasons.Add("comeback objective");
                    }
                    break;
                }
                case MapActionKind.Poke:
                    score += a.WinProbability * p.FightWinWeight * 0.35;
                    break;
                case MapActionKind.Push:
                    score += a.ObjectiveValue / 100.0 * p.ObjectiveWeight * 0.6;
                    break;
                case MapActionKind.Retreat:
                    if (ctx.LowestAllyHpFraction <= p.RetreatHpFraction)
                    {
                        score += p.DeathRiskPenalty * 0.8;
                        if (reasons != null) reasons.Add("low HP retreat");
                    }
                    break;
                case MapActionKind.Recon:
                    if (ctx.EvelynnInMatch && !ctx.EvelynnRevealed)
                    {
                        score += a.ReconHitProbability * p.ReconWeight;
                        if (reasons != null) reasons.Add("recon Evelynn");
                    }
                    break;
            }

            if (ctx.EvelynnInMatch && !ctx.EvelynnRevealed &&
                a.Kind != MapActionKind.Recon)
            {
                double ambush = a.AmbushBelief * p.AmbushRiskPenalty;
                score -= ambush;
                if (reasons != null && ambush > 5.0)
                    reasons.Add("ambush risk");
            }
            return score;
        }

        public static MapDecision Decide(IList<MapAction> actions,
                                         MapContext ctx, MapProfile p)
        {
            MapDecision best = null;
            foreach (MapAction a in actions)
            {
                var reasons = new List<string>();
                double s = Score(a, ctx, p, reasons);
                if (best == null || s > best.Score + 1e-9 ||
                    (Math.Abs(s - best.Score) <= 1e-9 &&
                     string.CompareOrdinal(a.Id, best.Choice.Id) < 0))
                {
                    best = new MapDecision { Choice = a, Score = s, Reasons = reasons };
                }
            }
            return best;
        }
    }
}

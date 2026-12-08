using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum DragonSoulKind
    {
        Chemtech, Earth, Fire, Ice, Wind, Water
    }

    internal sealed class DragonSoulEntry
    {
        public DragonSoulKind Kind;
        public string Id { get { return "aio.objective.dragon_soul." + Kind.ToString().ToLowerInvariant(); } }
        public string NameZh;
        public string NameEn;
        public string EffectZh;   // designed wording/effects, user veto
        public string EffectEn;
    }

    /// <summary>
    /// Baron + dragon-soul state model (design §5). Pure logic, no game
    /// API yet: the battle hooks that feed dragon/baron events and apply
    /// buffs are API unknowns (objective units are UnitTypes.Dragon /
    /// Colossus in the game, but the battle-event surface for objective
    /// takedowns has not been confirmed). This model is what those hooks
    /// will drive; it is self-tested in HeroesBlock.
    /// </summary>
    internal static class Objectives
    {
        public const int BaronPowerMapRounds = 15;
        public const int DragonWinsToUnlockSoul = 2;
        public const int ReconLampEveryMapRounds = 15;
        public const int ReconLampRevealRounds = 8;
        public const int ReconLampCardCost = 1;

        public static readonly DragonSoulEntry[] Souls =
        {
            S(DragonSoulKind.Chemtech, "炼金龙魂", "Chemtech Soul",
              "残血时获得额外韧性与回复。", "Extra tenacity and recovery at low health."),
            S(DragonSoulKind.Earth, "土龙魂", "Earth Soul",
              "获得持续护盾，脱离战斗后刷新。", "A persistent shield that refreshes out of combat."),
            S(DragonSoulKind.Fire, "火龙魂", "Fire Soul",
              "周期性攻击附带范围爆发伤害。", "Periodic attacks burst in an area."),
            S(DragonSoulKind.Ice, "冰龙魂", "Ice Soul",
              "攻击附带减速，叠满后短暂冻结。", "Attacks slow; full stacks briefly freeze."),
            S(DragonSoulKind.Wind, "风龙魂", "Wind Soul",
              "移动与技能节奏加快。", "Faster movement and ability tempo."),
            S(DragonSoulKind.Water, "水龙魂", "Water Soul",
              "持续回复生命与资源。", "Steady health and resource regeneration."),
        };

        private static DragonSoulEntry S(DragonSoulKind kind, string zh, string en,
            string effZh, string effEn)
        {
            return new DragonSoulEntry
            {
                Kind = kind, NameZh = zh, NameEn = en, EffectZh = effZh, EffectEn = effEn
            };
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            if (Souls.Length != 6) errors.Add("expected 6 dragon souls, got " + Souls.Length);
            foreach (DragonSoulEntry s in Souls)
                if (string.IsNullOrEmpty(s.NameZh)) errors.Add(s.Id + ": missing ZH");
            return errors;
        }
    }

    /// <summary>Per-match objective state for one team.</summary>
    internal sealed class ObjectiveMatchState
    {
        public DragonSoulKind SoulKind { get; private set; }
        public int DragonWins { get; private set; }
        public bool SoulUnlocked { get { return DragonWins >= Objectives.DragonWinsToUnlockSoul; } }
        public int BaronPowerRoundsLeft { get; private set; }
        public bool BaronPowerActive { get { return BaronPowerRoundsLeft > 0; } }
        public int MapRound { get; private set; }
        public int EvelynnRevealedRoundsLeft { get; private set; }
        public bool EvelynnInMatch;

        /// <summary>One soul is randomly selected per match (seeded by the
        /// caller so replays/tests are deterministic).</summary>
        public ObjectiveMatchState(int seed)
        {
            var rng = new Random(seed);
            SoulKind = Objectives.Souls[rng.Next(Objectives.Souls.Length)].Kind;
        }

        public void OnDragonWin()
        {
            if (HeroesOptions.Get(HeroesOptions.DragonSoulsEnabled)) DragonWins++;
        }

        public void OnBaronWin()
        {
            if (HeroesOptions.Get(HeroesOptions.BaronEnabled))
                BaronPowerRoundsLeft = Objectives.BaronPowerMapRounds;
        }

        /// <summary>Advance one map round. Returns true when a recon lamp
        /// card should be granted (Evelynn in match, every 15 rounds).</summary>
        public bool TickMapRound()
        {
            MapRound++;
            if (BaronPowerRoundsLeft > 0) BaronPowerRoundsLeft--;
            if (EvelynnRevealedRoundsLeft > 0) EvelynnRevealedRoundsLeft--;
            return EvelynnInMatch &&
                   MapRound % Objectives.ReconLampEveryMapRounds == 0;
        }

        /// <summary>Recon lamp hit: Evelynn revealed for 8 rounds.</summary>
        public void OnReconLampHit()
        {
            EvelynnRevealedRoundsLeft = Objectives.ReconLampRevealRounds;
        }
    }
}

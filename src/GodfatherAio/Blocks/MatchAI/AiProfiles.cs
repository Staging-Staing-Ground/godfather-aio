using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// Data-driven AI profiles (design §6: "Mechanism profiles are data,
    /// not code branches"). Decision models read only these numbers plus a
    /// read-only state view; they never mutate content definitions.
    /// Weights are our designed defaults, scaled to be comparable with the
    /// vanilla BanPickAISettingObject magnitudes (tens-to-hundreds) so a
    /// profile can be written back into that setting object when the
    /// official-API path is used (see MatchAiBlock.ApplyDraftProfile).
    /// </summary>
    internal sealed class DraftProfile
    {
        public string Id;
        // Ban side.
        public double BanMasteryWeight;       // per mastery level of best enemy athlete
        public double BanSecondMasteryWeight; // per mastery level of 2nd enemy athlete
        public double BanBaseWeight;
        public double BanCounterWeight;       // candidate counters our likely picks
        public double BanSynergyWeight;       // candidate synergises with enemy picks
        public double BanOpWeight;            // per OP tier above threshold
        public int BanOpThreshold;
        // Pick side.
        public double PickMasteryWeight;
        public double PickSecondMasteryWeight;
        public double PickBaseWeight;
        public double PickCounterWeight;      // candidate counters enemy picks
        public double PickSynergyWeight;      // candidate synergises with our picks
        public double PickRejectionPenalty;   // candidate rejected by our picks
        public double PickRoleNeedWeight;     // fills an unfilled role
        public double PickRoleDuplicatePenalty;
        public double PickOpWeight;
        public int PickOpThreshold;
        public double CoreHeroWeight;         // athlete's core/signature hero
        public double PickedCountDecay;       // multiplied per prior pick this series
        public double FlexWeight;             // per extra role the hero can play
    }

    internal sealed class ItemProfile
    {
        public string Id;
        public double StatWeightAttack;
        public double StatWeightHp;
        public double StatWeightArmor;
        public double StatWeightCrit;
        public double StatWeightPresence;
        public double PriceEfficiencyWeight;  // value per 100 gold
        public double CategoryNeedWeight;     // first item of a missing category
        public double CategoryDuplicatePenalty;
        public double DefenceWhenBehindWeight;
        public double SupportForSupportRoleWeight;
        public double ExclusiveWeight;        // hero-bound exclusive item
        public double TransformLineWeight;    // stacking/transforming lines early
        public Dictionary<string, double> RoleWeights =
            new Dictionary<string, double>();   // "top"/"jug"/"mid"/"adc"/"sup"
        public Dictionary<string, double> TagWeights =
            new Dictionary<string, double>();   // item tags, e.g. "anti-heal"
        // Support-active timing (derived-card actives): fire when the
        // modelled team value at stake crosses these fractions.
        public double ActiveShieldHpFraction; // ally HP fraction below -> shield
        public double ActiveHealHpFraction;
        public double ActiveEngagePowerRatio; // our/enemy power to engage-buff
    }

    internal sealed class CardProfile
    {
        public string Id;
        public double DamageWeight;
        public double HealWeight;
        public double ShieldWeight;
        public double KillWeight;
        public double ObjectiveWeight;
        public double DrawWeight;
        public double EnergyWeight;      // value of 1 tactical point held
        public double CostPenalty;       // per point spent (opportunity cost)
        public double ComboTagWeight;    // per shared combo tag in a plan
        public double SetupWeight;       // buffs/debuffs that pay off later
        public double EndTurnThreshold;  // best plan below this -> end turn
        public int BeamWidth;            // bounded search budget
        public int MaxPlanCards;
    }

    internal sealed class MapProfile
    {
        public string Id;
        public double FightWinWeight;
        public double FightLosePenalty;
        public double ObjectiveWeight;      // dragon/baron/tower value
        public double GoldWeight;
        public double ExpWeight;
        public double LanePressureWeight;
        public double SnowballWeight;       // extra value when already ahead
        public double ComebackWeight;       // extra objective value when behind
        public double DeathRiskPenalty;
        public double TravelPenaltyPerCell;
        public double ReconWeight;          // value of revealing Evelynn
        public double AmbushRiskPenalty;    // entering high-belief jungle cells
        public double RetreatHpFraction;    // below this, retreat scores rise
    }

    internal sealed class AiProfileSet
    {
        public string Id;
        public DraftProfile Draft;
        public ItemProfile Items;
        public CardProfile Cards;
        public MapProfile Map;
    }

    internal static class AiProfiles
    {
        public static readonly AiProfileSet Ordinary = BuildOrdinary();
        public static readonly AiProfileSet Hell = BuildHell();
        public static readonly AiProfileSet Aggressive = BuildAggressive();
        public static readonly AiProfileSet Defensive = BuildDefensive();

        public static readonly AiProfileSet[] All =
            { Ordinary, Hell, Aggressive, Defensive };

        public static AiProfileSet Find(string id)
        {
            foreach (AiProfileSet p in All)
                if (p.Id == id) return p;
            return Ordinary;
        }

        private static AiProfileSet BuildOrdinary()
        {
            var items = new ItemProfile
            {
                Id = "ordinary",
                StatWeightAttack = 1.0, StatWeightHp = 0.08,
                StatWeightArmor = 1.2, StatWeightCrit = 60.0,
                StatWeightPresence = 0.6, PriceEfficiencyWeight = 4.0,
                CategoryNeedWeight = 25.0, CategoryDuplicatePenalty = 18.0,
                DefenceWhenBehindWeight = 30.0,
                SupportForSupportRoleWeight = 35.0,
                ExclusiveWeight = 45.0, TransformLineWeight = 20.0,
                ActiveShieldHpFraction = 0.45, ActiveHealHpFraction = 0.40,
                ActiveEngagePowerRatio = 0.95,
            };
            items.TagWeights["anti-heal"] = 12.0;
            items.TagWeights["penetration"] = 10.0;
            items.TagWeights["revive"] = 14.0;
            items.TagWeights["support-active"] = 16.0;
            items.RoleWeights["sup"] = 10.0;
            items.RoleWeights["jug"] = 6.0;

            return new AiProfileSet
            {
                Id = "ordinary",
                Draft = new DraftProfile
                {
                    Id = "ordinary",
                    BanMasteryWeight = 28.0, BanSecondMasteryWeight = 14.0,
                    BanBaseWeight = 50.0, BanCounterWeight = 45.0,
                    BanSynergyWeight = 40.0, BanOpWeight = 300.0,
                    BanOpThreshold = 2,
                    PickMasteryWeight = 28.0, PickSecondMasteryWeight = 14.0,
                    PickBaseWeight = 20.0, PickCounterWeight = 55.0,
                    PickSynergyWeight = 50.0, PickRejectionPenalty = 60.0,
                    PickRoleNeedWeight = 70.0, PickRoleDuplicatePenalty = 45.0,
                    PickOpWeight = 200.0, PickOpThreshold = 2,
                    CoreHeroWeight = 50.0, PickedCountDecay = 0.75,
                    FlexWeight = 8.0,
                },
                Items = items,
                Cards = new CardProfile
                {
                    Id = "ordinary",
                    DamageWeight = 0.10, HealWeight = 0.08, ShieldWeight = 0.07,
                    KillWeight = 55.0, ObjectiveWeight = 40.0, DrawWeight = 9.0,
                    EnergyWeight = 6.0, CostPenalty = 4.0, ComboTagWeight = 7.0,
                    SetupWeight = 5.0, EndTurnThreshold = 1.0,
                    BeamWidth = 24, MaxPlanCards = 6,
                },
                Map = new MapProfile
                {
                    Id = "ordinary",
                    FightWinWeight = 60.0, FightLosePenalty = 70.0,
                    ObjectiveWeight = 45.0, GoldWeight = 0.05, ExpWeight = 0.04,
                    LanePressureWeight = 14.0, SnowballWeight = 18.0,
                    ComebackWeight = 22.0, DeathRiskPenalty = 55.0,
                    TravelPenaltyPerCell = 2.5, ReconWeight = 30.0,
                    AmbushRiskPenalty = 40.0, RetreatHpFraction = 0.30,
                },
            };
        }

        private static AiProfileSet BuildHell()
        {
            // Hell: sharper bans (mastery/OP denial), less forgiving map.
            AiProfileSet p = BuildOrdinary();
            p.Id = "hell";
            p.Draft.Id = "hell";
            p.Draft.BanMasteryWeight = 42.0;
            p.Draft.BanOpWeight = 420.0;
            p.Draft.PickCounterWeight = 75.0;
            p.Draft.PickRoleNeedWeight = 85.0;
            p.Map.Id = "hell";
            p.Map.FightWinWeight = 78.0;
            p.Map.SnowballWeight = 30.0;
            p.Map.AmbushRiskPenalty = 28.0;
            p.Cards.Id = "hell";
            p.Cards.BeamWidth = 40;
            p.Cards.MaxPlanCards = 8;
            p.Items.Id = "hell";
            return p;
        }

        private static AiProfileSet BuildAggressive()
        {
            AiProfileSet p = BuildOrdinary();
            p.Id = "aggressive";
            p.Draft.Id = "aggressive";
            p.Draft.PickCounterWeight = 70.0;
            p.Map.Id = "aggressive";
            p.Map.FightWinWeight = 85.0;
            p.Map.FightLosePenalty = 45.0;
            p.Map.SnowballWeight = 34.0;
            p.Map.RetreatHpFraction = 0.20;
            p.Cards.Id = "aggressive";
            p.Cards.KillWeight = 75.0;
            p.Cards.EndTurnThreshold = 0.5;
            p.Items.Id = "aggressive";
            p.Items.StatWeightAttack = 1.3;
            p.Items.DefenceWhenBehindWeight = 12.0;
            return p;
        }

        private static AiProfileSet BuildDefensive()
        {
            AiProfileSet p = BuildOrdinary();
            p.Id = "defensive";
            p.Draft.Id = "defensive";
            p.Draft.BanCounterWeight = 65.0;
            p.Map.Id = "defensive";
            p.Map.FightLosePenalty = 95.0;
            p.Map.ComebackWeight = 36.0;
            p.Map.RetreatHpFraction = 0.42;
            p.Cards.Id = "defensive";
            p.Cards.HealWeight = 0.12;
            p.Cards.ShieldWeight = 0.11;
            p.Cards.EnergyWeight = 9.0;
            p.Items.Id = "defensive";
            p.Items.StatWeightHp = 0.12;
            p.Items.DefenceWhenBehindWeight = 48.0;
            return p;
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (AiProfileSet p in All)
            {
                if (!ids.Add(p.Id)) errors.Add("duplicate profile " + p.Id);
                if (p.Draft == null || p.Items == null ||
                    p.Cards == null || p.Map == null)
                    errors.Add(p.Id + ": missing submodule profile");
                else if (p.Cards.BeamWidth <= 0 || p.Cards.MaxPlanCards <= 0)
                    errors.Add(p.Id + ": card search budget must be positive");
            }
            return errors;
        }
    }
}

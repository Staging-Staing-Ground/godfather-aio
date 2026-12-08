using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    internal enum ItemSlotRule { Ordinary, First, Third, Last, Exclusive }

    internal sealed class ItemCandidate
    {
        public string ItemId;
        public string Slug;
        public bool Enabled = true;
        public bool Implemented = true;
        public bool InPool = true;          // current version rotation
        public int Price;
        public string Category;             // warrior/crit/mage/defense/support/special
        public ItemSlotRule SlotRule = ItemSlotRule.Ordinary;
        public string OwnerHeroSlug;        // exclusive items only
        public bool TransformLine;          // stacking/transforming line
        public bool SupportActive;          // grants a derived-card active
        public HashSet<string> Tags = new HashSet<string>();
        public double Attack, Hp, Armor, CritChance, CritDamage, Presence;
    }

    internal sealed class ItemContext
    {
        public string HeroSlug;
        public string Role;                 // top/jug/mid/adc/sup
        public int Gold;
        public int OrdinarySlotsUsed;       // of max 3 (design §1.2)
        public bool HasExclusive;
        public bool Behind;                 // team gold/power behind
        public HashSet<string> OwnedItemIds = new HashSet<string>();
        public HashSet<string> OwnedCategories = new HashSet<string>();
        public HashSet<string> LoadoutItemIds = new HashSet<string>();
        public int MapRound;
    }

    internal sealed class ItemDecision
    {
        public ItemCandidate Choice;
        public double Score;
        public List<string> Reasons = new List<string>();
    }

    /// <summary>
    /// Pure item-purchase model. Officially, item AI is data-driven by the
    /// game (HeroEquipmentSettingObject.equipWeights/equipWeights2/posAI,
    /// UnitSettingObject.equipWeights, HeroEquipmentBuildSettingObject
    /// must/may/can/prohibit + tag white/black lists); this model is what
    /// those weights should encode, and the fallback decision layer if a
    /// Compat hook ever lets us substitute purchases directly.
    /// </summary>
    internal static class ItemAi
    {
        public const int MaxOrdinaryItems = 3;

        public static bool IsLegal(ItemCandidate c, ItemContext ctx,
                                   out string whyNot)
        {
            whyNot = null;
            if (c == null || !c.Enabled || !c.Implemented || !c.InPool)
            { whyNot = "disabled/unimplemented/not-in-pool"; return false; }
            if (c.Price > ctx.Gold) { whyNot = "unaffordable"; return false; }
            if (ctx.OwnedItemIds.Contains(c.ItemId))
            { whyNot = "duplicate"; return false; }

            if (c.SlotRule == ItemSlotRule.Exclusive)
            {
                if (ctx.HasExclusive) { whyNot = "exclusive already owned"; return false; }
                if (c.OwnerHeroSlug != null && c.OwnerHeroSlug != ctx.HeroSlug)
                { whyNot = "exclusive owner mismatch"; return false; }
                return true;
            }

            if (ctx.OrdinarySlotsUsed >= MaxOrdinaryItems)
            { whyNot = "ordinary slots full"; return false; }
            int nextSlot = ctx.OrdinarySlotsUsed + 1; // 1-based slot being filled
            if (c.SlotRule == ItemSlotRule.First && nextSlot != 1)
            { whyNot = "first-slot lock"; return false; }
            if (c.SlotRule == ItemSlotRule.Third && nextSlot != 3)
            { whyNot = "third-slot lock"; return false; }
            if (c.SlotRule == ItemSlotRule.Last && nextSlot != MaxOrdinaryItems)
            { whyNot = "last-slot lock"; return false; }
            return true;
        }

        public static double Score(ItemCandidate c, ItemContext ctx,
                                   ItemProfile p, List<string> reasons)
        {
            string whyNot;
            if (!IsLegal(c, ctx, out whyNot)) return double.NegativeInfinity;

            double statValue =
                c.Attack * p.StatWeightAttack +
                c.Hp * p.StatWeightHp +
                c.Armor * p.StatWeightArmor +
                (c.CritChance * 100.0 + c.CritDamage * 50.0) * p.StatWeightCrit / 100.0 +
                c.Presence * p.StatWeightPresence;
            double score = statValue;
            if (c.Price > 0)
                score += statValue / (c.Price / 100.0) * p.PriceEfficiencyWeight;

            if (c.Category != null)
            {
                if (!ctx.OwnedCategories.Contains(c.Category))
                {
                    score += p.CategoryNeedWeight;
                    if (reasons != null) reasons.Add("new category " + c.Category);
                }
                else
                {
                    score -= p.CategoryDuplicatePenalty;
                }
            }
            if (ctx.Behind && (c.Category == "defense" || c.Armor > 0))
            {
                score += p.DefenceWhenBehindWeight;
                if (reasons != null) reasons.Add("defence while behind");
            }
            if (ctx.Role == "sup" && c.Category == "support")
                score += p.SupportForSupportRoleWeight;
            if (c.SlotRule == ItemSlotRule.Exclusive)
            {
                score += p.ExclusiveWeight;
                if (reasons != null) reasons.Add("exclusive");
            }
            if (c.TransformLine)
            {
                // Stacking lines are worth more the earlier they start.
                double early = Math.Max(0.0, 1.0 - ctx.MapRound / 60.0);
                score += p.TransformLineWeight * early;
                if (reasons != null && early > 0.5) reasons.Add("early transform line");
            }
            if (ctx.LoadoutItemIds.Contains(c.ItemId))
            {
                score += 30.0;
                if (reasons != null) reasons.Add("in loadout");
            }
            double roleWeight;
            if (ctx.Role != null && p.RoleWeights.TryGetValue(ctx.Role, out roleWeight))
                score += roleWeight;
            foreach (string tag in c.Tags)
            {
                double w;
                if (p.TagWeights.TryGetValue(tag, out w)) score += w;
            }
            return score;
        }

        public static ItemDecision Decide(IList<ItemCandidate> candidates,
                                          ItemContext ctx, ItemProfile p)
        {
            ItemDecision best = null;
            foreach (ItemCandidate c in candidates)
            {
                var reasons = new List<string>();
                double s = Score(c, ctx, p, reasons);
                if (double.IsNegativeInfinity(s)) continue;
                if (best == null || s > best.Score + 1e-9 ||
                    (Math.Abs(s - best.Score) <= 1e-9 &&
                     string.CompareOrdinal(c.ItemId, best.Choice.ItemId) < 0))
                {
                    best = new ItemDecision { Choice = c, Score = s, Reasons = reasons };
                }
            }
            return best;
        }

        /// <summary>
        /// Support-active timing model (Locket/Redemption/Shurelya's-style
        /// derived cards). Returns true when the modelled value at stake
        /// justifies spending the active now instead of holding it.
        /// </summary>
        public static bool ShouldFireSupportActive(
            string kind, double lowestAllyHpFraction, int alliesInRange,
            double teamPowerRatio, ItemProfile p)
        {
            if (alliesInRange <= 0) return false;
            switch (kind)
            {
                case "shield":
                    return lowestAllyHpFraction <= p.ActiveShieldHpFraction &&
                           alliesInRange >= 2;
                case "heal":
                    return lowestAllyHpFraction <= p.ActiveHealHpFraction;
                case "engage":
                    return teamPowerRatio >= p.ActiveEngagePowerRatio &&
                           alliesInRange >= 3;
                default:
                    return false;
            }
        }
    }
}

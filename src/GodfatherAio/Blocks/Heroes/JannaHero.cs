using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Tailwind bond model (pure logic): Janna binds one ally; the bound
    /// ally's next hero skill card costs 1 less, then the bond re-arms
    /// after that ally plays a discounted card. The card-cost pipeline
    /// itself is an API unknown (no official cost-modifier hook found in
    /// the game assemblies; the original used Harmony), so this model is
    /// ready to drive whatever hook Phase 4 confirms. Numbers are
    /// designed defaults for user veto.
    /// </summary>
    internal sealed class TailwindBond
    {
        public const int Discount = 1;
        public Guid BoundAllyId { get; private set; }
        public bool DiscountReady { get; private set; }

        public void Bind(Guid allyId)
        {
            BoundAllyId = allyId;
            DiscountReady = allyId != Guid.Empty;
        }

        /// <summary>Cost after Tailwind for a card played by allyId.
        /// Does not consume; call Consume after the card is confirmed.</summary>
        public int DiscountedCost(Guid allyId, int baseCost)
        {
            if (!DiscountReady || allyId != BoundAllyId) return baseCost;
            int cost = baseCost - Discount;
            return cost < 0 ? 0 : cost;
        }

        public bool Consume(Guid allyId)
        {
            if (!DiscountReady || allyId != BoundAllyId) return false;
            DiscountReady = false;
            return true;
        }

        /// <summary>Re-arm at the start of the bound ally's next turn.</summary>
        public void Rearm()
        {
            if (BoundAllyId != Guid.Empty) DiscountReady = true;
        }
    }

    /// <summary>
    /// First implemented hero: Janna （迦娜）, support. Registration is
    /// delegated to the reusable HeroBuilder (template copy); this class
    /// only owns her IDs, ability definition and the Tailwind model.
    /// Known placeholders are documented on HeroBuilder.
    /// </summary>
    internal static class JannaHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003001");
        public static readonly Guid AbilityId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003002");

        public static bool Register(SettingObjectLoadedContext context)
        {
            HeroEntry entry = HeroRegistry.Find("janna");
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "janna",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_JANNA_TAILWIND",
                        Id = AbilityId,
                        SummaryZh = entry != null ? entry.SummaryZh : "",
                        SummaryEn = entry != null ? entry.SummaryEn : "",
                    },
                },
            });
        }
    }
}

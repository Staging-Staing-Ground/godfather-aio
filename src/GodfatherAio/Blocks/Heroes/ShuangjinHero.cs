using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Shuangjin frost-ember model (pure logic). Documented core only:
    /// tank protection / assassin burst, armor growth feeds the
    /// transformation (design-merged-content.md §2; role TOP/JUG is
    /// inferred-original, user veto pending). Everything else here is
    /// original design: in frost form she shields allies, armor growth
    /// stacks permanently (capped), and transforming to ember form
    /// converts that growth into a burst bonus for a few rounds, after
    /// which the transformation cools down. Numbers are designed
    /// defaults for user veto; battle hooks are not confirmed yet
    /// (see README unknowns).
    /// </summary>
    internal sealed class ShuangjinFrostEmber
    {
        public const int MaxArmorGrowth = 30;
        public const int TransformRounds = 3;
        public const int TransformCooldownRounds = 4;
        public const int BaseShieldPercent = 10;
        public const int MaxShieldPercent = 20;
        public const int BaseBurstPercent = 10;
        public const int MaxBurstPercent = 25;

        public int ArmorGrowth { get; private set; }
        public bool InEmberForm { get; private set; }
        public int EmberRoundsLeft { get; private set; }
        public int CooldownRoundsLeft { get; private set; }

        /// <summary>Permanent armor growth, capped (designed default:
        /// +1 per fight survived / armor item gained, caller's choice).</summary>
        public void GainArmorGrowth(int amount)
        {
            if (amount <= 0) return;
            ArmorGrowth = Math.Min(MaxArmorGrowth, ArmorGrowth + amount);
        }

        /// <summary>Frost-form ally shield as % of max HP, scaling
        /// with armor growth; unavailable in ember form.</summary>
        public int ProtectionShieldPercent()
        {
            if (InEmberForm) return 0;
            return Math.Min(MaxShieldPercent,
                BaseShieldPercent + ArmorGrowth / 3);
        }

        /// <summary>Ember-form burst bonus %, fed by armor growth;
        /// zero outside ember form.</summary>
        public int BurstBonusPercent()
        {
            if (!InEmberForm) return 0;
            return Math.Min(MaxBurstPercent,
                BaseBurstPercent + ArmorGrowth / 2);
        }

        /// <summary>Transform frost -> ember. Returns false while
        /// already transformed or cooling down.</summary>
        public bool TryTransform()
        {
            if (InEmberForm || CooldownRoundsLeft > 0) return false;
            InEmberForm = true;
            EmberRoundsLeft = TransformRounds;
            return true;
        }

        /// <summary>Advance one round; ember form expiry starts the
        /// transformation cooldown.</summary>
        public void TickRound()
        {
            if (InEmberForm)
            {
                EmberRoundsLeft--;
                if (EmberRoundsLeft <= 0)
                {
                    InEmberForm = false;
                    EmberRoundsLeft = 0;
                    CooldownRoundsLeft = TransformCooldownRounds;
                }
            }
            else if (CooldownRoundsLeft > 0)
            {
                CooldownRoundsLeft--;
            }
        }
    }

    /// <summary>Shuangjin （霜烬）, top/jungle warrior (roles inferred).
    /// Fieldable via HeroBuilder; cards/mastery are template
    /// placeholders.</summary>
    internal static class ShuangjinHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003201");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "shuangjin",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_SHUANGJIN_FROSTPLATE_GROWTH",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003202"),
                        SummaryZh = "护甲随交战永久成长（有上限），成长同时提高霜形态的守护与烬形态的爆发。",
                        SummaryEn = "Armor grows permanently through fights (capped); the growth strengthens both frost-form protection and ember-form burst.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_SHUANGJIN_EMBERGUARD_AEGIS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003203"),
                        SummaryZh = "霜形态下为一名队友套上随护甲成长提高的护盾，承担坦克守护职责。",
                        SummaryEn = "In frost form, shields an ally for an amount that scales with armor growth, covering the tank-protection role.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_SHUANGJIN_FROST_EMBER_TRANSFORM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003204"),
                        SummaryZh = "变身为烬形态数回合，获得随护甲成长提高的爆发加成；结束后进入冷却，期间无法守护队友。",
                        SummaryEn = "Transforms into ember form for a few rounds with a burst bonus fed by armor growth; then cools down, and cannot shield allies while transformed.",
                    },
                },
            });
        }
    }
}

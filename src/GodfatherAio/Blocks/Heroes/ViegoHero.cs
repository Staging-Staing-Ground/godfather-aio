using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Viego soul/sword model (pure logic). Claiming a fallen soul
    /// cycles him to the next of seven swords and refreshes his core
    /// strike; each claimed soul also banks a small stacking attack
    /// bonus. Crit rule (design crit exceptions): his ultimate never
    /// crits. Numbers are designed defaults for user veto; battle
    /// hooks are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class ViegoSwords
    {
        public const int SwordCount = 7;
        public const int AttackBonusPerSoulPercent = 2;
        public const int MaxAttackBonusPercent = 20;

        public int SwordIndex { get; private set; } // 0..6
        public int SoulsClaimed { get; private set; }
        public bool CoreStrikeReady { get; private set; } = true;

        public int AttackBonusPercent
        {
            get
            {
                return Math.Min(MaxAttackBonusPercent,
                    SoulsClaimed * AttackBonusPerSoulPercent);
            }
        }

        /// <summary>Spend the core strike. Returns false when it is
        /// still waiting on a soul claim to refresh.</summary>
        public bool TryCoreStrike()
        {
            if (!CoreStrikeReady) return false;
            CoreStrikeReady = false;
            return true;
        }

        /// <summary>Claim a soul: advance to the next sword (wrapping
        /// after the seventh) and refresh the core strike.</summary>
        public void OnSoulClaimed()
        {
            SoulsClaimed++;
            SwordIndex = (SwordIndex + 1) % SwordCount;
            CoreStrikeReady = true;
        }

        /// <summary>Ultimate crit rule: never crits (design data).</summary>
        public static bool UltimateCanCrit { get { return false; } }
    }

    /// <summary>Viego （佛耶戈）, jungle light warrior. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class ViegoHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003109");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "viego",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_VIEGO_SOUL_CLAIM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003110"),
                        SummaryZh = "拾取阵亡者的灵魂，刷新核心斩击并叠加攻击力。",
                        SummaryEn = "Claims a fallen soul, refreshing his core strike and stacking attack.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_VIEGO_SEVEN_SWORDS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003111"),
                        SummaryZh = "每拾取一个灵魂便切换到七把剑中的下一把，剑势不断轮转。",
                        SummaryEn = "Each claimed soul switches him to the next of seven swords, cycling his stance.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_VIEGO_HEARTBREAKER",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003112"),
                        SummaryZh = "跃起重斩目标区域，按目标已损失生命增伤；此斩击永不暴击。",
                        SummaryEn = "Leaps and slams the target area with missing-HP scaling; this strike never crits.",
                    },
                },
            });
        }
    }
}

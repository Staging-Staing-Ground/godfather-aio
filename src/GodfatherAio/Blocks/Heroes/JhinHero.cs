using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Jhin shot-cycle model (pure logic). Four shots per cycle; the
    /// fourth is a guaranteed-crit finisher with missing-HP bonus, then
    /// he reloads. Critical stats convert into attack instead of
    /// rolling crits on ordinary shots. Numbers are designed defaults
    /// for user veto; battle hooks that would call this model are not
    /// confirmed yet. Crit rule: fourth shot and final ultimate shot
    /// may crit, ordinary shots never do (design crit exceptions).
    /// </summary>
    internal sealed class JhinShotCycle
    {
        public const int ShotsPerCycle = 4;
        public const int FourthShotMissingHpBonusPercent = 25;

        public int ShotsFired { get; private set; }
        public bool NextIsFourth { get { return ShotsFired == ShotsPerCycle - 1; } }
        public bool Reloading { get { return ShotsFired >= ShotsPerCycle; } }

        /// <summary>Fire one shot. Returns true when it was the fourth
        /// (finisher) shot. Firing while reloading is a no-op.</summary>
        public bool Fire()
        {
            if (Reloading) return false;
            bool fourth = NextIsFourth;
            ShotsFired++;
            return fourth;
        }

        public void Reload() { ShotsFired = 0; }

        /// <summary>Attack bonus percent from critical stats:
        /// crit chance converts 1:1, crit damage above 100% converts
        /// at half rate (designed defaults).</summary>
        public static int CritToAttackBonusPercent(
            int critChancePercent, int critDamagePercent)
        {
            int chance = Math.Max(0, critChancePercent);
            int damage = Math.Max(0, critDamagePercent - 100);
            return chance + damage / 2;
        }

        /// <summary>Fourth-shot bonus damage percent against a target
        /// at the given HP percent (missing-HP scaling, capped).</summary>
        public static int FourthShotBonusPercent(int targetHpPercent)
        {
            int missing = 100 - Math.Max(0, Math.Min(100, targetHpPercent));
            return missing * FourthShotMissingHpBonusPercent / 100;
        }
    }

    /// <summary>Jhin （烬）, ADC shooter. Fieldable via HeroBuilder;
    /// cards/mastery are template placeholders.</summary>
    internal static class JhinHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003015");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "jhin",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_JHIN_FOUR_SHOTS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003016"),
                        SummaryZh = "每轮四发子弹，第四发必定暴击并按目标已损失生命增伤，随后装弹；暴击属性转化为攻击力。",
                        SummaryEn = "Four shots per cycle; the fourth always crits with missing-HP bonus, then he reloads. Critical stats convert to attack.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_JHIN_GRENADE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003017"),
                        SummaryZh = "投出手雷在敌人之间弹跳，每次弹跳伤害递增。",
                        SummaryEn = "Throws a grenade that bounces between enemies, growing stronger with each bounce.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_JHIN_CURTAIN_CALL",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003018"),
                        SummaryZh = "架起长枪射出四发子弹，最后一发可暴击并完成收割。",
                        SummaryEn = "Sets up and fires four shots; the final shot can crit and finishes the target.",
                    },
                },
            });
        }
    }
}

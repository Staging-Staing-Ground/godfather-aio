using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Kindred mark / Lamb's Respite model (pure logic). Marked prey
    /// and jungle invasions stack marks; each mark adds attack bonus
    /// percent up to a cap. Lamb's Respite opens a short window where
    /// allies inside cannot drop below an HP floor, then heals.
    /// Numbers are designed defaults for user veto; battle hooks that
    /// would call this model are not confirmed yet.
    /// </summary>
    internal sealed class KindredMarks
    {
        public const int BonusPercentPerMark = 2;
        public const int MaxBonusPercent = 30;
        public const int RespiteRounds = 2;
        public const int RespiteHpFloorPercent = 10;
        public const int RespiteHealPercent = 15;

        public int Marks { get; private set; }
        public int RespiteRoundsLeft { get; private set; }
        public bool RespiteActive { get { return RespiteRoundsLeft > 0; } }

        public void OnMarkedPreyTaken() { Marks++; }
        public void OnInvasionCampTaken() { Marks++; }

        /// <summary>Attack bonus percent from marks, capped.</summary>
        public int AttackBonusPercent
        {
            get { return Math.Min(MaxBonusPercent, Marks * BonusPercentPerMark); }
        }

        public void CastRespite() { RespiteRoundsLeft = RespiteRounds; }

        /// <summary>HP percent after damage, clamped at the Respite
        /// floor while it is active. Outside Respite, unchanged.</summary>
        public int ClampHpPercent(int hpPercentAfterDamage)
        {
            if (!RespiteActive) return hpPercentAfterDamage;
            return Math.Max(RespiteHpFloorPercent, hpPercentAfterDamage);
        }

        /// <summary>Advance one round. Returns the heal percent when
        /// Respite expires this tick, otherwise 0.</summary>
        public int TickRound()
        {
            if (RespiteRoundsLeft <= 0) return 0;
            RespiteRoundsLeft--;
            return RespiteRoundsLeft == 0 ? RespiteHealPercent : 0;
        }
    }

    /// <summary>Kindred （千珏）, jungle shooter. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class KindredHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003011");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "kindred",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KINDRED_MARKS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003012"),
                        SummaryZh = "狩猎标记猎物或入侵野区积累印记，每层印记提高攻击收益。",
                        SummaryEn = "Hunting marked prey and invading the jungle stack marks; each mark raises attack bonus.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KINDRED_ARROWS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003013"),
                        SummaryZh = "跃动射出三支箭矢，分别触发攻击特效。",
                        SummaryEn = "Dashes and looses three arrows, each applying on-hit effects separately.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KINDRED_LAMBS_RESPITE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003014"),
                        SummaryZh = "羊灵生息：区域内友军生命不会降至下限以下，结束时获得治疗。",
                        SummaryEn = "Lamb's Respite: allies inside cannot drop below an HP floor, then heal when it ends.",
                    },
                },
            });
        }
    }
}

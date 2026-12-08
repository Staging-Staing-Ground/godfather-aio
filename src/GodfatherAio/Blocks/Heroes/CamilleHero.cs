using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Camille two-kick / ultimatum model (pure logic). The first kick
    /// is physical and arms a short window; the second kick inside the
    /// window converts part of its damage to true damage. Her
    /// ultimatum locks one target in place for focused pursuit, with
    /// extra value against an isolated core. Numbers are designed
    /// defaults for user veto; battle hooks that would call this model
    /// are not confirmed yet.
    /// </summary>
    internal sealed class CamillePrecision
    {
        public const int SecondKickWindowRounds = 2;
        public const int SecondKickTruePercent = 50;
        public const int UltimatumRounds = 3;
        public const int LockedBonusPercent = 10;
        public const int IsolatedBonusPercent = 20;

        public int SecondKickRoundsLeft { get; private set; }
        public bool SecondKickArmed { get { return SecondKickRoundsLeft > 0; } }
        public int UltimatumRoundsLeft { get; private set; }
        public bool UltimatumActive { get { return UltimatumRoundsLeft > 0; } }
        public bool LockedTargetIsolated { get; private set; }

        /// <summary>Land the physical first kick; arms the second kick.</summary>
        public void OnFirstKick()
        {
            SecondKickRoundsLeft = SecondKickWindowRounds;
        }

        /// <summary>Fire the second kick. Returns the true-damage
        /// conversion percent, or -1 when the window has expired
        /// (nothing is spent then).</summary>
        public int TrySecondKick()
        {
            if (!SecondKickArmed) return -1;
            SecondKickRoundsLeft = 0;
            return SecondKickTruePercent;
        }

        /// <summary>Lock one target down for focused pursuit.</summary>
        public void CastUltimatum(bool targetIsolated)
        {
            UltimatumRoundsLeft = UltimatumRounds;
            LockedTargetIsolated = targetIsolated;
        }

        /// <summary>Damage bonus percent against the locked target;
        /// isolated cores take the larger bonus (designed defaults).</summary>
        public int DamageBonusPercent(bool targetIsLocked)
        {
            if (!UltimatumActive || !targetIsLocked) return 0;
            return LockedTargetIsolated
                ? IsolatedBonusPercent
                : LockedBonusPercent;
        }

        public void TickRound()
        {
            if (SecondKickRoundsLeft > 0) SecondKickRoundsLeft--;
            if (UltimatumRoundsLeft > 0) UltimatumRoundsLeft--;
        }
    }

    /// <summary>Camille （卡蜜尔）, top light warrior. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class CamilleHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003019");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "camille",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_CAMILLE_TWO_KICKS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003020"),
                        SummaryZh = "第一踢为物理伤害并打开短暂窗口，窗口内的第二踢将部分伤害转化为真实伤害。",
                        SummaryEn = "The first kick deals physical damage and opens a brief window; the second kick inside it converts part of its damage to true damage.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_CAMILLE_HOOKSHOT_PURSUIT",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003021"),
                        SummaryZh = "钩索突进贴近目标，持续追击被锁定的核心。",
                        SummaryEn = "Hookshots in close and keeps pursuing the locked-down core.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_CAMILLE_ULTIMATUM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003022"),
                        SummaryZh = "划定决斗区域锁住一名敌人，区域内对该目标增伤，孤立目标承受更高增伤。",
                        SummaryEn = "Marks a duelling zone that locks one enemy in; she deals bonus damage to that target, more if it is isolated.",
                    },
                },
            });
        }
    }
}

using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Evelynn stealth / allure / execute model (pure logic). Jungle
    /// only. On the map she is stealthed until revealed — the recon
    /// lamp (see Objectives: 1-cost card every 15 map rounds, reveal
    /// 8 rounds) is the counterplay. Allure needs a short charge-up
    /// before it charms, and her finisher hits harder against low-HP
    /// targets. Numbers are designed defaults for user veto; battle
    /// and map hooks that would call this model are not confirmed yet.
    /// </summary>
    internal sealed class EvelynnStealth
    {
        public const int AllureChargeRounds = 2;
        public const int ExecuteHpPercent = 30;
        public const int ExecuteBonusPercent = 25;
        public const int RestealthRounds = 2;

        public int RevealedRoundsLeft { get; private set; }
        public bool Stealthed { get { return RevealedRoundsLeft <= 0; } }
        public int AllureRoundsLeft { get; private set; }
        public bool AllureCharged { get { return AllureCast && AllureRoundsLeft <= 0; } }
        public bool AllureCast { get; private set; }
        private int _outOfCombatRounds;

        /// <summary>Recon lamp / detection hit: revealed for the given
        /// rounds (Objectives.ReconLampRevealRounds for the lamp).</summary>
        public void OnRevealed(int rounds)
        {
            if (rounds > RevealedRoundsLeft) RevealedRoundsLeft = rounds;
            _outOfCombatRounds = 0;
        }

        /// <summary>Entering combat breaks stealth for the fight.</summary>
        public void OnEnterCombat()
        {
            if (RevealedRoundsLeft < 1) RevealedRoundsLeft = 1;
            _outOfCombatRounds = 0;
        }

        /// <summary>Begin Allure on a target; it charms only after the
        /// charge-up, giving the target time to retreat.</summary>
        public void CastAllure()
        {
            AllureCast = true;
            AllureRoundsLeft = AllureChargeRounds;
        }

        public void ClearAllure()
        {
            AllureCast = false;
            AllureRoundsLeft = 0;
        }

        /// <summary>Finisher bonus percent against a target at the
        /// given HP percent (designed defaults).</summary>
        public static int FinisherBonusPercent(int targetHpPercent)
        {
            return targetHpPercent > 0 && targetHpPercent <= ExecuteHpPercent
                ? ExecuteBonusPercent
                : 0;
        }

        /// <summary>Advance one map round: reveal timer counts down;
        /// after enough quiet rounds she is fully stealthed again
        /// (already reflected by Stealthed once the timer ends).</summary>
        public void TickMapRound()
        {
            if (RevealedRoundsLeft > 0) RevealedRoundsLeft--;
            else _outOfCombatRounds++;
            if (AllureCast && AllureRoundsLeft > 0) AllureRoundsLeft--;
        }

        public bool FullyRestealthed
        {
            get { return Stealthed && _outOfCombatRounds >= RestealthRounds; }
        }
    }

    /// <summary>Evelynn （伊芙琳）, jungle-only assassin. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders. Recon
    /// lamp counterplay lives in Objectives.</summary>
    internal static class EvelynnHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003035");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "evelynn",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_EVELYNN_STEALTH",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003036"),
                        SummaryZh = "仅打野：地图上保持隐身引诱对手，侦查灯可将其照出并暴露数回合。",
                        SummaryEn = "Jungle only: stealthed on the map to bait opponents; the recon lamp reveals her for several rounds.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_EVELYNN_ALLURE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003037"),
                        SummaryZh = "对目标施加引诱，蓄力完成后魅惑目标，蓄力期间目标可选择撤退。",
                        SummaryEn = "Curses a target with Allure; after a charge-up it charms them, and they may retreat while it charges.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_EVELYNN_FINISHER",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003038"),
                        SummaryZh = "现身处理残血目标，目标生命越低终结伤害越高，随后重新潜入阴影。",
                        SummaryEn = "Appears to finish low-HP targets, dealing more the lower they are, then slips back into stealth.",
                    },
                },
            });
        }
    }
}

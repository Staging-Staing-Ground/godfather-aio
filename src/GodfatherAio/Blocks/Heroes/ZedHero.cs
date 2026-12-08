using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Zed shadow / death-mark model (pure logic). He places shadows
    /// (cap 2) that mirror his strikes; the death mark records damage
    /// dealt to the marked target for a short window, then detonates
    /// for a percentage of the recorded damage. Numbers are designed
    /// defaults for user veto; battle hooks that would call this
    /// model are not confirmed yet.
    /// </summary>
    internal sealed class ZedShadows
    {
        public const int MaxShadows = 2;
        public const int MarkRounds = 2;
        public const int DetonatePercent = 30;
        public const int ShadowMirrorPercent = 50;

        public int Shadows { get; private set; }
        public int MarkRoundsLeft { get; private set; }
        public bool MarkActive { get { return MarkRoundsLeft > 0; } }
        public int RecordedDamage { get; private set; }

        /// <summary>Place a shadow. Returns false at the cap.</summary>
        public bool TryPlaceShadow()
        {
            if (Shadows >= MaxShadows) return false;
            Shadows++;
            return true;
        }

        public void ClearShadows() { Shadows = 0; }

        /// <summary>Mirror damage percent from placed shadows: each
        /// shadow repeats part of his strike (designed default).</summary>
        public int MirrorBonusPercent
        {
            get { return Shadows * ShadowMirrorPercent; }
        }

        /// <summary>Mark a target; damage dealt during the window is
        /// recorded for detonation.</summary>
        public void CastMark()
        {
            MarkRoundsLeft = MarkRounds;
            RecordedDamage = 0;
        }

        public void OnDamageDealt(int amount)
        {
            if (MarkActive && amount > 0) RecordedDamage += amount;
        }

        /// <summary>Detonate the mark early. Returns bonus damage, or
        /// -1 when no mark is active.</summary>
        public int TryDetonate()
        {
            if (!MarkActive) return -1;
            int bonus = RecordedDamage * DetonatePercent / 100;
            MarkRoundsLeft = 0;
            RecordedDamage = 0;
            return bonus;
        }

        /// <summary>Advance one round. Returns detonation bonus damage
        /// when the mark expires this round, else 0.</summary>
        public int TickRound()
        {
            if (!MarkActive) return 0;
            MarkRoundsLeft--;
            if (MarkRoundsLeft > 0) return 0;
            int bonus = RecordedDamage * DetonatePercent / 100;
            RecordedDamage = 0;
            return bonus;
        }
    }

    /// <summary>Zed （劫）, mid assassin. Fieldable via HeroBuilder;
    /// cards/mastery are template placeholders.</summary>
    internal static class ZedHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003031");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "zed",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ZED_SHADOWS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003032"),
                        SummaryZh = "布置影分身（上限2个），影分身会重复他的攻击造成额外伤害。",
                        SummaryEn = "Places shadows (max 2) that repeat his attacks for bonus damage.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ZED_SHADOW_SWAP",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003033"),
                        SummaryZh = "与影分身互换位置，突进收割或脱离险境。",
                        SummaryEn = "Swaps places with a shadow to dive in for the kill or slip out of danger.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ZED_DEATH_MARK",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003034"),
                        SummaryZh = "给目标打上印记，记录窗口内造成的伤害，印记引爆时按记录伤害追加结算。",
                        SummaryEn = "Marks a target and records damage dealt during the window; the mark then detonates for a share of the recorded damage.",
                    },
                },
            });
        }
    }
}

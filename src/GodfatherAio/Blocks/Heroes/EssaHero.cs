using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Essa Sin/Absolution model (pure logic). Documented core only:
    /// blade strikes build Sin, 12 stacks unleash Absolution and
    /// extend the fight (design-merged-content.md §2, data/heroes.json;
    /// role TOP/MID is inferred-original, user veto pending).
    /// Everything else here is original design: critical strikes build
    /// extra Sin, a flurry builds Sin faster on a cooldown, Absolution
    /// spends all Sin for a damage/sustain window plus fight
    /// extension, and takedowns during Absolution extend it further
    /// (capped). Numbers are designed defaults for user veto; battle
    /// hooks are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class EssaSin
    {
        public const int MaxSin = 12;
        public const int AbsolutionRounds = 3;
        public const int AbsolutionFightExtensionRounds = 2;
        public const int AbsolutionDamagePercent = 15;
        public const int AbsolutionSustainPercent = 10;
        public const int MaxAbsolutionExtensionRounds = 3;
        public const int FlurrySinGain = 3;
        public const int FlurryCooldownRounds = 3;

        public int Sin { get; private set; }
        public bool AbsolutionReady { get { return Sin >= MaxSin; } }
        public bool InAbsolution { get; private set; }
        public int AbsolutionRoundsLeft { get; private set; }
        public int FlurryCooldownRoundsLeft { get; private set; }
        private int _extensionRoundsUsed;

        /// <summary>Blade strike builds Sin; a critical strike builds
        /// one extra (designed default). Capped at MaxSin.</summary>
        public void OnBladeStrike(bool critical)
        {
            Sin = Math.Min(MaxSin, Sin + (critical ? 2 : 1));
        }

        /// <summary>Calamity flurry: a burst of strikes building Sin
        /// faster, on cooldown. Returns Sin gained, or -1 on
        /// cooldown.</summary>
        public int TryFlurry()
        {
            if (FlurryCooldownRoundsLeft > 0) return -1;
            FlurryCooldownRoundsLeft = FlurryCooldownRounds;
            int before = Sin;
            Sin = Math.Min(MaxSin, Sin + FlurrySinGain);
            return Sin - before;
        }

        /// <summary>Unleash Absolution at full Sin: spends all stacks,
        /// opens the damage/sustain window and extends the fight.
        /// Returns the fight-extension rounds, or -1 when Sin is not
        /// full or Absolution is already active.</summary>
        public int TryAbsolution()
        {
            if (!AbsolutionReady || InAbsolution) return -1;
            Sin = 0;
            InAbsolution = true;
            AbsolutionRoundsLeft = AbsolutionRounds;
            _extensionRoundsUsed = 0;
            return AbsolutionFightExtensionRounds;
        }

        public int DamageBonusPercent()
        {
            return InAbsolution ? AbsolutionDamagePercent : 0;
        }

        public int SustainPercent()
        {
            return InAbsolution ? AbsolutionSustainPercent : 0;
        }

        /// <summary>Takedown during Absolution extends the window by
        /// one round, capped. Returns false outside Absolution or at
        /// the extension cap.</summary>
        public bool OnTakedown()
        {
            if (!InAbsolution) return false;
            if (_extensionRoundsUsed >= MaxAbsolutionExtensionRounds)
                return false;
            _extensionRoundsUsed++;
            AbsolutionRoundsLeft++;
            return true;
        }

        /// <summary>Advance one round; Absolution and flurry cooldown
        /// tick down.</summary>
        public void TickRound()
        {
            if (InAbsolution)
            {
                AbsolutionRoundsLeft--;
                if (AbsolutionRoundsLeft <= 0)
                {
                    InAbsolution = false;
                    AbsolutionRoundsLeft = 0;
                }
            }
            if (FlurryCooldownRoundsLeft > 0) FlurryCooldownRoundsLeft--;
        }
    }

    /// <summary>Essa （厄萨）, top/mid light warrior (roles inferred).
    /// Fieldable via HeroBuilder; cards/mastery are template
    /// placeholders.</summary>
    internal static class EssaHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003205");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "essa",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ESSA_BLADE_OF_SIN",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003206"),
                        SummaryZh = "剑锋命中积累罪业，暴击额外积累一层；罪业上限十二层。",
                        SummaryEn = "Blade strikes build Sin, critical strikes build one extra; Sin caps at twelve stacks.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ESSA_CALAMITY_FLURRY",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003207"),
                        SummaryZh = "厄刃连斩快速积累罪业，有冷却时间。",
                        SummaryEn = "A flurry of calamity strikes builds Sin quickly, on a cooldown.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ESSA_ABSOLUTION",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003208"),
                        SummaryZh = "罪业叠满十二层后释放大赦：消耗全部罪业，延长交战并获得伤害与续航加成；期间参与击杀可进一步延长大赦（有上限）。",
                        SummaryEn = "At twelve Sin, unleash Absolution: spend all Sin, extend the fight, and gain damage and sustain; takedowns during Absolution extend it further (capped).",
                    },
                },
            });
        }
    }
}

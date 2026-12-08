using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Thresh soul / hook / lantern model (pure logic). Collected
    /// souls grow his defences with diminishing returns; the hook
    /// opens fights (and can pull an ally in), the lantern rescues
    /// an ally with a shield. Numbers are designed defaults for
    /// user veto; battle hooks that would call this model are not
    /// confirmed yet.
    /// </summary>
    internal sealed class ThreshSouls
    {
        public const int HookCooldownRounds = 3;
        public const int LanternCooldownRounds = 4;
        public const int LanternShieldPercent = 15;
        public const int MaxSoulBonus = 40;

        public int Souls { get; private set; }
        public int HookCooldownLeft { get; private set; }
        public int LanternCooldownLeft { get; private set; }
        public bool HookReady { get { return HookCooldownLeft <= 0; } }
        public bool LanternReady { get { return LanternCooldownLeft <= 0; } }

        public void OnSoulCollected(int amount)
        {
            if (amount > 0) Souls += amount;
        }

        /// <summary>Flat defence bonus from souls: 1 per soul for the
        /// first 20, 1 per 2 souls after, capped (designed defaults).</summary>
        public int SoulDefenceBonus
        {
            get
            {
                int bonus = Souls <= 20
                    ? Souls
                    : 20 + (Souls - 20) / 2;
                return Math.Min(MaxSoulBonus, bonus);
            }
        }

        /// <summary>Throw the hook. Returns false on cooldown.</summary>
        public bool TryHook()
        {
            if (!HookReady) return false;
            HookCooldownLeft = HookCooldownRounds;
            return true;
        }

        /// <summary>Throw the rescue lantern. Returns the shield
        /// percent granted to the rescued ally, or -1 on cooldown.</summary>
        public int TryLantern()
        {
            if (!LanternReady) return -1;
            LanternCooldownLeft = LanternCooldownRounds;
            return LanternShieldPercent;
        }

        public void TickRound()
        {
            if (HookCooldownLeft > 0) HookCooldownLeft--;
            if (LanternCooldownLeft > 0) LanternCooldownLeft--;
        }
    }

    /// <summary>Thresh （锤石）, support. Fieldable via HeroBuilder;
    /// cards/mastery are template placeholders.</summary>
    internal static class ThreshHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003027");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "thresh",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_THRESH_SOULS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003028"),
                        SummaryZh = "收集阵亡单位的灵魂成长防御，灵魂越多收益递减。",
                        SummaryEn = "Collects souls from fallen units to grow his defences, with diminishing returns.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_THRESH_HOOK",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003029"),
                        SummaryZh = "出钩命中开战，并可把一名队友拉入战场跟进。",
                        SummaryEn = "Hooks an enemy to start the fight and can pull an ally in to follow up.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_THRESH_LANTERN",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003030"),
                        SummaryZh = "抛出引魂灯救援队友，为其提供护盾并拉回安全位置。",
                        SummaryEn = "Throws his lantern to rescue an ally, shielding them and pulling them to safety.",
                    },
                },
            });
        }
    }
}

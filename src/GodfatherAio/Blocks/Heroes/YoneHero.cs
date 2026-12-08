using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Yone steel/spirit model (pure logic). Steel strikes stack to
    /// two, arming a tornado engage. In spirit form he records the
    /// damage he deals; returning settles a share of it as true
    /// damage. His damage is mixed physical/magical. Crit rule
    /// (design crit exceptions): steel strikes and the tornado may
    /// crit. Numbers are designed defaults for user veto; battle
    /// hooks are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class YoneSteel
    {
        public const int MaxSteelStacks = 2;
        public const int SpiritRounds = 3;
        public const int ReturnTrueDamagePercent = 25;
        public const int MagicalSharePercent = 50;

        public int SteelStacks { get; private set; }
        public bool TornadoReady { get { return SteelStacks >= MaxSteelStacks; } }
        public bool InSpirit { get; private set; }
        public int SpiritRoundsLeft { get; private set; }
        public int RecordedDamage { get; private set; }

        public void OnSteelHit()
        {
            SteelStacks = Math.Min(MaxSteelStacks, SteelStacks + 1);
        }

        /// <summary>Engage with the tornado, spending both steel
        /// stacks. Returns false when not armed.</summary>
        public bool TryTornadoEngage()
        {
            if (!TornadoReady) return false;
            SteelStacks = 0;
            return true;
        }

        public void EnterSpirit()
        {
            InSpirit = true;
            SpiritRoundsLeft = SpiritRounds;
            RecordedDamage = 0;
        }

        /// <summary>Record damage dealt while in spirit form (ignored
        /// outside it).</summary>
        public void RecordDamage(int amount)
        {
            if (InSpirit && amount > 0) RecordedDamage += amount;
        }

        /// <summary>Return to his body, settling the recorded damage:
        /// returns the true damage dealt on return.</summary>
        public int ReturnFromSpirit()
        {
            if (!InSpirit) return 0;
            InSpirit = false;
            SpiritRoundsLeft = 0;
            int settled = RecordedDamage * ReturnTrueDamagePercent / 100;
            RecordedDamage = 0;
            return settled;
        }

        /// <summary>Advance one round; spirit form auto-returns when
        /// it expires, settling recorded damage the same way.</summary>
        public int TickRound()
        {
            if (!InSpirit) return 0;
            SpiritRoundsLeft--;
            return SpiritRoundsLeft <= 0 ? ReturnFromSpirit() : 0;
        }

        /// <summary>Mixed-damage split: magical share of a hit, the
        /// rest is physical (designed default).</summary>
        public static int MagicalPortion(int totalDamage)
        {
            return Math.Max(0, totalDamage) * MagicalSharePercent / 100;
        }
    }

    /// <summary>Yone （永恩）, mid/top light warrior. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class YoneHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003121");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "yone",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_YONE_STEEL",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003122"),
                        SummaryZh = "双刀混伤，剑势叠满两层后可释放旋风突进开战；剑势与旋风均可暴击。",
                        SummaryEn = "Mixed-damage twin blades; two steel stacks arm a tornado engage. Steel strikes and the tornado can crit.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_YONE_SPIRIT_FORM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003123"),
                        SummaryZh = "灵体出窍数回合，期间记录造成的伤害，回归本体时以真实伤害结算。",
                        SummaryEn = "Leaves his body for a few rounds, recording damage dealt; on return it settles as true damage.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_YONE_FATE_SEALED",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003124"),
                        SummaryZh = "突进斩击一条直线上的敌人并将其击飞聚拢。",
                        SummaryEn = "Dashes through enemies in a line, knocking them up and gathering them together.",
                    },
                },
            });
        }
    }
}

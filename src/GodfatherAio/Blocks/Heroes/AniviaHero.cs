using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Anivia rebirth model (pure logic). Lethal damage turns her into
    /// an egg for a few rounds; if the egg survives she revives at
    /// partial HP, if it is destroyed the rebirth goes on a long
    /// cooldown. Chilled targets take bonus Frostbite damage. Numbers
    /// are designed defaults for user veto; battle hooks that would
    /// call this model are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class AniviaRebirth
    {
        public const int EggRounds = 2;
        public const int ReviveHpPercent = 50;
        public const int RebirthCooldownRounds = 10;
        public const int ChilledBonusPercent = 50;

        public bool InEgg { get; private set; }
        public int EggRoundsLeft { get; private set; }
        public int CooldownRoundsLeft { get; private set; }
        public bool RebirthReady { get { return !InEgg && CooldownRoundsLeft <= 0; } }

        /// <summary>Lethal damage: enter egg form instead of dying.
        /// Returns false (she dies) when rebirth is on cooldown.</summary>
        public bool OnLethalDamage()
        {
            if (!RebirthReady) return false;
            InEgg = true;
            EggRoundsLeft = EggRounds;
            return true;
        }

        /// <summary>Egg destroyed before hatching: death, and the
        /// rebirth cooldown starts.</summary>
        public void OnEggDestroyed()
        {
            InEgg = false;
            EggRoundsLeft = 0;
            CooldownRoundsLeft = RebirthCooldownRounds;
        }

        /// <summary>Advance one round. Returns the HP percent she
        /// revives with when the egg hatches this round, else 0.</summary>
        public int TickRound()
        {
            if (CooldownRoundsLeft > 0) CooldownRoundsLeft--;
            if (!InEgg) return 0;
            EggRoundsLeft--;
            if (EggRoundsLeft > 0) return 0;
            InEgg = false;
            CooldownRoundsLeft = RebirthCooldownRounds;
            return ReviveHpPercent;
        }

        /// <summary>Frostbite bonus damage percent against a chilled
        /// target (designed default).</summary>
        public static int FrostbiteBonusPercent(bool targetChilled)
        {
            return targetChilled ? ChilledBonusPercent : 0;
        }
    }

    /// <summary>Anivia （艾尼维亚）, four-role magician. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class AniviaHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003101");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "anivia",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ANIVIA_REBIRTH",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003102"),
                        SummaryZh = "受到致命伤害时化为冰蛋，冰蛋存活两回合后以半血涅槃重生；冰蛋被击碎则进入长冷却。",
                        SummaryEn = "Lethal damage turns her into an egg; if it survives two rounds she revives at half HP. A destroyed egg starts a long cooldown.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ANIVIA_ICE_WALL",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003103"),
                        SummaryZh = "竖起冰墙分割战场，阻断敌方走位与支援路线。",
                        SummaryEn = "Raises an ice wall that splits the field and cuts off enemy movement and reinforcement routes.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_ANIVIA_GLACIAL_STORM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003104"),
                        SummaryZh = "召唤极寒风暴持续消耗并冰冻敌人，被冰冻的目标受到霜寒刺骨的额外伤害。",
                        SummaryEn = "Summons a glacial storm that drains and chills enemies; chilled targets take bonus Frostbite damage.",
                    },
                },
            });
        }
    }
}

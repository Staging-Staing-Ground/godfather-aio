using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Ahri spirit-charge model (pure logic). Orb hits and Charm hits
    /// bank spirit charges (cap 3); spending a charge fuels a pursuit
    /// dash. Charm also arms a short engage window. Numbers are
    /// designed defaults for user veto; battle hooks that would call
    /// this model are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class AhriSpiritCharges
    {
        public const int MaxCharges = 3;
        public const int CharmWindowRounds = 2;

        public int Charges { get; private set; }
        public int CharmRoundsLeft { get; private set; }
        public bool CharmActive { get { return CharmRoundsLeft > 0; } }

        public void OnOrbHit() { Gain(1); }

        public void OnCharmHit()
        {
            Gain(1);
            CharmRoundsLeft = CharmWindowRounds;
        }

        /// <summary>Spend one charge to dash in pursuit. Returns false
        /// (and spends nothing) when no charge is banked.</summary>
        public bool TrySpendForPursuit()
        {
            if (Charges <= 0) return false;
            Charges--;
            return true;
        }

        /// <summary>Pursuit damage bonus percent from banked charges:
        /// +5% per charge, designed default.</summary>
        public int PursuitBonusPercent { get { return Charges * 5; } }

        public void TickRound()
        {
            if (CharmRoundsLeft > 0) CharmRoundsLeft--;
        }

        private void Gain(int amount)
        {
            Charges = Math.Min(MaxCharges, Charges + amount);
        }
    }

    /// <summary>Ahri （阿狸）, mid magician. Fieldable via HeroBuilder;
    /// cards/mastery are template placeholders (see HeroBuilder).</summary>
    internal static class AhriHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003003");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "ahri",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_AHRI_SPIRIT_CHARGES",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003004"),
                        SummaryZh = "宝珠或魅惑命中时积攒灵魄充能（上限3层），消耗充能可突进追击。",
                        SummaryEn = "Orb and Charm hits bank spirit charges (max 3); spend a charge to dash in pursuit.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_AHRI_CHARM",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003005"),
                        SummaryZh = "魅惑一名敌人并打开短暂的开战窗口，命中时积攒一层灵魄充能。",
                        SummaryEn = "Charms an enemy, opening a brief engage window, and banks a spirit charge on hit.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_AHRI_SPIRIT_RUSH",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003006"),
                        SummaryZh = "消耗灵魄充能连续突进，追击残血目标；充能越多追击伤害越高。",
                        SummaryEn = "Spends spirit charges on repeated dashes to run down wounded targets; more charges, more pursuit damage.",
                    },
                },
            });
        }
    }
}

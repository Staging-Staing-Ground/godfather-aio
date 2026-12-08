using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Kai'Sa plasma model (pure logic). Hits stack plasma on a
    /// target (cap 5); Void Seeker applies two stacks at range; a
    /// full stack ruptures for missing-HP bonus damage and marks the
    /// target for a Killer Instinct dash. Numbers are designed
    /// defaults for user veto; battle hooks are not confirmed yet
    /// (see README unknowns).
    /// </summary>
    internal sealed class KaisaPlasma
    {
        public const int MaxStacks = 5;
        public const int VoidSeekerStacks = 2;
        public const int RuptureMissingHpBonusPercent = 20;

        public int Stacks { get; private set; }
        public bool TargetMarked { get { return Stacks > 0; } }
        public bool ReadyToRupture { get { return Stacks >= MaxStacks; } }

        public void OnHit() { Add(1); }

        public void OnVoidSeekerHit() { Add(VoidSeekerStacks); }

        /// <summary>Rupture a full plasma stack: bonus damage percent
        /// scaling with the target's missing HP, then stacks reset.
        /// Returns 0 (and keeps stacks) when not full.</summary>
        public int Rupture(int targetHpPercent)
        {
            if (!ReadyToRupture) return 0;
            int missing = 100 - Math.Max(0, Math.Min(100, targetHpPercent));
            Stacks = 0;
            return missing * RuptureMissingHpBonusPercent / 100;
        }

        /// <summary>Killer Instinct: dash to a plasma-marked target,
        /// gaining a shield. Returns the shield percent of max HP,
        /// or 0 when no target is marked.</summary>
        public int KillerInstinctShieldPercent()
        {
            return TargetMarked ? 15 : 0;
        }

        private void Add(int amount)
        {
            Stacks = Math.Min(MaxStacks, Stacks + amount);
        }
    }

    /// <summary>Kai'Sa （卡莎）, ADC shooter. Fieldable via HeroBuilder;
    /// cards/mastery are template placeholders.</summary>
    internal static class KaisaHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003113");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "kaisa",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAISA_PLASMA",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003114"),
                        SummaryZh = "攻击为目标叠加电浆（上限5层），叠满后引爆并按目标已损失生命增伤。",
                        SummaryEn = "Attacks stack plasma on a target (max 5); a full stack ruptures with missing-HP bonus damage.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAISA_VOID_SEEKER",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003115"),
                        SummaryZh = "远程发射虚空索敌，命中时一次叠加两层电浆。",
                        SummaryEn = "Fires Void Seeker at range, applying two plasma stacks on hit.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAISA_KILLER_INSTINCT",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003116"),
                        SummaryZh = "突进到被电浆标记的敌人身边并获得护盾，贴身完成收割。",
                        SummaryEn = "Dashes to a plasma-marked enemy with a shield to finish them up close.",
                    },
                },
            });
        }
    }
}

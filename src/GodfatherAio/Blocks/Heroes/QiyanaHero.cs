using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum QiyanaElement
    {
        None, River, Brush, Rock
    }

    /// <summary>
    /// Qiyana elemental-enchant model (pure logic). She enchants her
    /// blade with one terrain element at a time: river roots, brush
    /// grants stealth, rock executes low-HP targets. Striking spends
    /// the enchant; swapping terrain re-arms it. Her ultimate locks a
    /// terrain zone. Numbers are designed defaults for user veto;
    /// battle hooks are not confirmed yet (see README unknowns).
    /// </summary>
    internal sealed class QiyanaElements
    {
        public const int RiverRootRounds = 1;
        public const int BrushStealthRounds = 1;
        public const int RockExecuteHpPercent = 50;
        public const int RockExecuteBonusPercent = 30;
        public const int UltimateLockRounds = 2;

        public QiyanaElement Enchant { get; private set; }
        public bool HasEnchant { get { return Enchant != QiyanaElement.None; } }
        public int TerrainLockRoundsLeft { get; private set; }

        /// <summary>Enchant the blade from nearby terrain. Re-enchanting
        /// with a different element is the terrain swap.</summary>
        public void EnchantWith(QiyanaElement element)
        {
            Enchant = element;
        }

        /// <summary>Strike with the enchanted blade, spending the
        /// enchant. Returns the bonus damage percent for this strike
        /// (rock execute scaling only; river/brush pay in control and
        /// stealth, see below).</summary>
        public int Strike(int targetHpPercent)
        {
            int bonus = 0;
            if (Enchant == QiyanaElement.Rock &&
                targetHpPercent <= RockExecuteHpPercent)
            {
                int missing = 100 - Math.Max(0, Math.Min(100, targetHpPercent));
                bonus = missing * RockExecuteBonusPercent / 100;
            }
            Enchant = QiyanaElement.None;
            return bonus;
        }

        public int RootRoundsOnStrike
        {
            get { return Enchant == QiyanaElement.River ? RiverRootRounds : 0; }
        }

        public int StealthRoundsOnStrike
        {
            get { return Enchant == QiyanaElement.Brush ? BrushStealthRounds : 0; }
        }

        /// <summary>Ultimate: shockwave locks the terrain zone for a
        /// few rounds.</summary>
        public void CastUltimate()
        {
            TerrainLockRoundsLeft = UltimateLockRounds;
        }

        public void TickRound()
        {
            if (TerrainLockRoundsLeft > 0) TerrainLockRoundsLeft--;
        }
    }

    /// <summary>Qiyana （奇亚娜）, mid/jungle assassin. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class QiyanaHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003105");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "qiyana",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_QIYANA_ELEMENTAL_ENCHANT",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003106"),
                        SummaryZh = "从河流、草丛或岩石地形中汲取元素附魔武器，切换地形即可更换附魔。",
                        SummaryEn = "Draws an element from river, brush or rock terrain to enchant her blade; swapping terrain swaps the enchant.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_QIYANA_TERRAIN_BLADE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003107"),
                        SummaryZh = "挥出附魔之刃：河流禁锢、草丛隐身、岩石对残血目标增伤，挥击后消耗附魔。",
                        SummaryEn = "Strikes with the enchanted blade: river roots, brush stealths, rock deals bonus damage to wounded targets. The strike spends the enchant.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_QIYANA_SUPREME_DISPLAY",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003108"),
                        SummaryZh = "释放冲击波封锁一片地形区域，区域内的敌人被眩晕并受到爆发伤害。",
                        SummaryEn = "Unleashes a shockwave that locks down a terrain zone, stunning enemies inside it for burst damage.",
                    },
                },
            });
        }
    }
}

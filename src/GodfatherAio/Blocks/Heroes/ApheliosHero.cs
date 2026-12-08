using System;
using System.Collections.Generic;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum ApheliosWeapon
    {
        Calibrum,   // 通碧 long-range rifle
        Severum,    // 断魄 lifesteal pistol
        Gravitum,   // 坠明 gravity cannon
        Infernum,   // 荧焰 flamethrower
        Crescendum, // 折镜 white blade / chakrams
    }

    /// <summary>
    /// Aphelios arsenal model (pure logic). Five weapons rotate in a
    /// fixed queue; the main/offhand pair shares one ammo pool, and
    /// when it runs dry the main weapon rotates to the back of the
    /// queue and the offhand takes over. The white blade (Crescendum)
    /// stacks chakrams that add bonus damage. Numbers are designed
    /// defaults for user veto; battle hooks are not confirmed yet
    /// (see README unknowns).
    /// </summary>
    internal sealed class ApheliosArsenal
    {
        public const int PairAmmo = 50;
        public const int MaxChakrams = 6;
        public const int ChakramBonusPercentEach = 4;

        private readonly Queue<ApheliosWeapon> _queue =
            new Queue<ApheliosWeapon>(new[]
            {
                ApheliosWeapon.Gravitum,
                ApheliosWeapon.Infernum,
                ApheliosWeapon.Crescendum,
            });

        public ApheliosWeapon Main { get; private set; } = ApheliosWeapon.Calibrum;
        public ApheliosWeapon Offhand { get; private set; } = ApheliosWeapon.Severum;
        public int Ammo { get; private set; } = PairAmmo;
        public int Chakrams { get; private set; }

        public int ChakramBonusPercent
        {
            get { return Chakrams * ChakramBonusPercentEach; }
        }

        /// <summary>Fire the main weapon once, spending shared pair
        /// ammo. Emptying the pool rotates the pair: main goes to the
        /// back of the queue, offhand becomes main, next queued weapon
        /// becomes offhand, ammo refills. Returns true on rotation.</summary>
        public bool Fire()
        {
            if (Main == ApheliosWeapon.Crescendum)
                Chakrams = Math.Min(MaxChakrams, Chakrams + 1);
            Ammo--;
            if (Ammo > 0) return false;
            _queue.Enqueue(Main);
            Main = Offhand;
            Offhand = _queue.Dequeue();
            Ammo = PairAmmo;
            if (Main != ApheliosWeapon.Crescendum) Chakrams = 0;
            return true;
        }

        /// <summary>Swap main and offhand weapons (shared ammo pool is
        /// unchanged).</summary>
        public void Swap()
        {
            ApheliosWeapon tmp = Main;
            Main = Offhand;
            Offhand = tmp;
            if (Main != ApheliosWeapon.Crescendum) Chakrams = 0;
        }
    }

    /// <summary>Aphelios （厄斐琉斯）, ADC shooter. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class ApheliosHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003117");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "aphelios",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_APHELIOS_WEAPON_ROTATION",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003118"),
                        SummaryZh = "五种武器按固定顺序轮转，主副武器共享弹药，弹药耗尽时自动换枪。",
                        SummaryEn = "Five weapons rotate in a fixed queue; the main/offhand pair shares ammo and rotates when it runs dry.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_APHELIOS_CHAKRAMS",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003119"),
                        SummaryZh = "白刀折镜攻击时积累飞轮，飞轮越多额外伤害越高。",
                        SummaryEn = "The white blade stacks chakrams as it attacks; more chakrams mean more bonus damage.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_APHELIOS_MOONFALL",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003120"),
                        SummaryZh = "向前发射月光并以当前主武器引爆命中的所有敌人。",
                        SummaryEn = "Fires moonlight forward and detonates it on every enemy hit with the current main weapon.",
                    },
                },
            });
        }
    }
}

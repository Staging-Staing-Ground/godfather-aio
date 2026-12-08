using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum HeroResourceKind
    {
        None, Ammo, Stacks, Form, Bond, Terrain, Stealth, Souls, Transform
    }

    /// <summary>One merged-content hero as data. Mechanics live in per-hero
    /// builders; unimplemented heroes are registry-only and are never
    /// injected into any pool (no stub heroes in BP).</summary>
    internal sealed class HeroEntry
    {
        public string Slug;
        public string Key;            // setting key, e.g. AIO_HERO_JANNA
        public string NameZh;
        public string NameEn;
        public HeroRoleFlags Roles;
        public HeroRoleFlags PrimaryRole; // template-matching preference
        public HeroClassTypes ClassType;
        public HeroResourceKind Resource;
        public string SummaryZh;      // original wording, mechanic parity only
        public string SummaryEn;
        public bool Implemented;      // true only when a builder exists
        public string Toggle { get { return HeroesOptions.HeroToggle(Slug); } }
        public string ExclusiveItemId { get { return "aio.exclusive." + Slug; } }
        public string PortraitPath { get { return "Texture/heroes/" + Slug + ".png"; } }
    }

    internal static class HeroRegistry
    {
        // Order follows data/heroes.json. Roles for shuangjin/essa are
        // inferred-original (flagged in design, user veto pending).
        public static readonly HeroEntry[] All =
        {
            E("shuangjin", "霜烬", "Shuangjin", HeroRoleFlags.Top | HeroRoleFlags.Jug,
              HeroClassTypes.Warrior, HeroResourceKind.Transform,
              "坦克守护与刺客爆发之间切换，护甲成长提高变身收益。",
              "Shifts between tank protection and assassin burst; armor growth feeds the transformation.", true),
            E("essa", "厄萨", "Essa", HeroRoleFlags.Top | HeroRoleFlags.Mid,
              HeroClassTypes.LightWarrior, HeroResourceKind.Stacks,
              "剑锋积累罪业，叠满后释放大赦并延长交战。",
              "Blade strikes build Sin; at full stacks, Absolution extends the fight.", true),
            E("aphelios", "厄斐琉斯", "Aphelios", HeroRoleFlags.Adc,
              HeroClassTypes.Shooter, HeroResourceKind.Ammo,
              "五种武器轮转，刀组共享弹药，白刀积累飞轮。",
              "Five rotating weapons with shared pair ammo; the white blade stacks chakrams.", true),
            E("yone", "永恩", "Yone", HeroRoleFlags.Mid | HeroRoleFlags.Top,
              HeroClassTypes.LightWarrior, HeroResourceKind.Stacks,
              "先蓄剑势再突进开战，双刀混伤，回归时结算真实伤害。",
              "Builds steel, engages, deals mixed damage, and settles true damage on spirit return.", true,
              HeroRoleFlags.Mid),
            E("ahri", "阿狸", "Ahri", HeroRoleFlags.Mid,
              HeroClassTypes.Magician, HeroResourceKind.Stacks,
              "宝珠消耗、魅惑开战，灵魄充能支持连续追击。",
              "Orb poke and Charm engage; spirit charges sustain pursuit.", true),
            E("pyke", "派克", "Pyke", HeroRoleFlags.Sup,
              HeroClassTypes.Assassin, HeroResourceKind.None,
              "钩取后排、追击眩晕，以穿甲抬高斩杀线。",
              "Hooks backliners, chases with a stun, and raises the execute line through penetration.", true),
            E("kindred", "千珏", "Kindred", HeroRoleFlags.Jug,
              HeroClassTypes.Shooter, HeroResourceKind.Stacks,
              "标记猎物与入侵野区积累印记，羊灵生息争取反击时间。",
              "Marked prey and invasions stack marks; Lamb's Respite buys counterplay time.", true),
            E("jhin", "烬", "Jhin", HeroRoleFlags.Adc,
              HeroClassTypes.Shooter, HeroResourceKind.Ammo,
              "暴击属性转化为攻击力，手雷弹跳，第四发完成收割。",
              "Critical stats convert to attack; grenades bounce and the fourth shot finishes.", true),
            E("camille", "卡蜜尔", "Camille", HeroRoleFlags.Top,
              HeroClassTypes.LightWarrior, HeroResourceKind.None,
              "物理一踢与真实二踢，锁定孤立核心持续追击。",
              "Physical first kick, true-damage second kick, focused pursuit of an isolated target.", true),
            E("kayn", "凯隐", "Kayn", HeroRoleFlags.Jug,
              HeroClassTypes.Assassin, HeroResourceKind.Form,
              "常规、红凯、蓝凯三形态，通过交战选择续航或爆发。",
              "Base, Rhaast and Shadow Assassin forms; combat growth chooses sustain or burst.", true),
            E("thresh", "锤石", "Thresh", HeroRoleFlags.Sup,
              HeroClassTypes.Support, HeroResourceKind.Souls,
              "钩中开战并拉入队友，收集灵魂成长，引魂救援队友。",
              "Hook engage that pulls an ally in, soul growth, and a rescue lantern.", true),
            E("zed", "劫", "Zed", HeroRoleFlags.Mid,
              HeroClassTypes.Assassin, HeroResourceKind.Stacks,
              "布置影分身，记录伤害并引爆印记。",
              "Places shadows, records damage, and detonates the mark.", true),
            E("evelynn", "伊芙琳", "Evelynn", HeroRoleFlags.Jug,
              HeroClassTypes.Assassin, HeroResourceKind.Stealth,
              "仅打野，地图隐身引诱后现身处理残血；侦查灯为反制手段。",
              "Jungle only with map stealth and Allure; the recon lamp is the counterplay.", true),
            E("anivia", "艾尼维亚", "Anivia", HeroRoleFlags.Top | HeroRoleFlags.Mid | HeroRoleFlags.Adc | HeroRoleFlags.Sup,
              HeroClassTypes.Magician, HeroResourceKind.Form,
              "冰墙分割战场、风暴消耗，化蛋后等待涅槃重生。",
              "Ice wall divides the field, storm poke, and an egg rebirth.", true),
            E("qiyana", "奇亚娜", "Qiyana", HeroRoleFlags.Mid | HeroRoleFlags.Jug,
              HeroClassTypes.Assassin, HeroResourceKind.Terrain,
              "元素连招与地形切换，大招封锁地形区域。",
              "Elemental combos, terrain swaps, and a terrain-locking ultimate.", true),
            E("viego", "佛耶戈", "Viego", HeroRoleFlags.Jug,
              HeroClassTypes.LightWarrior, HeroResourceKind.Souls,
              "拾取灵魂切换七把剑，并刷新核心斩击。",
              "Claims souls to switch seven swords and refresh his core strike.", true),
            E("kaisa", "卡莎", "Kai'Sa", HeroRoleFlags.Adc,
              HeroClassTypes.Shooter, HeroResourceKind.Stacks,
              "电浆叠层、虚空索敌，猎手本能突进收割。",
              "Plasma stacks, Void Seeker poke, and a Killer Instinct dash.", true),
            E("janna", "迦娜", "Janna", HeroRoleFlags.Sup,
              HeroClassTypes.Support, HeroResourceKind.Bond,
              "顺风绑定一名队友并立即降低其技能牌费用，风系技能保护友军。",
              "Tailwind binds an ally and discounts their skill cards; wind abilities protect allies.", true),
        };

        private static HeroEntry E(string slug, string zh, string en, HeroRoleFlags roles,
            HeroClassTypes cls, HeroResourceKind res, string sumZh, string sumEn, bool impl,
            HeroRoleFlags primary = HeroRoleFlags.None)
        {
            return new HeroEntry
            {
                Slug = slug,
                Key = "AIO_HERO_" + slug.ToUpperInvariant(),
                NameZh = zh,
                NameEn = en,
                Roles = roles,
                PrimaryRole = primary != HeroRoleFlags.None ? primary : LowestRole(roles),
                ClassType = cls,
                Resource = res,
                SummaryZh = sumZh,
                SummaryEn = sumEn,
                Implemented = impl,
            };
        }

        private static HeroRoleFlags LowestRole(HeroRoleFlags roles)
        {
            foreach (HeroRoleFlags flag in new[]
                     {
                         HeroRoleFlags.Top, HeroRoleFlags.Mid, HeroRoleFlags.Jug,
                         HeroRoleFlags.Adc, HeroRoleFlags.Sup,
                     })
            {
                if ((roles & flag) != 0) return flag;
            }
            return HeroRoleFlags.None;
        }

        public static HeroEntry Find(string slug)
        {
            foreach (HeroEntry h in All)
                if (h.Slug == slug) return h;
            return null;
        }

        /// <summary>Slugs whose unit setting actually registered this
        /// session. Pool exclusion admits only these, so a hero whose
        /// template was missing never leaves a dangling pool key.</summary>
        private static readonly HashSet<string> Registered = new HashSet<string>();

        public static void MarkRegistered(string slug)
        {
            if (slug != null) Registered.Add(slug);
        }

        public static bool IsRegistered(string slug)
        {
            return slug != null && Registered.Contains(slug);
        }

        public static bool IsEnabled(HeroEntry hero)
        {
            return hero != null && HeroesOptions.HeroOn(hero.Slug);
        }

        /// <summary>Registry sanity: unique slugs/keys, roles set, ZH text
        /// present (ZH is the source language; missing ZH is an error).</summary>
        public static List<string> Validate()
        {
            var errors = new List<string>();
            var slugs = new HashSet<string>();
            var keys = new HashSet<string>();
            foreach (HeroEntry h in All)
            {
                if (!slugs.Add(h.Slug)) errors.Add("duplicate slug " + h.Slug);
                if (!keys.Add(h.Key)) errors.Add("duplicate key " + h.Key);
                if (h.Roles == HeroRoleFlags.None) errors.Add(h.Slug + ": no roles");
                if (string.IsNullOrEmpty(h.NameZh) || string.IsNullOrEmpty(h.SummaryZh))
                    errors.Add(h.Slug + ": missing ZH text");
                if (string.IsNullOrEmpty(h.NameEn) || string.IsNullOrEmpty(h.SummaryEn))
                    errors.Add(h.Slug + ": missing EN text");
            }
            if (All.Length != 18) errors.Add("expected 18 heroes, got " + All.Length);
            return errors;
        }

        /// <summary>
        /// Disabled-hero pool exclusion (design §2.1): a toggled-off or
        /// unimplemented AIO hero must not appear in the player pool, the
        /// jungle, or opponent BP. The official surface we can reach
        /// without Harmony is ActiveHeroBatchSettingObject.heroKeys (the
        /// season hero batches), so exclusion is enforced there: enabled
        /// + implemented hero keys are added to every batch, all other
        /// AIO keys are removed. Saved mastery is untouched (it lives on
        /// the athlete/save, not in the batch), matching the 5.45 rule.
        /// Whether BP/jungle pools derive solely from these batches is an
        /// API unknown to verify in-game; if they read the unit registry
        /// directly, a Compat/Harmony filter will be needed later.
        /// </summary>
        public static void ApplyPoolExclusion(SettingObjectLoadedContext context)
        {
            if (context == null) return;
            try
            {
                var wanted = new HashSet<string>();
                foreach (HeroEntry h in All)
                    if (h.Implemented && IsEnabled(h) && IsRegistered(h.Slug)) wanted.Add(h.Key);

                int batches = 0;
                foreach (ActiveHeroBatchSettingObject batch in
                         context.GetObjects<ActiveHeroBatchSettingObject>())
                {
                    batches++;
                    batch.heroKeys.RemoveAll(k =>
                        k != null && k.StartsWith("AIO_HERO_", StringComparison.Ordinal) &&
                        !wanted.Contains(k));
                    foreach (string key in wanted)
                        if (!batch.heroKeys.Contains(key)) batch.heroKeys.Add(key);
                }
                Debug.Log("[GodfatherAIO][Heroes] Pool exclusion applied to " + batches +
                          " hero batches; active AIO heroes: " + wanted.Count + ".");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Heroes] Pool exclusion failed: " + ex.Message);
            }
        }

        /// <summary>Pure helper (self-testable): filter any hero-key list
        /// down to enabled+implemented AIO heroes, keeping vanilla keys.</summary>
        public static List<string> FilterPoolKeys(IEnumerable<string> keys)
        {
            var result = new List<string>();
            foreach (string key in keys)
            {
                bool isAio = key != null &&
                             key.StartsWith("AIO_HERO_", StringComparison.Ordinal);
                if (!isAio) { result.Add(key); continue; }
                foreach (HeroEntry h in All)
                {
                    if (h.Key == key && h.Implemented && IsEnabled(h))
                        result.Add(key);
                }
            }
            return result;
        }
    }
}

using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Traits;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.GameSystem.StatusSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.HeroAbilities
{
    /// <summary>
    /// Phase 7A shared helpers + carrier-status registry for hero ability
    /// effectors. Ability setting objects carry a real
    /// EffectorSettingObject (verified via ILSpy on the game assembly:
    /// HeroAbilitySettingObject : IEffectorSettingObject), so missions
    /// attach directly to each named ability — no carrier unit needed.
    /// Per-hero state (charges, marks, forms, cooldowns) lives in our
    /// own unit statuses, following the Equipment/Traits pattern.
    /// GUID block a10a0007-… is reserved for this phase.
    /// No Harmony, network, process, reflection, or P/Invoke.
    /// </summary>
    internal static class HeroAbilityCommon
    {
        public static string Key(string slug, string part)
        {
            return "STATUS_AIO_HERO_" + slug.ToUpperInvariant() + "_" + part;
        }

        internal sealed class StatusDef
        {
            public string Slug, Part, NameZh, NameEn, DescZh, DescEn;
            public StatusTypes Type;
            // Property contribution per layer (0 = none) + layer cap.
            public Guid PropertyOp;
            public float PerLayer;
            public int Cap;
            public bool Hide;
            public string StatusKey { get { return Key(Slug, Part); } }
        }

        private static StatusDef D(string slug, string part, StatusTypes type,
            string zh, string en, string descZh, string descEn,
            Guid propertyOp = default(Guid), float perLayer = 0f, int cap = 1,
            bool hide = false)
        {
            return new StatusDef
            {
                Slug = slug, Part = part, Type = type, NameZh = zh, NameEn = en,
                DescZh = descZh, DescEn = descEn, PropertyOp = propertyOp,
                PerLayer = perLayer, Cap = cap, Hide = hide,
            };
        }

        private static Guid Atk { get { return LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded; } }
        private static Guid Arm { get { return LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded; } }
        private static Guid Spd { get { return LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded; } }
        private static Guid VulP { get { return LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityPhysical_ExtraAdded; } }

        // One line per status so localization JSON can be generated from
        // this table (see Localization/; ZH is the source language).
        public static readonly StatusDef[] Statuses =
        {
            D("janna","TAILWIND",StatusTypes.Positive,"顺风","Tailwind","迦娜的顺风庇护：获得护盾与速度。","Janna's Tailwind: shield and speed."),
            D("ahri","CHARGES",StatusTypes.Positive,"灵魄充能","Spirit Charges","每层+5攻击，追击时消耗。"," +5 Attack per charge; spent on pursuit.", Atk, 5f, 3),
            D("ahri","CHARMED",StatusTypes.Negative,"魅惑","Charmed","被阿狸魅惑：更易受到伤害。","Charmed by Ahri: takes more damage.", VulP, 0.10f, 1),
            D("anivia","EGG_CD",StatusTypes.Mechanism,"涅槃冷却","Rebirth Cooldown","冰蛋涅槃正在冷却。","Egg rebirth is on cooldown.", hide:true),
            D("anivia","CHILLED",StatusTypes.Negative,"冰冻","Chilled","被艾尼维亚冰冻，承受额外伤害。","Chilled by Anivia; takes bonus damage.", VulP, 0.10f, 3),
            D("aphelios","WEAPON",StatusTypes.Mechanism,"武器轮转","Weapon Rotation","厄斐琉斯当前武器序号。","Aphelios current weapon index.", hide:true),
            D("aphelios","CHAKRAMS",StatusTypes.Positive,"飞轮","Chakrams","每层+4攻击。"," +4 Attack per chakram.", Atk, 4f, 6),
            D("camille","Q_WINDOW",StatusTypes.Mechanism,"第二踢窗口","Second Kick Window","卡蜜尔第二踢窗口已打开。","Camille second-kick window is open.", hide:true),
            D("camille","LOCKED",StatusTypes.Negative,"海克斯最后通牒","Hextech Ultimatum","被卡蜜尔锁定，承受额外伤害。","Locked by Camille; takes bonus damage.", VulP, 0.10f, 1),
            D("essa","SIN",StatusTypes.Positive,"罪业","Sin","每层+2攻击，叠满释放大赦。"," +2 Attack per Sin; full stacks unleash Absolution.", Atk, 2f, 12),
            D("essa","ABSOLUTION",StatusTypes.Positive,"大赦","Absolution","大赦期间攻击与续航提高。","Absolution: damage and sustain up.", Atk, 15f, 1),
            D("evelynn","STEALTH",StatusTypes.Positive,"恶魔魅影","Demon Shade","伊芙琳潜行中，速度提高。","Evelynn is stealthed; speed up.", Spd, 10f, 1),
            D("evelynn","ALLURE",StatusTypes.Negative,"引诱","Allure","被伊芙琳引诱，承受额外伤害。","Allured by Evelynn; takes bonus damage.", VulP, 0.10f, 1),
            D("jhin","SHOTS",StatusTypes.Mechanism,"子弹计数","Shot Counter","烬当前弹仓计数。","Jhin shot counter.", hide:true),
            D("kaisa","PLASMA",StatusTypes.Negative,"电浆","Plasma","电浆叠层，叠满引爆。","Plasma stacks; ruptures at full stacks.", VulP, 0.02f, 5),
            D("kayn","MELEE_PROGRESS",StatusTypes.Mechanism,"暗裔进度","Rhaast Progress","与近战交手积累的暗裔进度。","Rhaast progress from melee combat.", hide:true),
            D("kayn","RANGED_PROGRESS",StatusTypes.Mechanism,"影流进度","Shadow Progress","与远程交手积累的影流进度。","Shadow progress from ranged combat.", hide:true),
            D("kayn","RHAAST",StatusTypes.Positive,"暗裔形态","Rhaast Form","暗裔形态：造成伤害回复生命。","Rhaast form: damage heals.", Arm, 10f, 1),
            D("kayn","SHADOW",StatusTypes.Positive,"影流形态","Shadow Assassin Form","影流形态：现身首击爆发。","Shadow Assassin form: opening burst.", Spd, 10f, 1),
            D("kindred","MARKS",StatusTypes.Positive,"千珏印记","Kindred Marks","每层+2攻击。"," +2 Attack per mark.", Atk, 2f, 15),
            D("kindred","RESPITE",StatusTypes.Positive,"羊灵生息","Lamb's Respite","羊灵生息庇护中。","Protected by Lamb's Respite.", Arm, 15f, 1),
            D("pyke","CHAIN",StatusTypes.Positive,"涌泉之恨连锁","Death From Below Chain","处决连锁中，速度提高。","Execute chain: speed up.", Spd, 10f, 1),
            D("qiyana","ENCHANT_RIVER",StatusTypes.Positive,"河流附魔","River Enchant","河流附魔：命中禁锢。","River enchant: hits root."),
            D("qiyana","ENCHANT_BRUSH",StatusTypes.Positive,"草丛附魔","Brush Enchant","草丛附魔：命中隐身加速。","Brush enchant: hits grant stealth speed.", Spd, 10f, 1),
            D("qiyana","ENCHANT_ROCK",StatusTypes.Positive,"岩石附魔","Rock Enchant","岩石附魔：对残血增伤。","Rock enchant: bonus vs wounded."),
            D("qiyana","ELEMENT_CYCLE",StatusTypes.Mechanism,"元素轮转","Element Cycle","奇亚娜元素轮转计数。","Qiyana element cycle counter.", hide:true),
            D("shuangjin","GROWTH",StatusTypes.Positive,"霜甲成长","Frostplate Growth","每层+1护甲。"," +1 Armor per growth stack.", Arm, 1f, 30),
            D("shuangjin","EMBER_FORM",StatusTypes.Positive,"烬形态","Ember Form","烬形态：爆发提高。","Ember form: burst up.", Atk, 20f, 1),
            D("thresh","SOULS",StatusTypes.Positive,"灵魂","Souls","每层+1护甲。"," +1 Armor per soul.", Arm, 1f, 40),
            D("viego","SOULS",StatusTypes.Positive,"君王之剑","Sovereign's Blade","每层+2攻击。"," +2 Attack per claimed soul.", Atk, 2f, 10),
            D("viego","SWORD",StatusTypes.Mechanism,"七剑轮转","Seven Swords","佛耶戈当前剑序号。","Viego current sword index.", hide:true),
            D("yone","STEEL",StatusTypes.Positive,"剑势","Steel Tempest","剑势叠层，叠满释放旋风。","Steel stacks; full stacks unleash the tornado.", Atk, 3f, 2),
            D("yone","SPIRIT",StatusTypes.Positive,"灵体出窍","Spirit Form","灵体出窍中，记录造成的伤害。","Spirit form: recording damage dealt.", Spd, 10f, 1),
            D("yone","SPIRIT_RECORD",StatusTypes.Mechanism,"灵体记录","Spirit Record","灵体期间记录的伤害。","Damage recorded during spirit form.", hide:true),
            D("zed","SHADOWS",StatusTypes.Positive,"影分身","Living Shadow","每层+5攻击。"," +5 Attack per shadow.", Atk, 5f, 2),
            D("zed","DEATH_MARK",StatusTypes.Negative,"死亡印记","Death Mark","死亡印记记录受到的伤害。","Death Mark records damage taken.", VulP, 0.05f, 1),
            D("zed","MARK_RECORD",StatusTypes.Mechanism,"印记记录","Mark Record","印记窗口内记录的伤害。","Damage recorded in the mark window.", hide:true),
            // Kayn form-choice state (appended; existing GUID indices
            // unchanged). FAVOURED layers: 1 = Rhaast, 2 = Shadow.
            D("kayn","FAVOURED",StatusTypes.Mechanism,"优势形态","Favoured Form","总进度达100时锁定的优势形态。","Favoured form locked at 100 total progress.", hide:true),
            D("kayn","UNFAVOURED_BASELINE",StatusTypes.Mechanism,"劣势进度基线","Unfavoured Baseline","优势形态解锁时劣势侧的进度，劣势侧需在此基础上再积累50点。","Unfavoured progress at favoured unlock; +50 more unlocks it.", hide:true),
            D("kayn","WAIT_ROUNDS",StatusTypes.Mechanism,"形态等待","Form Wait","优势形态解锁后等待的阶段数，满10阶段解锁劣势形态。","Phases waited since favoured unlock; 10 unlocks the unfavoured form.", hide:true),
            D("kayn","FAVOURED_CARD",StatusTypes.Mechanism,"优势形态卡已发放","Favoured Card Granted","优势形态变身卡已加入手牌。","Favoured form card already granted.", hide:true),
            D("kayn","UNFAVOURED_CARD",StatusTypes.Mechanism,"劣势形态卡已发放","Unfavoured Card Granted","劣势形态变身卡已加入手牌。","Unfavoured form card already granted.", hide:true),
        };

        public static void RegisterStatuses(SettingObjectLoadedContext context)
        {
            for (int i = 0; i < Statuses.Length; i++)
            {
                StatusDef def = Statuses[i];
                try
                {
                    var obj = new UnitStatusSettingObject
                    {
                        Id = Guid.Parse("a10a0007-7c3d-4e21-9b5a-000000007" + i.ToString("000")),
                        statusType = def.Type,
                        showType = def.Hide ? UnitStatusSetting.ShowTypes.Hide
                                            : UnitStatusSetting.ShowTypes.All,
                        effectTipShowType = def.Hide ? UnitStatusSetting.ShowTypes.Hide
                                                     : UnitStatusSetting.ShowTypes.All,
                        sameSourceMergeType = StatusMergeTypes.Merge,
                        differSourceMergeType = StatusMergeTypes.Merge,
                        layerCombineSetting = new SettingRef<ValueCombinerSetting>(
                            BuiltinValueCombinerSettings.Number_Sum),
                    };
                    obj.name = def.StatusKey;
                    obj.ShowName = def.NameZh;
                    if (def.PropertyOp != Guid.Empty && def.PerLayer != 0f)
                    {
                        string key = def.StatusKey;
                        float per = def.PerLayer;
                        int cap = def.Cap;
                        Guid op = def.PropertyOp;
                        obj.effector.AddPropertyAction(op, ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            int layers = Math.Min(cap, EquipmentSystems.StatusLayer(unit, key));
                            if (layers != 0) ctx.AddValue(Value.New(per * layers));
                        });
                    }
                    context.AddObject(obj);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][HeroAbilities] Status " +
                                     def.StatusKey + " failed: " + ex.Message);
                }
            }
            // Per-hero cooldown counters (hidden mechanism statuses).
            string[] slugs = HeroAbilityEffects.Slugs;
            for (int i = 0; i < slugs.Length; i++)
            {
                try
                {
                    var obj = new UnitStatusSettingObject
                    {
                        Id = Guid.Parse("a10a0007-7c3d-4e21-9b5a-000000008" + i.ToString("000")),
                        statusType = StatusTypes.Mechanism,
                        showType = UnitStatusSetting.ShowTypes.Hide,
                        effectTipShowType = UnitStatusSetting.ShowTypes.Hide,
                        sameSourceMergeType = StatusMergeTypes.Merge,
                        differSourceMergeType = StatusMergeTypes.Merge,
                        layerCombineSetting = new SettingRef<ValueCombinerSetting>(
                            BuiltinValueCombinerSettings.Number_Sum),
                    };
                    obj.name = CooldownKey(slugs[i]);
                    obj.ShowName = slugs[i] + "冷却";
                    context.AddObject(obj);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][HeroAbilities] Cooldown " +
                                     slugs[i] + " failed: " + ex.Message);
                }
            }
        }

        public static string CooldownKey(string slug)
        {
            return Key(slug, "CD");
        }

        // ---- runtime helpers (all exception-guarded, safe no-op) ----

        public static Mission Empty() { return TraitsCommon.Empty(); }
        public static Mission Seq(params Mission[] m) { return TraitsCommon.Seq(m); }

        public static LogicEntity_Unit Hero(BehaviourOpInvokeContext ctx)
        {
            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
            if (unit != null && TraitsCommon.IsHero(unit)) return unit;
            return TraitsCommon.ResolveHero(ctx);
        }

        public struct Hit
        {
            public LogicEntity_Unit Other;
            public float Total, Physical, Magical;
            public bool IsAttack, IsCrit, IsIndirect;
        }

        /// <summary>Damage params, layouts confirmed Phase 4B:
        /// battle/fight-attack [other, phys, mag, isAttack, isCrit,
        /// isIndirect]; fight generic [value, other, isCrit, isIndirect].</summary>
        public static Hit ParseHit(BehaviourOpInvokeContext ctx, LogicEntity_Unit self)
        {
            var h = new Hit();
            try
            {
                var p = ctx?.ParamList;
                if (p == null || p.Count == 0) return h;
                var first = p[0].AsObj<LogicEntity_Unit>();
                if (first != null)
                {
                    h.Other = first;
                    if (p.Count > 1 && p[1].IsNumber) h.Physical = p[1].AsFloat();
                    if (p.Count > 2 && p[2].IsNumber) h.Magical = p[2].AsFloat();
                    if (p.Count > 3) h.IsAttack = p[3].AsBool();
                    if (p.Count > 4) h.IsCrit = p[4].AsBool();
                    if (p.Count > 5) h.IsIndirect = p[5].AsBool();
                }
                else if (p[0].IsNumber)
                {
                    h.Physical = p[0].AsFloat();
                    if (p.Count > 1) h.Other = p[1].AsObj<LogicEntity_Unit>();
                    if (p.Count > 2) h.IsCrit = p[2].AsBool();
                    if (p.Count > 3) h.IsIndirect = p[3].AsBool();
                }
                h.Total = h.Physical + h.Magical;
                if (h.Other == null || (self != null && h.Other.Id == self.Id))
                    h.Other = TraitsCommon.OtherUnit(ctx, self);
            }
            catch (Exception) { }
            return h;
        }

        public static int Layers(LogicEntity_Unit unit, string slug, string part)
        {
            return EquipmentSystems.StatusLayer(unit, Key(slug, part));
        }

        public static Mission Add(LogicEntity_Unit unit, string slug, string part,
            int layers, float turns, Guid src)
        {
            return EquipmentSystems.AddStatus(unit, Key(slug, part), layers, turns, src);
        }

        /// <summary>Add layers clamped to [0, cap]; returns delta mission.</summary>
        public static Mission AddCapped(LogicEntity_Unit unit, string slug, string part,
            int delta, int cap, Guid src)
        {
            if (unit == null || delta == 0) return Empty();
            int have = Layers(unit, slug, part);
            int want = Math.Max(0, Math.Min(cap, have + delta));
            return want == have ? Empty() : Add(unit, slug, part, want - have, 0f, src);
        }

        public static Mission Clear(LogicEntity_Unit unit, string slug, string part)
        {
            return EquipmentSystems.RemoveStatus(unit, Key(slug, part));
        }

        /// <summary>Per-hero cooldown gate (status lifetime in turns,
        /// assumed, same stance as Equipment/Traits).</summary>
        public static bool TryCooldown(LogicEntity_Unit hero, string slug,
            float turns, Guid src, out Mission mission)
        {
            mission = Empty();
            if (hero == null) return false;
            if (EquipmentSystems.StatusLayer(hero, CooldownKey(slug)) > 0) return false;
            mission = EquipmentSystems.AddStatus(hero, CooldownKey(slug), 1, turns, src);
            return true;
        }

        public static Mission Damage(LogicEntity_Unit unit, LogicEntity_Unit victim,
            float physical, float magical)
        {
            return TraitsCommon.Damage(unit, victim, physical, magical);
        }

        public static Mission Shield(LogicEntity_Unit src, LogicEntity_Unit target, float amount)
        {
            return TraitsCommon.Shield(src, target, amount);
        }

        public static Mission Heal(LogicEntity_Unit src, LogicEntity_Unit target, float amount)
        {
            return TraitsCommon.Heal(src, target, amount);
        }

        public static Mission Slow(LogicEntity_Unit target, Guid src, int layers = 1)
        {
            return TraitsCommon.Slow(target, src, layers);
        }

        public static Mission Vuln(LogicEntity_Unit target, Guid src, int layers = 1)
        {
            return TraitsCommon.Vulnerability(target, src, layers);
        }

        public static Mission Buff(LogicEntity_Unit target, string equipKey, int layers, Guid src)
        {
            return EquipmentSystems.AddStatus(target, equipKey, layers, 2f, src);
        }

        public static float HpPct(LogicEntity_Unit unit)
        {
            try { return unit != null ? unit.GetProperty_HpPercentage() : 1f; }
            catch (Exception) { return 1f; }
        }

        public static float MaxHp(LogicEntity_Unit unit)
        {
            try { return unit != null ? unit.GetProperty_MaxHp() : 0f; }
            catch (Exception) { return 0f; }
        }

        public static float Attack(LogicEntity_Unit unit)
        {
            try { return unit != null ? unit.GetProperty_Attack() : 0f; }
            catch (Exception) { return 0f; }
        }

        public static Mission AoE(LogicEntity_Unit hero, int radius,
            float physical, float magical, Guid src, bool slow = false)
        {
            var missions = new List<Mission>();
            foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(hero, radius))
            {
                missions.Add(Damage(hero, enemy, physical, magical));
                if (slow) missions.Add(Slow(enemy, src));
            }
            return Seq(missions.ToArray());
        }

        /// <summary>Execute at/below threshold fraction (own implementation;
        /// EquipmentSystems.TryExecute is gated by the equipment toggle).</summary>
        public static Mission Execute(LogicEntity_Unit victim, float threshold)
        {
            try
            {
                if (victim == null || !victim.GetProperty_IsFightAlive()) return Empty();
                float pct = victim.GetProperty_FightHpPercentage();
                if (pct > 0f && pct <= threshold)
                    return victim.GetBehaviour_DoFightDamageKill(victim) ?? Empty();
            }
            catch (Exception) { }
            return Empty();
        }

        public static Mission Revive(LogicEntity_Unit unit, float healFraction)
        {
            try
            {
                if (unit == null) return Empty();
                Mission revive = unit.GetBehaviour_DoFightRevive() ?? Empty();
                Mission heal = Heal(unit, unit, MaxHp(unit) * healFraction);
                return Seq(revive, heal);
            }
            catch (Exception) { return Empty(); }
        }
    }
}

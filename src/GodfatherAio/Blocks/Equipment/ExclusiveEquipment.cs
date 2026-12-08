using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Equipment
{
    /// <summary>One hero-exclusive (owner-bound) equipment entry, Phase 7C.
    /// Separate registry from the 93 merged pool items (design §2.4):
    /// one per hero, 1800 gold, designed names/numbers for Li's veto.</summary>
    internal sealed class ExclusiveEntry
    {
        public string OwnerSlug;   // hero slug, e.g. "ahri"
        public string NameZh; public string NameEn;
        public int Category; public bool Defence; public bool Support;
        public float Attack; public float Hp; public float Armor;
        public float CritChance;
        public string Slug { get { return "exclusive_" + OwnerSlug; } }
        public string Key { get { return "EQUIP_AIO_EXCLUSIVE_" + OwnerSlug.ToUpperInvariant(); } }
        public string OwnerKey { get { return "AIO_HERO_" + OwnerSlug.ToUpperInvariant(); } }
    }

    /// <summary>
    /// Phase 7C — hero-exclusive equipment + owner locking.
    ///
    /// Owner-lock reality check (ILSpy, game assemblies only):
    /// HeroEquipmentSettingObject has no owner/hero restriction field and
    /// EquipmentPosLimitTypes is only None/OnlyFirst/OnlyLast, so the
    /// official API cannot stop a non-owner from buying/equipping an
    /// exclusive item, nor give it a slot outside the ordinary three.
    /// Enforcement is therefore effect-side: flat stats are granted via
    /// owner-gated property actions (not the excel table, which would
    /// apply to anyone) and every effect handler checks the wearer is
    /// the owner hero (UnitSetting identity vs AIO_HERO_&lt;slug&gt;).
    /// A non-owner who buys one gets an inert item. AI equip weights are
    /// zero so AI never wastes gold on another hero's exclusive; MatchAI
    /// ItemDecision already models owner-aware exclusive scoring for a
    /// future compat hook. Items join the default pool under the same
    /// Equipment.AddImmediately toggle as ordinary items so they are
    /// purchasable in rotation.
    /// </summary>
    internal static class ExclusiveEquipment
    {
        public const int Price = 1800;

        public static readonly ExclusiveEntry[] All = new ExclusiveEntry[]
        {
            E("shuangjin", "霜烬之心", "Frostember Heart", 0, true, false, 20f, 400f, 15f, 0f),
            E("essa", "罪业之刃", "Blade of Sin", 1, false, false, 55f, 150f, 0f, 0.10f),
            E("aphelios", "月华武器匣", "Moonlight Arsenal", 1, false, false, 45f, 100f, 0f, 0.15f),
            E("yone", "双生之刃", "Twin Blades", 1, false, false, 50f, 150f, 5f, 0.10f),
            E("ahri", "灵魄宝珠", "Spirit Orb", 2, false, false, 55f, 150f, 0f, 0f),
            E("pyke", "溺亡者之钩", "Drowned Hook", 1, false, false, 55f, 100f, 0f, 0.10f),
            E("kindred", "双生印记", "Twin Marks", 1, false, false, 45f, 150f, 5f, 0.10f),
            E("jhin", "第四幕", "The Fourth Act", 1, false, false, 50f, 100f, 0f, 0.20f),
            E("camille", "精密腿刃", "Precision Legblades", 1, false, false, 50f, 200f, 5f, 0f),
            E("kayn", "暗裔魔镰", "Darkin Scythe", 1, false, false, 50f, 250f, 5f, 0f),
            E("thresh", "引魂灯", "Soul Lantern", 0, false, true, 15f, 350f, 10f, 0f),
            E("zed", "影之匕", "Shadow Dagger", 1, false, false, 60f, 80f, 0f, 0.10f),
            E("evelynn", "魅影之爪", "Shade Claws", 2, false, false, 55f, 120f, 0f, 0f),
            E("anivia", "极地之心", "Glacial Heart", 2, false, false, 45f, 300f, 10f, 0f),
            E("qiyana", "元素之环", "Elemental Ring", 1, false, false, 55f, 120f, 0f, 0f),
            E("viego", "破败王冠", "Ruined Crown", 1, false, false, 50f, 200f, 5f, 0f),
            E("kaisa", "虚空甲壳", "Void Carapace", 1, false, false, 45f, 150f, 5f, 0.10f),
            E("janna", "风暴之杖", "Storm Staff", 0, false, true, 20f, 300f, 5f, 0f),
        };

        private static ExclusiveEntry E(string owner, string zh, string en,
            int cat, bool defence, bool support,
            float atk, float hp, float armor, float crit)
        {
            return new ExclusiveEntry
            {
                OwnerSlug = owner, NameZh = zh, NameEn = en, Category = cat,
                Defence = defence, Support = support,
                Attack = atk, Hp = hp, Armor = armor, CritChance = crit,
            };
        }

        public static int Register(SettingObjectLoadedContext context,
            bool addImmediately)
        {
            int registered = 0;
            for (int i = 0; i < All.Length; i++)
            {
                ExclusiveEntry entry = All[i];
                try
                {
                    HeroEquipmentSettingObject obj = BuildSetting(entry, i);
                    Wire(entry, obj.effector);
                    context.AddObject(obj);
                    registered++;
                    if (addImmediately) AddToDefaultPool(context, obj);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Equipment] Exclusive " +
                        entry.Slug + " registration failed: " + ex.Message);
                }
            }
            Debug.Log("[GodfatherAIO][Equipment] Registered " + registered +
                      " hero-exclusive items (owner-gated effects).");
            return registered;
        }

        private static HeroEquipmentSettingObject BuildSetting(
            ExclusiveEntry entry, int index)
        {
            var obj = new HeroEquipmentSettingObject
            {
                // GUID block ...002000-002017 (ordinary items: 001000+,
                // statuses: 0002xx / 01xxxx) — verified no collisions.
                Id = Guid.Parse("a10a0002-7c3d-4e21-9b5a-000000002" +
                                index.ToString("000")),
                heroEquipmentCanConfig = true,
                defenceEquipment = entry.Defence,
                heroEquipmentName = entry.NameZh,
                heroEquipmentIconUrl = "Texture/items/" + entry.Slug + ".png",
                heroEquipmentCategory = (HeroEquipmentCategories)entry.Category,
                posLimit = EquipmentPosLimitTypes.None,
                posAI = EquipmentPosAI.Slot1 | EquipmentPosAI.Slot2 |
                        EquipmentPosAI.Slot3,
                isSupport = entry.Support,
            };
            obj.name = entry.Key;
            obj.ShowName = entry.Key;
            // AI weights stay zero: weights cannot be owner-conditional,
            // so AI would buy other heroes' exclusives and waste gold.
            // Price only in the excel table; stats are owner-gated
            // property actions in Wire (excel extras would apply to
            // any wearer and break the owner lock).
            obj.excelTable.Add(
                LogicEntity_HeroEquipment.PropertyOpIds.Price_Base,
                Value.New(Price));
            return obj;
        }

        private static void AddToDefaultPool(SettingObjectLoadedContext context,
            HeroEquipmentSettingObject obj)
        {
            foreach (HeroEquipmentsDefaultSettingObject pool in
                     context.GetObjects<HeroEquipmentsDefaultSettingObject>())
            {
                bool exists = false;
                foreach (SettingRef<HeroEquipmentSetting> r in
                         pool.heroEquipmentSettingObjectsRef)
                {
                    if (r.Id == obj.Id) { exists = true; break; }
                }
                if (!exists)
                    pool.heroEquipmentSettingObjectsRef.Add(
                        new SettingRef<HeroEquipmentSetting>(obj.Id));
            }
        }

        // ---- owner gate ----

        private static readonly Dictionary<string, UnitSetting> OwnerSettings =
            new Dictionary<string, UnitSetting>();

        internal static bool IsOwner(LogicEntity_Unit unit, ExclusiveEntry entry)
        {
            try
            {
                if (unit == null) return false;
                UnitSetting owner;
                if (!OwnerSettings.TryGetValue(entry.OwnerKey, out owner) ||
                    owner == null)
                {
                    owner = SettingCenter.GetSetting<UnitSetting>(entry.OwnerKey);
                    OwnerSettings[entry.OwnerKey] = owner;
                }
                if (owner == null) return false;
                return ReferenceEquals(unit.GetProperty_UnitSetting(), owner);
            }
            catch (Exception) { return false; }
        }

        // ---- wiring ----

        private static void Wire(ExclusiveEntry entry, EffectorSettingObject fx)
        {
            // Owner-gated flat stats.
            GatedProperty(fx, entry,
                LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, entry.Attack);
            GatedProperty(fx, entry,
                LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded, entry.Hp);
            GatedProperty(fx, entry,
                LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, entry.Armor);
            GatedProperty(fx, entry,
                LogicEntity_Unit.PropertyOpIds.CriticalChance_ExtraAdded,
                entry.CritChance);

            string slug = entry.Slug;
            switch (entry.OwnerSlug)
            {
                case "shuangjin":
                    OnPhase(fx, entry, (unit, src) =>
                        Shield(unit, unit, 60f));
                    OnTake(fx, entry, d => Buff(d.Unit,
                        EquipmentSystems.ArmorBuffKey, 1, 3f, d.Src));
                    OnKillAssist(fx, entry, true, false, (unit, src) =>
                        Heal(unit, unit, unit.GetProperty_MaxHp() * 0.10f));
                    break;

                case "essa":
                    OnDeal(fx, entry, 0, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 4, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other,
                            60f + d.Unit.GetProperty_Attack() * 0.40f, 0f)) : count;
                    });
                    OnKillAssist(fx, entry, true, false, (unit, src) =>
                        Heal(unit, unit, unit.GetProperty_MaxHp() * 0.08f));
                    break;

                case "aphelios":
                    OnPhase(fx, entry, (unit, src) =>
                        EquipmentSystems.ChargeTick(unit, src, 0, 2, 0));
                    OnDeal(fx, entry, 1, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other, 0f,
                            50f + d.Unit.GetProperty_Attack() * 0.30f)) : count;
                    });
                    break;

                case "yone":
                    OnDeal(fx, entry, 0, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        Mission heal = Heal(d.Unit, d.Unit, d.Total * 0.06f);
                        return proc ? Seq(count, heal, Vuln(d.Other, d.Src)) :
                                      Seq(count, heal);
                    });
                    break;

                case "ahri":
                    OnPhase(fx, entry, (unit, src) =>
                        EquipmentSystems.ChargeTick(unit, src, 2, 2, 0));
                    OnDeal(fx, entry, 2, d =>
                    {
                        Mission cd;
                        Mission heal = Heal(d.Unit, d.Unit, d.Total * 0.12f);
                        return EquipmentSystems.TryStartCooldown(
                                d.Unit, slug, 3f, d.Src, out cd)
                            ? Seq(cd, heal, Slow(d.Other, d.Src))
                            : heal;
                    });
                    break;

                case "pyke":
                    if (AioOptions.Get(AioOptions.EquipmentPenetration))
                        GatedProperty(fx, entry,
                            LogicEntity_Unit.PropertyOpIds
                                .AttackArmorPenetration_ExtraAdded, 0.25f);
                    OnDeal(fx, entry, 0, d =>
                        EquipmentSystems.TryExecute(d.Other, 0.12f));
                    break;

                case "kindred":
                    OnPhase(fx, entry, (unit, src) =>
                    {
                        LogicEntity_Unit prey =
                            EquipmentSystems.HighestAttackEnemy(unit);
                        return prey == null ? Empty() : Seq(
                            Buff(prey, EquipmentSystems.MarkKey, 1, 3f, src),
                            Vuln(prey, src));
                    });
                    OnKillAssist(fx, entry, true, true, (unit, src) =>
                        Buff(unit, EquipmentSystems.AttackBuffKey, 1, 0f, src));
                    break;

                case "jhin":
                    OnDeal(fx, entry, 1, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 4, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other,
                            d.Unit.GetProperty_Attack() * 1.00f, 0f)) : count;
                    });
                    break;

                case "camille":
                    OnDeal(fx, entry, 1, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 2, d.Src, out proc);
                        return proc ? Seq(count,
                            Dmg(d.Unit, d.Other,
                                50f + d.Unit.GetProperty_Attack() * 0.30f, 0f),
                            Slow(d.Other, d.Src)) : count;
                    });
                    break;

                case "kayn":
                    OnDeal(fx, entry, 0, d =>
                        Heal(d.Unit, d.Unit, d.Total * 0.10f));
                    OnPhase(fx, entry, (unit, src) =>
                    {
                        try
                        {
                            if (unit.GetProperty_HpPercentage() > 0.50f)
                                return Empty();
                        }
                        catch (Exception) { return Empty(); }
                        Mission cd;
                        return EquipmentSystems.TryStartCooldown(
                                unit, slug, 6f, src, out cd)
                            ? Seq(cd, Shield(unit, unit, 120f))
                            : Empty();
                    });
                    break;

                case "thresh":
                    OnPhase(fx, entry, (unit, src) =>
                    {
                        LogicEntity_Unit ally =
                            EquipmentSystems.LowestHpAlly(unit);
                        return ally == null ? Empty()
                            : Shield(unit, ally, 70f);
                    });
                    OnHealOrShieldAlly(fx, entry, (unit, target, src) =>
                        Buff(target, EquipmentSystems.ArmorBuffKey, 1, 3f, src));
                    break;

                case "zed":
                    OnDeal(fx, entry, 0, d =>
                    {
                        Mission cd;
                        return EquipmentSystems.TryStartCooldown(
                                d.Unit, slug, 2f, d.Src, out cd)
                            ? Seq(cd, Vuln(d.Other, d.Src),
                                  Dmg(d.Unit, d.Other, 0f, 40f))
                            : Empty();
                    });
                    break;

                case "evelynn":
                    OnPhase(fx, entry, (unit, src) =>
                        EquipmentSystems.ChargeTick(unit, src, 0, 0, 2));
                    OnDeal(fx, entry, 0, d =>
                    {
                        try
                        {
                            if (d.Other.GetProperty_HpPercentage() > 0.40f)
                                return Empty();
                        }
                        catch (Exception) { return Empty(); }
                        return Dmg(d.Unit, d.Other, 0f, d.Total * 0.12f);
                    });
                    break;

                case "anivia":
                    OnPhase(fx, entry, (unit, src) =>
                        Shield(unit, unit, 80f));
                    OnTake(fx, entry, d => Slow(d.Other, d.Src));
                    break;

                case "qiyana":
                    OnDeal(fx, entry, 0, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Slow(d.Other, d.Src),
                            Vuln(d.Other, d.Src),
                            Dmg(d.Unit, d.Other, 0f,
                                60f + d.Unit.GetProperty_Attack() * 0.30f))
                            : count;
                    });
                    break;

                case "viego":
                    OnDeal(fx, entry, 0, d =>
                        Heal(d.Unit, d.Unit, d.Total * 0.08f));
                    OnKillAssist(fx, entry, true, false, (unit, src) => Seq(
                        Heal(unit, unit, unit.GetProperty_MaxHp() * 0.15f),
                        Buff(unit, EquipmentSystems.AttackBuffKey, 2, 0f, src)));
                    break;

                case "kaisa":
                    OnDeal(fx, entry, 1, d =>
                    {
                        bool proc;
                        Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count,
                            Dmg(d.Unit, d.Other, 0f,
                                70f + d.Unit.GetProperty_Attack() * 0.30f),
                            Shield(d.Unit, d.Unit, 50f)) : count;
                    });
                    break;

                case "janna":
                    OnPhase(fx, entry, (unit, src) =>
                    {
                        LogicEntity_Unit ally =
                            EquipmentSystems.LowestHpAlly(unit);
                        Mission shield = ally == null ? Empty()
                            : Shield(unit, ally, 60f);
                        return Seq(shield,
                            EquipmentSystems.ChargeTick(unit, src, 0, 2, 0));
                    });
                    OnHealOrShieldAlly(fx, entry, (unit, target, src) =>
                        Buff(target, EquipmentSystems.SpeedBuffKey, 1, 3f, src));
                    break;
            }
        }

        private static void GatedProperty(EffectorSettingObject fx,
            ExclusiveEntry entry, Guid opId, float value)
        {
            if (value == 0f) return;
            fx.AddPropertyAction(opId, ctx =>
            {
                if (IsOwner(EquipmentSystems.InvokerUnit(ctx), entry))
                    ctx.AddValue(Value.New(value));
            });
        }

        // ---- handler helpers (owner-gated mirrors of ItemEffects) ----

        private static Mission Empty() { return EquipmentSystems.Empty(); }

        private sealed class DmgInfo
        {
            public LogicEntity_Unit Unit; public LogicEntity_Unit Other;
            public float Total; public bool IsAttack; public bool IsIndirect;
            public Guid Src;
        }

        private delegate Mission ClassifiedHandler(DmgInfo d);
        private delegate Mission UnitHandler(LogicEntity_Unit unit, Guid src);

        private static Mission Seq(params Mission[] missions)
        {
            var list = new List<Mission>();
            foreach (Mission m in missions) if (m != null) list.Add(m);
            return list.Count == 0 ? Empty()
                : Missions.Composite.Sequential(list.ToArray());
        }

        private static Mission Heal(LogicEntity_Unit healer,
            LogicEntity_Unit target, float amount)
        {
            if (healer == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleHealValue(amount, true, healer) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        private static Mission Shield(LogicEntity_Unit source,
            LogicEntity_Unit target, float amount)
        {
            if (source == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleShieldAddValue(amount, source, true) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        private static Mission Dmg(LogicEntity_Unit unit,
            LogicEntity_Unit victim, float physical, float magical)
        {
            if (unit == null || victim == null ||
                (physical <= 0f && magical <= 0f)) return Empty();
            try
            {
                return unit.GetBehaviour_DoBattleDealDamageComplex(
                    victim, Math.Max(0f, physical), Math.Max(0f, magical),
                    false, false, true, false, 0f, false, false) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        private static Mission Slow(LogicEntity_Unit target, Guid src)
        {
            int have = EquipmentSystems.StatusLayer(
                target, EquipmentSystems.SlowKey);
            int add = Math.Min(1, Math.Max(0, 3 - have));
            return add <= 0 ? Empty() : EquipmentSystems.AddStatus(
                target, EquipmentSystems.SlowKey, add, 2f, src);
        }

        private static Mission Vuln(LogicEntity_Unit target, Guid src)
        {
            int have = EquipmentSystems.StatusLayer(
                target, EquipmentSystems.VulnerabilityKey);
            int add = Math.Min(1, Math.Max(0, 5 - have));
            return add <= 0 ? Empty() : EquipmentSystems.AddStatus(
                target, EquipmentSystems.VulnerabilityKey, add, 3f, src);
        }

        private static Mission Buff(LogicEntity_Unit target, string key,
            int layers, float turns, Guid src)
        {
            return EquipmentSystems.AddStatus(target, key, layers, turns, src);
        }

        private static Mission EveryNth(LogicEntity_Unit unit, string slug,
            int n, Guid src, out bool proc)
        {
            int stacks = EquipmentSystems.Stacks(unit, slug) + 1;
            proc = stacks >= n;
            return EquipmentSystems.AddStacks(
                unit, slug, proc ? -(n - 1) : 1, n, src);
        }

        private static Guid SourceId(BehaviourOpInvokeContext ctx)
        {
            return ctx?.CurrentEntity?.Id ?? Guid.Empty;
        }

        private static DmgInfo Parse(BehaviourOpInvokeContext ctx,
            bool fightGeneric)
        {
            var d = new DmgInfo
            {
                Unit = EquipmentSystems.InvokerUnit(ctx), Src = SourceId(ctx),
            };
            try
            {
                var p = ctx.ParamList;
                if (p != null && p.Count > 0)
                {
                    if (fightGeneric)
                    {
                        d.Total = p[0].AsFloat();
                        if (p.Count > 1) d.Other = p[1].AsObj<LogicEntity_Unit>();
                        if (p.Count > 3) d.IsIndirect = p[3].AsBool();
                    }
                    else
                    {
                        d.Other = p[0].AsObj<LogicEntity_Unit>();
                        float phys = p.Count > 1 ? p[1].AsFloat() : 0f;
                        float mag = p.Count > 2 ? p[2].AsFloat() : 0f;
                        if (p.Count > 3) d.IsAttack = p[3].AsBool();
                        if (p.Count > 5) d.IsIndirect = p[5].AsBool();
                        d.Total = phys + mag;
                    }
                }
            }
            catch (Exception) { }
            if (d.Other == null) d.Other = EquipmentSystems.OtherUnit(ctx);
            if (d.Total <= 0f) d.Total = EquipmentSystems.FirstNumber(ctx);
            return d;
        }

        // mode: 0 = any direct, 1 = attack only, 2 = non-attack only.
        private static void OnDeal(EffectorSettingObject fx,
            ExclusiveEntry entry, int mode, ClassifiedHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                ctx => Run(entry, ctx, false, mode, handler));
            if (mode == 1)
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightAttackDealDamageAfter,
                    ctx => Run(entry, ctx, false, mode, handler));
            else
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                    ctx => Run(entry, ctx, true, mode, handler));
        }

        private static void OnTake(EffectorSettingObject fx,
            ExclusiveEntry entry, ClassifiedHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleTakeDamageAfter,
                ctx => Run(entry, ctx, false, 0, handler));
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnFightUnitTakeDamage,
                ctx => Run(entry, ctx, true, 0, handler));
        }

        private static Mission Run(ExclusiveEntry entry,
            BehaviourOpInvokeContext ctx, bool fightGeneric, int mode,
            ClassifiedHandler handler)
        {
            DmgInfo d = Parse(ctx, fightGeneric);
            if (d.Unit == null || d.Other == null || d.Total <= 0f ||
                d.IsIndirect) return Empty();
            if (!IsOwner(d.Unit, entry)) return Empty();
            if (mode == 1 && !d.IsAttack && !fightGeneric) return Empty();
            if (mode == 2 && d.IsAttack) return Empty();
            if (!EquipmentSystems.TryEnterHandler()) return Empty();
            try { return handler(d) ?? Empty(); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Exclusive " +
                    entry.Slug + " handler failed: " + ex.Message);
                return Empty();
            }
            finally { EquipmentSystems.ExitHandler(); }
        }

        private static void OnPhase(EffectorSettingObject fx,
            ExclusiveEntry entry, UnitHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null || !IsOwner(unit, entry)) return Empty();
                    try { return handler(unit, SourceId(ctx)) ?? Empty(); }
                    catch (Exception) { return Empty(); }
                });
        }

        private static void OnKillAssist(EffectorSettingObject fx,
            ExclusiveEntry entry, bool kills, bool assists,
            UnitHandler handler)
        {
            Func<BehaviourOpInvokeContext, Mission> run = ctx =>
            {
                LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                if (unit == null || !IsOwner(unit, entry)) return Empty();
                try { return handler(unit, SourceId(ctx)) ?? Empty(); }
                catch (Exception) { return Empty(); }
            };
            if (kills)
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnBattleKill, run);
            if (assists)
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnBattleAssistKill, run);
        }

        private static void OnHealOrShieldAlly(EffectorSettingObject fx,
            ExclusiveEntry entry,
            Func<LogicEntity_Unit, LogicEntity_Unit, Guid, Mission> handler)
        {
            Func<BehaviourOpInvokeContext, Mission> run = ctx =>
            {
                LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                LogicEntity_Unit target = EquipmentSystems.OtherUnit(ctx);
                if (unit == null || target == null || target.Id == unit.Id ||
                    !IsOwner(unit, entry)) return Empty();
                try { return handler(unit, target, SourceId(ctx)) ?? Empty(); }
                catch (Exception) { return Empty(); }
            };
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitHealTarget, run);
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitShieldTarget, run);
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnFightUnitHealTarget, run);
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnFightUnitShieldTarget, run);
        }
    }
}

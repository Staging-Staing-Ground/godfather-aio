using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.GameSystem.StatusSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Traits
{
    /// <summary>
    /// Shared helpers for Phase 5C effectors. Entity resolution is
    /// defensive because behaviour-op parameter layouts are undocumented
    /// (same stance as Equipment/Anti-AI): trait/personality effectors
    /// resolve CurrentEntity -> athlete -> hero unit, unit-op invokers
    /// resolve directly, and anything unresolvable is a safe no-op.
    /// No Harmony, network, process, reflection, or P/Invoke.
    /// </summary>
    internal static class TraitsCommon
    {
        // Objects already wired, by reference: repeated
        // OnSettingObjectLoaded calls with the same setting objects must
        // not stack duplicate missions, while freshly built objects with
        // the same GUID (new load) still get wired.
        private static readonly List<object> WiredObjects = new List<object>();

        public static bool MarkWired(object obj)
        {
            if (obj == null) return false;
            for (int i = 0; i < WiredObjects.Count; i++)
                if (ReferenceEquals(WiredObjects[i], obj)) return false;
            if (WiredObjects.Count > 512) WiredObjects.Clear();
            WiredObjects.Add(obj);
            return true;
        }

        public static Mission Empty()
        {
            return Missions.Composite.Sequential();
        }

        public static Mission Seq(params Mission[] missions)
        {
            var list = new List<Mission>();
            foreach (Mission m in missions) if (m != null) list.Add(m);
            return list.Count == 0 ? Empty() : Missions.Composite.Sequential(list.ToArray());
        }

        public static LogicEntity_Athlete ResolveAthlete(OpInvokeContext context)
        {
            try
            {
                var trait = context?.CurrentEntity as LogicEntity_AthleteTrait;
                if (trait != null) return trait.GetProperty_Athlete();
                var personality = context?.CurrentEntity as LogicEntity_AthletePersonality;
                if (personality != null) return personality.GetProperty_Athlete();
                var athlete = context?.InvokerEntity as LogicEntity_Athlete;
                if (athlete != null) return athlete;
                var unit = context?.InvokerEntity as LogicEntity_Unit;
                if (unit != null) return unit.GetProperty_Athlete();
                if (context?.ParamList != null)
                {
                    foreach (Value v in context.ParamList)
                    {
                        var a = v.AsObj<LogicEntity_Athlete>();
                        if (a != null) return a;
                    }
                }
            }
            catch (Exception) { }
            return null;
        }

        public static LogicEntity_Unit ResolveHero(OpInvokeContext context)
        {
            try
            {
                var unit = context?.InvokerEntity as LogicEntity_Unit;
                // Unit behaviour ops: invoker is the owning hero. Battle
                // ops: invoker is the battle, so fall through to athlete.
                if (unit != null && IsHero(unit)) return unit;
                LogicEntity_Athlete athlete = ResolveAthlete(context);
                LogicEntity_Unit hero = athlete?.GetProperty_UnitHero();
                if (hero != null) return hero;
                var current = context?.CurrentEntity as LogicEntity_Unit;
                if (current != null && IsHero(current)) return current;
                return unit;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Trait skill level 1..4 (designed scaling). Falls back
        /// to 1 when the trait entity/level is not readable — whether the
        /// game levels traits via SkillLevel or via series setting objects
        /// is an in-game unknown (see README).</summary>
        public static int TraitLevel(OpInvokeContext context)
        {
            try
            {
                var trait = context?.CurrentEntity as LogicEntity_AthleteTrait;
                if (trait != null)
                {
                    int level = trait.GetProperty_SkillLevel();
                    if (level >= 1) return Math.Min(4, level);
                }
            }
            catch (Exception) { }
            return 1;
        }

        public static bool IsHero(LogicEntity_Unit unit)
        {
            try { return unit != null && (unit.GetProperty_UnitType() & UnitTypes.Hero) != 0; }
            catch (Exception) { return false; }
        }

        public static LogicEntity_Unit OtherUnit(OpInvokeContext context, LogicEntity_Unit self)
        {
            try
            {
                if (context?.ParamList == null) return null;
                foreach (Value v in context.ParamList)
                {
                    var unit = v.AsObj<LogicEntity_Unit>();
                    if (unit != null && (self == null || unit.Id != self.Id)) return unit;
                }
            }
            catch (Exception) { }
            return null;
        }

        public struct DamageInfo
        {
            public LogicEntity_Unit Other;
            public float Total;
            public bool IsAttack;
            public bool IsIndirect;
        }

        /// <summary>Damage-event params, layouts confirmed in Phase 4B:
        /// battle/fight-attack [other, physical, magical, isAttack,
        /// isCrit, isIndirect]; fight generic [value, other, isCrit,
        /// isIndirect]. Defensive scan when the layout does not match.</summary>
        public static DamageInfo ParseDamage(OpInvokeContext context, LogicEntity_Unit self)
        {
            var d = new DamageInfo();
            try
            {
                var p = context?.ParamList;
                if (p == null || p.Count == 0) return d;
                var first = p[0].AsObj<LogicEntity_Unit>();
                if (first != null)
                {
                    d.Other = first;
                    if (p.Count > 1 && p[1].IsNumber) d.Total += p[1].AsFloat();
                    if (p.Count > 2 && p[2].IsNumber) d.Total += p[2].AsFloat();
                    if (p.Count > 3) d.IsAttack = p[3].AsBool();
                    if (p.Count > 5) d.IsIndirect = p[5].AsBool();
                }
                else if (p[0].IsNumber)
                {
                    d.Total = p[0].AsFloat();
                    if (p.Count > 1) d.Other = p[1].AsObj<LogicEntity_Unit>();
                    if (p.Count > 3) d.IsIndirect = p[3].AsBool();
                }
                if (d.Other == null || (self != null && d.Other.Id == self.Id))
                    d.Other = OtherUnit(context, self);
            }
            catch (Exception) { }
            return d;
        }

        // ---- mission builders (all exception-guarded) ----

        public static Mission Heal(LogicEntity_Unit healer, LogicEntity_Unit target, float amount)
        {
            if (healer == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleHealValue(amount, true, healer) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        public static Mission Shield(LogicEntity_Unit source, LogicEntity_Unit target, float amount)
        {
            if (source == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleShieldAddValue(amount, source, true) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        /// <summary>Indirect damage so trait/objective procs never
        /// retrigger damage-event procs.</summary>
        public static Mission Damage(LogicEntity_Unit unit, LogicEntity_Unit victim, float physical, float magical)
        {
            if (unit == null || victim == null || (physical <= 0f && magical <= 0f)) return Empty();
            try
            {
                return unit.GetBehaviour_DoBattleDealDamageComplex(
                    victim, Math.Max(0f, physical), Math.Max(0f, magical),
                    false, false, true, false, 0f, false, false) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        public static Mission Gold(LogicEntity_Unit unit, int amount)
        {
            if (unit == null || amount == 0) return Empty();
            try { return unit.GetBehaviour_DoBattleGoldGainPure(amount, UnitGoldSourceTypes.Bonus) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        public static Mission Exp(LogicEntity_Unit unit, int amount)
        {
            if (unit == null || amount == 0) return Empty();
            try { return unit.GetBehaviour_DoBattleExpGainPure(amount) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        public static Mission Draw(LogicEntity_Unit unit, int count)
        {
            try
            {
                LogicEntity_BattleTeam team = unit?.GetProperty_Team();
                if (team == null || count <= 0) return Empty();
                return team.GetBehaviour_DoDrawCardsStandard(count) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        public static Mission Energy(LogicEntity_Unit unit, int count)
        {
            try
            {
                LogicEntity_BattleTeam team = unit?.GetProperty_Team();
                if (team == null || count == 0) return Empty();
                return team.GetBehaviour_DoEnergyGain(count) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        public static Mission AddGenericStatus(LogicEntity_Unit target, string key, int layers, float turns, Guid sourceId)
        {
            return EquipmentSystems.AddStatus(target, key, layers, turns, sourceId);
        }

        public static Mission Slow(LogicEntity_Unit target, Guid sourceId, int layers = 1, float turns = 2f)
        {
            int have = EquipmentSystems.StatusLayer(target, EquipmentSystems.SlowKey);
            int add = Math.Min(layers, Math.Max(0, 3 - have));
            return add <= 0 ? Empty()
                : EquipmentSystems.AddStatus(target, EquipmentSystems.SlowKey, add, turns, sourceId);
        }

        public static Mission Vulnerability(LogicEntity_Unit target, Guid sourceId, int layers = 1)
        {
            int have = EquipmentSystems.StatusLayer(target, EquipmentSystems.VulnerabilityKey);
            int add = Math.Min(layers, Math.Max(0, 5 - have));
            return add <= 0 ? Empty()
                : EquipmentSystems.AddStatus(target, EquipmentSystems.VulnerabilityKey, add, 3f, sourceId);
        }

        // ---- own status registration ----

        /// <summary>Registers one of our unit statuses. GUID block
        /// a10a0005-…-000000005xxx is reserved for Phase 5C.</summary>
        public static void RegisterStatus(SettingObjectLoadedContext context,
            string key, string nameZh, StatusTypes type, int index,
            UnitStatusSetting.ShowTypes show,
            Action<EffectorSettingObject> wire)
        {
            try
            {
                var obj = new UnitStatusSettingObject
                {
                    Id = Guid.Parse("a10a0005-7c3d-4e21-9b5a-000000005" + index.ToString("000")),
                    statusType = type,
                    showType = show,
                    effectTipShowType = show,
                    sameSourceMergeType = StatusMergeTypes.Merge,
                    differSourceMergeType = StatusMergeTypes.Merge,
                    layerCombineSetting = new SettingRef<ValueCombinerSetting>(
                        BuiltinValueCombinerSettings.Number_Sum),
                };
                obj.name = key;
                obj.ShowName = nameZh;
                if (wire != null) wire(obj.effector);
                context.AddObject(obj);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Status " + key +
                                 " registration failed: " + ex.Message);
            }
        }

        /// <summary>Property contribution scaled by status layers.</summary>
        public static void LayerProperty(EffectorSettingObject fx, Guid opId,
            string statusKey, float perLayer, int capLayers)
        {
            fx.AddPropertyAction(opId, ctx =>
            {
                LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                int layers = Math.Min(capLayers, EquipmentSystems.StatusLayer(unit, statusKey));
                if (layers != 0) ctx.AddValue(Value.New(perLayer * layers));
            });
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using HarmonyLib;
using LogicFramework;
using Mod;
using UnityEngine;
using Utility.GridSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Compat.HeroHooks
{
    /// <summary>Standalone registration interface so Compat core (parallel)
    /// can own the Harmony instance; HeroHooks only supplies patches.</summary>
    internal interface ICompatPatchRegistry
    {
        void Register(string patchId, string toggleKey, Action<Harmony> apply);
    }

    internal static class HeroHooksOptions
    {
        public const string Prefix = "Content.Compat.HeroHooks.";
        public const string Enabled = Prefix + "Enabled";
        public const string CardCost = Prefix + "CardCost";
        public const string Damage = Prefix + "Damage";       // stasis/floor/egg
        public const string Geometry = Prefix + "Geometry";   // dash/pull/stealth observers
        public const string Exclusive = Prefix + "Exclusive"; // owner/slot enforcement
        public const string ActiveCast = Prefix + "ActiveCast";
        private static ModInitContext _context;
        public static void Register(ModInitContext context)
        {
            _context = context;
            foreach (string k in new[] { Enabled, CardCost, Damage, Geometry, Exclusive, ActiveCast })
                context.AddBoolOption(k, true); // all default ON
        }
        public static bool Get(string key)
        {
            try { return _context == null || _context.GetBoolOption(key); }
            catch (Exception) { return true; }
        }
        public static bool On(string key) { return Get(Enabled) && Get(key); }
    }

    /// <summary>Runtime registries other blocks feed; empty = vanilla behaviour
    /// (fail-soft to the Phase 7 approximations).</summary>
    internal static class HeroHookState
    {
        // Card-cost pipeline: modifiers applied in registration order.
        public static readonly List<Func<BattleCard, int, int>> CostModifiers =
            new List<Func<BattleCard, int, int>>();
        // Zhonya stasis / Kindred floor: unit -> minimum HP fraction (0 = invulnerable).
        public static readonly Dictionary<Unit, float> HpFloor = new Dictionary<Unit, float>();
        // Geometry observers (dash/pull/stealth/possession bookkeeping).
        public static event Action<Unit, AxialHexGridCoord, AxialHexGridCoord> UnitMoved;
        // Active-cast observers: hero card confirmed.
        public static event Action<BattleCard> CardConfirmed;
        internal static void RaiseMoved(Unit u, AxialHexGridCoord a, AxialHexGridCoord b)
        { try { if (UnitMoved != null) UnitMoved(u, a, b); } catch (Exception) { } }
        internal static void RaiseCard(BattleCard c)
        { try { if (CardConfirmed != null) CardConfirmed(c); } catch (Exception) { } }
        public static void SetStasis(Unit u, bool on)
        { if (u == null) return; if (on) HpFloor[u] = 0f; else HpFloor.Remove(u); }
        public static void SetHpFloor(Unit u, float fraction)
        { if (u != null) HpFloor[u] = fraction; }
    }

    internal static class HeroHooksBlock
    {
        private static bool _applied;
        public static void OnModInit(ModInitContext context)
        { HeroHooksOptions.Register(context); }

        /// <summary>Apply via Compat core's Harmony instance, or standalone.</summary>
        public static void RegisterAll(Harmony harmony)
        {
            if (_applied || harmony == null) return;
            _applied = true;
            Apply(harmony, HeroHooksOptions.CardCost, "card-cost", () =>
                harmony.Patch(AccessTools.Method(typeof(BattleCard), "GetCost"),
                    postfix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(GetCostPostfix))));
            Apply(harmony, HeroHooksOptions.Damage, "damage-floor", () =>
            {
                harmony.Patch(AccessTools.Method(typeof(Unit.DataComponent), "SetHpTakeDamage",
                        new[] { typeof(int), typeof(bool).MakeByRefType(), typeof(int?) }),
                    prefix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(TakeDamagePrefix1)));
                harmony.Patch(AccessTools.Method(typeof(Unit.DataComponent), "SetHpTakeDamage",
                        new[] { typeof(int), typeof(bool), typeof(bool), typeof(int).MakeByRefType(), typeof(int?) }),
                    prefix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(TakeDamagePrefix2)));
            });
            Apply(harmony, HeroHooksOptions.Geometry, "geometry", () =>
                harmony.Patch(AccessTools.Method(typeof(Unit.DataComponent), "SetCoord"),
                    prefix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(SetCoordPrefix)),
                    postfix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(SetCoordPostfix))));
            Apply(harmony, HeroHooksOptions.Exclusive, "exclusive-owner", () =>
                harmony.Patch(AccessTools.Method(typeof(HeroEquipment), "Co_EnableEquipment"),
                    prefix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(EnableEquipmentPrefix))));
            Apply(harmony, HeroHooksOptions.ActiveCast, "active-cast", () =>
            {
                // BattleCard.SetUsingCost is called on confirm path; exact
                // confirm method unverified, so this is an observer seam.
                harmony.Patch(AccessTools.Method(typeof(BattleCard), "SetUsingCost"),
                    postfix: new HarmonyMethod(typeof(HeroHooksBlock), nameof(SetUsingCostPostfix)));
            });
        }

        private static void Apply(Harmony h, string toggle, string id, Action apply)
        {
            if (!HeroHooksOptions.On(toggle))
            { Debug.Log("[GodfatherAIO][Compat] hero-hook " + id + " toggle OFF, approximation stays."); return; }
            try { apply(); Debug.Log("[GodfatherAIO][Compat] hero-hook " + id + " applied."); }
            catch (Exception ex)
            { Debug.LogWarning("[GodfatherAIO][Compat] hero-hook " + id + " FAILED, fail-soft: " + ex.Message); }
        }

        // ---- card-cost pipeline ----
        private static void GetCostPostfix(BattleCard __instance, ref int __result)
        {
            try
            {
                foreach (var m in HeroHookState.CostModifiers)
                    __result = Math.Max(0, m(__instance, __result));
            }
            catch (Exception) { }
        }

        // ---- damage: Zhonya stasis (floor 0 = invulnerable), Kindred floor ----
        private static bool ClampDamage(Unit.DataComponent dc, ref int value)
        {
            float floor;
            Unit unit = dc != null ? dc.Obj : null;
            if (unit == null || !HeroHookState.HpFloor.TryGetValue(unit, out floor)) return true;
            if (floor <= 0f) { value = 0; return false; } // stasis: no HP loss
            int minHp = (int)Math.Ceiling(dc.GetHpMax() * floor);
            int allowed = Math.Max(0, dc.GetHp() - minHp);
            if (value > allowed) value = allowed;
            return value > 0;
        }
        private static bool TakeDamagePrefix1(Unit.DataComponent __instance, ref int value, ref bool alive)
        { try { bool run = ClampDamage(__instance, ref value); if (!run) alive = __instance.GetAlive(); return run; }
          catch (Exception) { return true; } }
        private static bool TakeDamagePrefix2(Unit.DataComponent __instance, ref int value, ref int shield)
        { try { bool run = ClampDamage(__instance, ref value); if (!run) shield = __instance.GetShield(); return run; }
          catch (Exception) { return true; } }

        // ---- geometry observers ----
        private static void SetCoordPrefix(Unit.DataComponent __instance, out AxialHexGridCoord __state)
        { __state = default(AxialHexGridCoord); try { __state = __instance.GetCoord(); } catch (Exception) { } }
        private static void SetCoordPostfix(Unit.DataComponent __instance, AxialHexGridCoord __state, AxialHexGridCoord targetCoord)
        { HeroHookState.RaiseMoved(__instance.Obj, __state, targetCoord); }

        // ---- exclusive owner enforcement ----
        private static bool EnableEquipmentPrefix(HeroEquipment __instance, Unit unit, ref IEnumerator<YieldCmd> __result)
        {
            try
            {
                string key = __instance.Setting != null ? __instance.Setting.Key : null;
                if (key == null || !key.StartsWith("EQUIP_AIO_EXCLUSIVE_")) return true;
                string ownerKey = "AIO_HERO_" + key.Substring("EQUIP_AIO_EXCLUSIVE_".Length);
                UnitSetting owner = SettingCenter.GetSetting<UnitSetting>(ownerKey);
                UnitSetting wearer = unit != null && unit.Entity != null
                    ? unit.Entity.GetProperty_UnitSetting() : null;
                if (owner != null && !ReferenceEquals(owner, wearer))
                {
                    Debug.Log("[GodfatherAIO][Compat] exclusive " + key + " blocked for non-owner.");
                    __result = Empty();
                    return false; // inert for non-owner, exact enforcement
                }
            }
            catch (Exception) { }
            return true;
        }
        private static IEnumerator<YieldCmd> Empty() { yield break; }

        // ---- active-cast observer seam ----
        private static void SetUsingCostPostfix(BattleCard __instance)
        { HeroHookState.RaiseCard(__instance); }
    }
}

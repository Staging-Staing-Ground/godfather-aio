using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GodfatherAio.Blocks.Heroes;
using Mod;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Traits
{
    /// <summary>
    /// Phase 5C facade — trait effector missions, career-personality
    /// settlement + registration gating, and objective battle hooks
    /// (Baron Power / dragon souls / recon lamp).
    ///
    /// Parent wiring (standalone; no existing file changes):
    ///   OnModInit:            after HeroesBlock.OnModInit
    ///   OnSettingObjectLoaded: after HeroesBlock.OnSettingObjectLoaded
    ///                          (retrieves and wires the trait stubs
    ///                          Heroes registered; safe if called alone)
    ///   OnBattleStart:        apply hidden objective tracker status
    ///   OnBattleExited:       drop per-battle objective state
    /// Add Blocks/Traits/*.cs to the build and merge
    /// Blocks/Traits/Localization into the mod localization tree.
    /// All toggles default ON. No Harmony, network, process, reflection,
    /// or P/Invoke anywhere in this block.
    /// </summary>
    internal static class TraitsBlock
    {
        public static void OnModInit(ModInitContext context)
        {
            TraitsOptions.Register(context);
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[GodfatherAIO][Traits] Phase 5C definitions valid: " +
                          RoleTraitRegistry.All.Length + " trait effectors, " +
                          CareerPersonalities.All.Length + " personalities, " +
                          Objectives.Souls.Length + " dragon souls + Baron + recon lamp. " +
                          "Self-tests: " + (RunSelfTests() ? "pass" : "FAIL") + ".");
            }
            else
            {
                foreach (string error in errors)
                    Debug.LogWarning("[GodfatherAIO][Traits] Definition error: " + error);
            }
        }

        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null) return;
            try
            {
                // Statuses first: trait counters, personality settlement,
                // objective buffs/tracker must exist before any effector
                // can reference them at runtime.
                TraitEffectors.RegisterStatuses(context);
                PersonalityEffectors.RegisterStatuses(context);
                ObjectiveEffectors.RegisterStatuses(context);
                ObjectiveEffectors.RegisterReconCard(context);

                TraitEffectors.Register(context);
                PersonalityEffectors.Register(context);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Block registration failed: " +
                                 ex.Message);
            }
        }

        public static void OnBattleStart(Battle battle)
        {
            ObjectiveEffectors.OnBattleStart(battle);
        }

        public static void OnBattleExited(Battle battle)
        {
            ObjectiveEffectors.OnBattleExited(battle);
        }

        public static List<string> ValidateAll()
        {
            var errors = new List<string>();
            errors.AddRange(TraitEffectors.Validate());
            errors.AddRange(CareerPersonalities.Validate());
            errors.AddRange(Objectives.Validate());
            // Status/card keys must be unique across this block.
            var keys = new HashSet<string>();
            foreach (RoleTraitEntry t in RoleTraitRegistry.All)
            {
                if (!keys.Add(TraitEffectors.StackKey(t.Key)))
                    errors.Add("duplicate status " + TraitEffectors.StackKey(t.Key));
                if (!keys.Add(TraitEffectors.CooldownKey(t.Key)))
                    errors.Add("duplicate status " + TraitEffectors.CooldownKey(t.Key));
            }
            for (int i = 0; i < CareerPersonalities.All.Length; i++)
                if (!keys.Add(PersonalityEffectors.SettlementKey(i)))
                    errors.Add("duplicate status " + PersonalityEffectors.SettlementKey(i));
            foreach (DragonSoulEntry soul in Objectives.Souls)
                if (!keys.Add(ObjectiveEffectors.SoulKey(soul.Kind)))
                    errors.Add("duplicate status " + ObjectiveEffectors.SoulKey(soul.Kind));
            return errors;
        }

        /// <summary>Pure-logic self-tests (no game state touched).</summary>
        public static bool RunSelfTests()
        {
            try
            {
                // canLearn criteria: unwired or toggle-off traits stay out.
                RoleTraitEntry entry = RoleTraitRegistry.All[0];
                var obj = RoleTraitRegistry.BuildSettingObjects()[0];
                if (TraitEffectors.CanLearnCriteriaMet(entry, null, obj, true))
                    return false;

                // Personality bonus curve caps (settlement layers).
                foreach (CareerPersonalityEntry p in CareerPersonalities.All)
                {
                    if (p.ComputeBonus(0) != 0) return false;
                    if (p.ComputeBonus(long.MaxValue / 4) != p.Cap) return false;
                }

                // Objective model: soul unlock, Baron expiry, recon cadence.
                var state = new ObjectiveMatchState(7) { EvelynnInMatch = true };
                state.OnDragonWin();
                if (state.SoulUnlocked) return false;
                state.OnDragonWin();
                if (!state.SoulUnlocked) return false;
                state.OnBaronWin();
                if (!state.BaronPowerActive) return false;
                bool lamp = false;
                for (int i = 0; i < Objectives.ReconLampEveryMapRounds; i++)
                    lamp = state.TickMapRound();
                if (!lamp || state.BaronPowerActive) return false;

                // Wired-object guard is by reference, not GUID.
                var a = new object();
                var b = new object();
                if (!TraitsCommon.MarkWired(a)) return false;
                if (TraitsCommon.MarkWired(a)) return false;
                if (!TraitsCommon.MarkWired(b)) return false;

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Self-tests threw: " + ex.Message);
                return false;
            }
        }
    }
}

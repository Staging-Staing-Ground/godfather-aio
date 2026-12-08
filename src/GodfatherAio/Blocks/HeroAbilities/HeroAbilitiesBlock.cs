using System;
using System.Collections.Generic;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
using Mod;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.HeroAbilities
{
    /// <summary>
    /// Phase 7A facade — hero ability effector missions for all 18
    /// heroes. Ability settings previously carried text + pure models
    /// only; this block attaches behaviour missions to each ability's
    /// own effector (HeroAbilitySettingObject.effector) with state in
    /// carrier statuses.
    ///
    /// Parent wiring (standalone; no existing file changes):
    ///   OnModInit:             any time (validation + self-tests)
    ///   OnSettingObjectLoaded: AFTER HeroesBlock.OnSettingObjectLoaded
    ///                          (retrieves the ability objects Heroes
    ///                          registered; toggles follow hero toggles)
    /// Add Blocks/HeroAbilities/*.cs to the build and merge
    /// Blocks/HeroAbilities/Localization into the mod localization tree
    /// (UnitStatus.json keys). No Harmony, network, process,
    /// reflection, or P/Invoke anywhere in this block.
    /// </summary>
    internal static class HeroAbilitiesBlock
    {
        public static void OnModInit(ModInitContext context)
        {
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[GodfatherAIO][HeroAbilities] Phase 7A definitions valid: " +
                          HeroAbilityEffects.Slugs.Length + " heroes, " +
                          HeroAbilityCommon.Statuses.Length + " carrier statuses. " +
                          "Self-tests: " + (RunSelfTests() ? "pass" : "FAIL") + ".");
            }
            else
            {
                foreach (string error in errors)
                    Debug.LogWarning("[GodfatherAIO][HeroAbilities] Definition error: " + error);
            }
        }

        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null) return;
            try
            {
                HeroAbilityCommon.RegisterStatuses(context);
                // Kayn choice cards must exist even if Equipment is off.
                HeroEntry kayn = HeroRegistry.Find("kayn");
                if (kayn != null && HeroRegistry.IsEnabled(kayn))
                    DerivedCards.RegisterKaynChoiceCards(context);
                int heroes = 0, abilities = 0;
                foreach (string slug in HeroAbilityEffects.Slugs)
                {
                    int wired = HeroAbilityEffects.WireHero(context, slug);
                    if (wired > 0) { heroes++; abilities += wired; }
                }
                Debug.Log("[GodfatherAIO][HeroAbilities] Wired " + abilities +
                          " abilities across " + heroes + "/18 heroes " +
                          "(toggle-off/unregistered heroes skipped).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroAbilities] Block registration failed: " +
                                 ex.Message);
            }
        }

        public static List<string> ValidateAll()
        {
            var errors = new List<string>();
            if (HeroAbilityEffects.Slugs.Length != 18)
                errors.Add("expected 18 slugs, got " + HeroAbilityEffects.Slugs.Length);
            var keys = new HashSet<string>();
            foreach (string slug in HeroAbilityEffects.Slugs)
            {
                if (HeroRegistry.Find(slug) == null)
                    errors.Add("unknown hero slug " + slug);
                string[] abilities = HeroAbilityEffects.AbilityKeys(slug);
                if (abilities.Length == 0)
                    errors.Add(slug + ": no ability keys");
                foreach (string key in abilities)
                    if (!keys.Add(key)) errors.Add("duplicate ability key " + key);
                if (!keys.Add(HeroAbilityCommon.CooldownKey(slug)))
                    errors.Add("duplicate cooldown key " + slug);
            }
            foreach (HeroAbilityCommon.StatusDef def in HeroAbilityCommon.Statuses)
            {
                if (!keys.Add(def.StatusKey))
                    errors.Add("duplicate status " + def.StatusKey);
                if (string.IsNullOrEmpty(def.NameZh) || string.IsNullOrEmpty(def.DescZh))
                    errors.Add(def.StatusKey + ": missing ZH text");
                if (string.IsNullOrEmpty(def.NameEn) || string.IsNullOrEmpty(def.DescEn))
                    errors.Add(def.StatusKey + ": missing EN text");
                if (HeroRegistry.Find(def.Slug) == null)
                    errors.Add(def.StatusKey + ": unknown slug");
            }
            return errors;
        }

        /// <summary>Pure-logic self-tests (no game state touched).</summary>
        public static bool RunSelfTests()
        {
            try
            {
                // Every hero has 1 (Janna) or 3 abilities; total 52.
                int total = 0;
                foreach (string slug in HeroAbilityEffects.Slugs)
                {
                    int n = HeroAbilityEffects.AbilityKeys(slug).Length;
                    if (n != (slug == "janna" ? 1 : 3)) return false;
                    total += n;
                }
                if (total != 52) return false;
                // Model constants the missions rely on stay sane.
                int ahriCap = AhriSpiritCharges.MaxCharges;
                int essaCap = EssaSin.MaxSin;
                int pykeBase = PykeExecute.BaseThresholdPercent;
                int pykeMax = PykeExecute.MaxThresholdPercent;
                if (ahriCap != 3 || essaCap != 12 || pykeBase >= pykeMax)
                    return false;
                // Status keys follow the naming convention.
                foreach (HeroAbilityCommon.StatusDef def in HeroAbilityCommon.Statuses)
                    if (!def.StatusKey.StartsWith("STATUS_AIO_HERO_", StringComparison.Ordinal))
                        return false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroAbilities] Self-tests threw: " + ex.Message);
                return false;
            }
        }
    }
}

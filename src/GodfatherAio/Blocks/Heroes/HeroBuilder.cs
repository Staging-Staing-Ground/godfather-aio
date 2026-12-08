using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>One ability setting to register for a hero. Text only for
    /// now (no effector missions) until battle hooks are confirmed; the
    /// mechanic itself lives in the hero's pure-logic model class.</summary>
    internal sealed class HeroAbilityDef
    {
        public string Key;        // setting key, e.g. AIO_ABILITY_AHRI_CHARM
        public Guid Id;
        public string SummaryZh;  // original wording, ZH is source language
        public string SummaryEn;
    }

    /// <summary>Everything the builder needs to field one hero.</summary>
    internal sealed class HeroBuildSpec
    {
        public string Slug;
        public Guid UnitId;
        public HeroAbilityDef[] Abilities;
    }

    /// <summary>
    /// Reusable template-copy hero builder, generalised from JannaHero.
    ///
    /// Official-API approach: build a UnitSettingObject by manually
    /// copying the load-bearing fields of the best-matching vanilla hero
    /// template found in the loaded settings (value/excel tables, fight
    /// actions, performer refs, equipment weights/rules, BP rule, hero
    /// score, labels). Template choice is scored: primary-role match,
    /// any role overlap, class match, and having actions/cards. This
    /// gives a hero the game can actually field with simplified static
    /// presentation; portrait/icon paths point at user-supplied or
    /// original PNGs under Texture/heroes/.
    ///
    /// Known placeholders (documented, not hidden):
    /// - cardsRef/masteryTreeRef are the template's until the hero's own
    ///   cards and M3/M5/M7 mastery items are authored.
    /// - Ability settings are registered with text but no effector
    ///   missions; mechanics live in pure-logic models ready to drive
    ///   whatever battle hook is confirmed.
    /// - No exclusive item yet (separate registry).
    /// If no suitable template exists in this game version, registration
    /// fails soft with a log line and the hero stays out of every pool
    /// (HeroRegistry.ApplyPoolExclusion only admits registered heroes).
    /// No Harmony, network, process, reflection, or P/Invoke.
    /// </summary>
    internal static class HeroBuilder
    {
        public static bool Register(SettingObjectLoadedContext context, HeroBuildSpec spec)
        {
            if (context == null || spec == null) return false;
            HeroEntry entry = HeroRegistry.Find(spec.Slug);
            if (entry == null || !entry.Implemented || !HeroRegistry.IsEnabled(entry))
                return false;
            try
            {
                UnitSettingObject template = FindTemplate(context, entry);
                if (template == null)
                {
                    Debug.LogWarning("[GodfatherAIO][Heroes] " + entry.NameEn +
                                     ": no vanilla template found; hero not registered.");
                    return false;
                }

                var abilityRefs = new List<SettingRef<HeroAbilitySetting>>();
                foreach (HeroAbilityDef def in spec.Abilities)
                {
                    context.AddObject(BuildAbility(def));
                    abilityRefs.Add(new SettingRef<HeroAbilitySetting>(def.Id));
                }

                UnitSettingObject unit = BuildUnit(entry, spec, template, abilityRefs);
                context.AddObject(unit);
                HeroRegistry.MarkRegistered(entry.Slug);
                Debug.Log("[GodfatherAIO][Heroes] " + entry.NameEn +
                          " registered from template '" + template.name +
                          "' (cards/mastery are template placeholders).");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Heroes] " + entry.NameEn +
                                 " registration failed: " + ex.Message);
                return false;
            }
        }

        /// <summary>Best vanilla hero template for this entry, or null.
        /// AIO heroes are never used as templates for each other.</summary>
        private static UnitSettingObject FindTemplate(
            SettingObjectLoadedContext context, HeroEntry entry)
        {
            UnitSettingObject best = null;
            int bestScore = 0;
            foreach (UnitSettingObject unit in context.GetObjects<UnitSettingObject>())
            {
                if (unit == null || unit.unitType != UnitTypes.Hero) continue;
                if (unit.name != null &&
                    unit.name.StartsWith("AIO_HERO_", StringComparison.Ordinal)) continue;
                if (unit.actionsRef == null || unit.actionsRef.Count == 0) continue;

                int score = 1; // has fight actions
                if ((unit.roleFlags & entry.PrimaryRole) != 0) score += 4;
                else if ((unit.roleFlags & entry.Roles) != 0) score += 2;
                if (unit.heroClassType == entry.ClassType) score += 3;
                if (unit.cardsRef != null && unit.cardsRef.Count > 0) score += 1;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = unit;
                }
            }
            // Require at least a role or class affinity, not just any hero.
            return bestScore >= 4 ? best : null;
        }

        private static HeroAbilitySettingObject BuildAbility(HeroAbilityDef def)
        {
            var ability = new HeroAbilitySettingObject
            {
                Id = def.Id,
                heroEffect = def.SummaryZh,
            };
            ability.name = def.Key;
            ability.ShowName = def.Key;
            return ability;
        }

        private static UnitSettingObject BuildUnit(
            HeroEntry entry, HeroBuildSpec spec, UnitSettingObject t,
            List<SettingRef<HeroAbilitySetting>> abilityRefs)
        {
            var unit = new UnitSettingObject
            {
                Id = spec.UnitId,
                unitType = UnitTypes.Hero,
                heroName = entry.NameZh,
                heroCodeName = entry.Key,
                roleFlags = entry.Roles,
                heroClassType = entry.ClassType,
                standingPositionType = t.standingPositionType,
                defaultEquipmentsRef = t.defaultEquipmentsRef,
                bpRuleRef = t.bpRuleRef,
                masteryTreeRef = t.masteryTreeRef, // placeholder, see summary
                defaultFormIndex = t.defaultFormIndex,
                ignores = t.ignores,
                battleUnitAgentScriptKey = t.battleUnitAgentScriptKey,
                defaultStandardActionKey = t.defaultStandardActionKey,
                performerSettingObjectRedRef = t.performerSettingObjectRedRef,
                performerSettingObjectBlueRef = t.performerSettingObjectBlueRef,
                uiHideAttack = t.uiHideAttack,
            };
            unit.name = entry.Key;
            unit.ShowName = entry.Key;

            if (t.heroScoreSettingObject != null)
            {
                unit.heroScoreSettingObject = new HeroScoreSettingObject
                {
                    fighting = t.heroScoreSettingObject.fighting,
                    damage = t.heroScoreSettingObject.damage,
                    poke = t.heroScoreSettingObject.poke,
                    lasting = t.heroScoreSettingObject.lasting,
                    farming = t.heroScoreSettingObject.farming,
                    special = t.heroScoreSettingObject.special,
                };
            }

            CopyValueTable(t.valueTable, unit.valueTable);
            CopyValueTable(t.excelTable, unit.excelTable);
            unit.actionsRef = new List<SettingRef<UnitFightActionSetting>>(t.actionsRef);
            unit.cardsRef = new List<SettingRef<HeroCardTupleSetting>>(t.cardsRef);
            unit.unitFormListRef = new List<SettingRef<UnitFormSetting>>(t.unitFormListRef);
            unit.exclusiveStatus = new List<SettingRef<UnitStatusSetting>>(t.exclusiveStatus);
            unit.defaultLabels = new List<GameMain.ClubSystem.CoachNoteLabelData>(t.defaultLabels);
            unit.mustEquipmentsRef =
                new List<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentSetting>>(t.mustEquipmentsRef);
            unit.prohibitEquipmentsRef =
                new List<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentSetting>>(t.prohibitEquipmentsRef);

            foreach (KeyValuePair<EquipmentWeight, float> kv in t.equipWeights)
                unit.equipWeights[kv.Key] = kv.Value;
            foreach (KeyValuePair<EquipmentWeight2, float> kv in t.equipWeights2)
                unit.equipWeights2[kv.Key] = kv.Value;
            foreach (KeyValuePair<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentSetting>,
                         HeroRoleFlags> kv in t.mayEquipmentsRef)
                unit.mayEquipmentsRef[kv.Key] = kv.Value;
            foreach (KeyValuePair<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentSetting>,
                         HeroRoleFlags> kv in t.canEquipmentsRef)
                unit.canEquipmentsRef[kv.Key] = kv.Value;
            foreach (KeyValuePair<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentTagSetting>,
                         HeroRoleFlags> kv in t.whiteListTagsRef)
                unit.whiteListTagsRef[kv.Key] = kv.Value;
            foreach (KeyValuePair<SettingRef<GameMain.UnitSystem.Equipment.HeroEquipmentTagSetting>,
                         HeroRoleFlags> kv in t.blackListTagsRef)
                unit.blackListTagsRef[kv.Key] = kv.Value;

            // Our own abilities replace the template's ability list.
            unit.abilitiesRef = abilityRefs;
            return unit;
        }

        private static void CopyValueTable(
            ValueTableSettingObject from, ValueTableSettingObject to)
        {
            if (from == null || to == null) return;
            foreach (ValueTableSettingObject.Item item in from.itemList)
                to.itemList.Add(new ValueTableSettingObject.Item(item.propertyRef.Id, item.value));
        }
    }
}

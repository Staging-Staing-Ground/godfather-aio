using System;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using LogicFramework;
using UnityEngine;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Equipment
{
    /// <summary>
    /// Phase 2B — merged LoL equipment framework + first item batch.
    /// All 93 merged entries exist in EquipmentRegistry as data; only the
    /// 31 implemented LoL-Equipment entries are registered as settings and
    /// (when Equipment.AddImmediately is on) appended to the default
    /// equipment pool. Unimplemented entries are never injected, so the
    /// pool never contains a stub item.
    /// </summary>
    internal static class EquipmentBlock
    {
        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null || !AioOptions.Get(AioOptions.EquipmentEnabled))
            {
                return;
            }
            try
            {
                EquipmentSystems.RegisterStatuses(context);
                DerivedCards.Register(context);

                bool addImmediately = AioOptions.Get(AioOptions.EquipmentAddImmediately);
                bool allowAi = AioOptions.Get(AioOptions.EquipmentAllowAIUse);
                int registered = 0;

                for (int i = 0; i < EquipmentRegistry.All.Length; i++)
                {
                    EquipmentEntry entry = EquipmentRegistry.All[i];
                    if (!entry.Implemented)
                    {
                        continue; // data only; not registered, not in pool
                    }
                    try
                    {
                        HeroEquipmentSettingObject obj = BuildSetting(entry, i, allowAi);
                        ItemEffects.Wire(entry, obj);
                        context.AddObject(obj);
                        registered++;
                        if (addImmediately)
                        {
                            AddToDefaultPool(context, obj);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[GodfatherAIO][Equipment] Item " + entry.Slug +
                                         " registration failed: " + ex.Message);
                    }
                }

                Debug.Log("[GodfatherAIO][Equipment] Registered " + registered +
                          " implemented items of " + EquipmentRegistry.All.Length +
                          " merged registry entries (rest are data-only stubs).");

                // Phase 7C: hero-exclusive items (separate registry,
                // owner-gated effects; see ExclusiveEquipment).
                ExclusiveEquipment.Register(context, addImmediately);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Block registration failed: " + ex.Message);
            }
        }

        private static HeroEquipmentSettingObject BuildSetting(EquipmentEntry entry, int index, bool allowAi)
        {
            var obj = new HeroEquipmentSettingObject
            {
                Id = Guid.Parse("a10a0002-7c3d-4e21-9b5a-000000001" + index.ToString("000")),
                heroEquipmentCanConfig = true,
                defenceEquipment = entry.Defence,
                heroEquipmentName = entry.NameZh,
                heroEquipmentIconUrl = "Texture/items/" + entry.Slug + ".png",
                heroEquipmentCategory = (HeroEquipmentCategories)entry.Category,
                posLimit = EquipmentPosLimitTypes.None,
                posAI = EquipmentPosAI.Slot1 | EquipmentPosAI.Slot2 | EquipmentPosAI.Slot3,
                isSupport = entry.Support,
            };
            obj.name = entry.Key;
            obj.ShowName = entry.Key;

            // AI selection weights (zeroed when AI use is disabled).
            float w = allowAi ? 1f : 0f;
            if (entry.Attack > 0f) obj.equipWeights[EquipmentWeight.Attack] = w;
            if (entry.Hp > 0f) obj.equipWeights[EquipmentWeight.Hp] = w;
            if (entry.Armor > 0f) obj.equipWeights[EquipmentWeight.Armor] = w;
            if (entry.CritChance > 0f) obj.equipWeights[EquipmentWeight.Critical] = w;
            obj.equipWeights[EquipmentWeight.Presence] = w;
            obj.equipWeights2[entry.Support ? EquipmentWeight2.Support
                : entry.Defence ? EquipmentWeight2.DamageTakenMain
                : entry.Category == 2 ? EquipmentWeight2.DamageMagical
                : EquipmentWeight2.DamagePhysics] = w;

            // Excel table: price + flat stat extras (designed defaults).
            obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.Price_Base, Value.New(entry.Price));
            if (entry.Attack != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitAttackExtra, Value.New(entry.Attack));
            if (entry.Hp != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitHpMaxExtra, Value.New(entry.Hp));
            if (entry.Armor != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitArmorExtra, Value.New(entry.Armor));
            if (entry.CritChance != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitCriticalChanceExtra, Value.New(entry.CritChance));
            if (entry.CritDamage != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitCriticalDamageExtra, Value.New(entry.CritDamage));
            if (entry.Presence != 0f)
                obj.excelTable.Add(LogicEntity_HeroEquipment.PropertyOpIds.UnitPresenceExtra, Value.New(entry.Presence));

            return obj;
        }

        private static void AddToDefaultPool(SettingObjectLoadedContext context, HeroEquipmentSettingObject obj)
        {
            foreach (HeroEquipmentsDefaultSettingObject pool in
                     context.GetObjects<HeroEquipmentsDefaultSettingObject>())
            {
                bool exists = false;
                foreach (SettingRef<HeroEquipmentSetting> r in pool.heroEquipmentSettingObjectsRef)
                {
                    if (r.Id == obj.Id) { exists = true; break; }
                }
                if (!exists)
                {
                    pool.heroEquipmentSettingObjectsRef.Add(
                        new SettingRef<HeroEquipmentSetting>(obj.Id));
                }
            }
        }
    }
}

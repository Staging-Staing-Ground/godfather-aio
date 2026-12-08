using System;
using System.Collections.Generic;
using GameMain;
using GameMain.AthleteSystem;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.GameSystem.StatusSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Traits
{
    /// <summary>
    /// Phase 5C career-personality settlement + registration gating.
    ///
    /// Registration: AthletePersonalitySettingObject has no canLearn-style
    /// pool opt-out, so the only exclusion is not registering. When the
    /// personality toggles are ON (default), the 10 personalities are
    /// registered at SR rarity with neutral emotion/cost fields and no
    /// contract preferences; when OFF on a new run, nothing is registered
    /// and they cannot leak into athlete generation. (If a previous run
    /// registered them in the same process, this block cannot unregister
    /// — new-save/new-run scope, documented in README.)
    ///
    /// Settlement: career records are read from the game's own lifetime
    /// counters (LogicEntity_Athlete Count* with StatTimeRangeTypes.Total
    /// / StatTypes.Sum), so no mod save extension is needed and totals
    /// are retained by the game when toggled off. At battle start (with
    /// a turn-start retry if the hero unit is not assigned yet) the
    /// sqrt-curve bonus from CareerPersonalities is applied as a
    /// battle-scoped settlement status whose layers equal the bonus;
    /// abilityMax on the setting object already carries the cap.
    /// </summary>
    internal static class PersonalityEffectors
    {
        public static string SettlementKey(int index)
        {
            return "STATUS_AIO_PERSONALITY_CP" + (index + 1).ToString("00");
        }

        // Settled once per battle+athlete+personality.
        private static readonly HashSet<string> Settled = new HashSet<string>();

        public static void RegisterStatuses(SettingObjectLoadedContext context)
        {
            for (int i = 0; i < CareerPersonalities.All.Length; i++)
            {
                CareerPersonalityEntry p = CareerPersonalities.All[i];
                string key = SettlementKey(i);
                AthleteAbilityFlags ability = p.Ability;
                TraitsCommon.RegisterStatus(context, key, p.NameZh + "结算",
                    StatusTypes.Positive, 300 + i,
                    UnitStatusSetting.ShowTypes.All,
                    fx => WireSettlementStatus(fx, key, ability));
            }
        }

        private static void WireSettlementStatus(EffectorSettingObject fx,
            string key, AthleteAbilityFlags ability)
        {
            // Layer = settled bonus (0..cap). Designed conversion by
            // ability flag; numbers are user-veto defaults.
            switch (ability)
            {
                case AthleteAbilityFlags.Aggressive:
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, key, 2f, 12);
                    break;
                case AthleteAbilityFlags.Defence:
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, key, 2f, 12);
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded, key, 15f, 12);
                    break;
                case AthleteAbilityFlags.Farming:
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            int layers = Math.Min(12,
                                EquipmentSystems.StatusLayer(unit, key));
                            return layers <= 0 ? TraitsCommon.Empty()
                                : TraitsCommon.Gold(unit, layers);
                        });
                    break;
                case AthleteAbilityFlags.Reflection:
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded, key, 1f, 12);
                    break;
                case AthleteAbilityFlags.Exercise:
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.CriticalChance_ExtraAdded, key, 0.005f, 12);
                    break;
            }
            ObjectiveEffectors.Attach(fx);
        }

        public static int Register(SettingObjectLoadedContext context)
        {
            if (context == null) return 0;
            if (!TraitsOptions.PersonalitiesOn)
            {
                Debug.Log("[GodfatherAIO][Traits] Career personalities not " +
                          "registered (toggle off): pool exclusion by non-registration.");
                return 0;
            }

            List<AthletePersonalitySettingObject> built =
                CareerPersonalities.BuildSettingObjects();
            int count = 0;
            for (int i = 0; i < built.Count; i++)
            {
                CareerPersonalityEntry entry = CareerPersonalities.All[i];
                try
                {
                    AthletePersonalitySettingObject obj = null;
                    try { obj = context.GetObject<AthletePersonalitySettingObject>(entry.Key); }
                    catch (Exception) { }
                    if (obj == null)
                    {
                        obj = built[i];
                        // Neutral generation fields: SR rarity is already
                        // set by Heroes; no contract preferences until
                        // their semantics are confirmed in-game.
                        obj.rarity = AthletePersonalityRarity.SR;
                        obj.teamBuildingCostPercentage = 0;
                        obj.emotionChance = new Vector2Int(0, 0);
                        obj.needPrefers.Clear();
                        context.AddObject(obj);
                    }
                    if (TraitsCommon.MarkWired(obj)) Wire(entry, i, obj);
                    count++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Traits] Personality " + entry.Id +
                                     " registration failed: " + ex.Message);
                }
            }
            Debug.Log("[GodfatherAIO][Traits] Career personalities registered=" +
                      count + "/10 with settlement missions.");
            return count;
        }

        private static void Wire(CareerPersonalityEntry entry, int index,
            AthletePersonalitySettingObject obj)
        {
            EffectorSettingObject fx = obj.effector;
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBattleStart,
                ctx => Settle(entry, index, ctx));
            // Retry: hero unit may not be assigned at battle start.
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBattleTurnStartOne,
                ctx => Settle(entry, index, ctx));
            ObjectiveEffectors.Attach(fx);
        }

        private static Mission Settle(CareerPersonalityEntry entry, int index,
            BehaviourOpInvokeContext ctx)
        {
            try
            {
                if (!TraitsOptions.PersonalitiesOn) return TraitsCommon.Empty();
                LogicEntity_Athlete athlete = TraitsCommon.ResolveAthlete(ctx);
                LogicEntity_Unit hero = TraitsCommon.ResolveHero(ctx);
                if (athlete == null || hero == null) return TraitsCommon.Empty();

                LogicEntity_Battle battle = null;
                try { battle = hero.GetProperty_Battle(); } catch (Exception) { }
                string settleKey = (battle != null ? battle.Id.ToString() : "nobattle") +
                                   ":" + athlete.Id + ":" + entry.Key;
                if (Settled.Contains(settleKey)) return TraitsCommon.Empty();

                long record = ReadRecord(athlete, entry.Metric);
                int bonus = entry.ComputeBonus(record);
                Settled.Add(settleKey);
                if (Settled.Count > 4096) Settled.Clear();
                TraitsOptions.TraceLog("Personality " + entry.Key + " record=" +
                                       record + " bonus=" + bonus + ".");
                if (bonus <= 0) return TraitsCommon.Empty();

                string key = SettlementKey(index);
                Mission clear = EquipmentSystems.RemoveStatus(hero, key);
                Mission apply = EquipmentSystems.AddStatus(hero, key, bonus, 0f, hero.Id);
                return TraitsCommon.Seq(clear, apply);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Personality settlement " +
                                 entry.Key + " failed: " + ex.Message);
                return TraitsCommon.Empty();
            }
        }

        /// <summary>Lifetime career record from the game's own counters.
        /// VisionScore has no direct counter; Keen Eye uses a documented
        /// proxy (objective participation). HealingDone is unused by the
        /// current 10 personalities and proxies to assists.</summary>
        public static long ReadRecord(LogicEntity_Athlete athlete, CareerRecordMetric metric)
        {
            if (athlete == null) return 0;
            try
            {
                const StatTimeRangeTypes total = StatTimeRangeTypes.Total;
                const StatTypes sum = StatTypes.Sum;
                double value;
                switch (metric)
                {
                    case CareerRecordMetric.Kills:
                        value = athlete.GetProperty_CountKill(total, sum); break;
                    case CareerRecordMetric.Assists:
                        value = athlete.GetProperty_CountAssist(total, sum); break;
                    case CareerRecordMetric.Deaths:
                        value = athlete.GetProperty_CountDie(total, sum); break;
                    case CareerRecordMetric.Wins:
                        value = athlete.GetProperty_CountWinBattleHero(total, false);
                        if (value <= 0) value = athlete.GetProperty_CountFightWin(total, sum);
                        break;
                    case CareerRecordMetric.MvpCount:
                        value = athlete.GetProperty_CountMvp(total, sum); break;
                    case CareerRecordMetric.Objectives:
                        value = athlete.GetProperty_CountKillMonster(total, sum) +
                                5.0 * athlete.GetProperty_CountWinDragon(total, sum);
                        break;
                    case CareerRecordMetric.DamageDealt:
                        value = athlete.GetProperty_CountDealDamage(total, sum); break;
                    case CareerRecordMetric.HealingDone:
                        value = athlete.GetProperty_CountAssist(total, sum); break;
                    case CareerRecordMetric.VisionScore:
                        value = athlete.GetProperty_CountKillMonster(total, sum) +
                                10.0 * athlete.GetProperty_CountWinDragon(total, sum);
                        break;
                    case CareerRecordMetric.GoldEarned:
                        value = athlete.GetProperty_CountGold(total, sum); break;
                    default:
                        value = 0; break;
                }
                if (double.IsNaN(value) || value <= 0) return 0;
                return value >= long.MaxValue ? long.MaxValue : (long)value;
            }
            catch (Exception) { return 0; }
        }
    }
}

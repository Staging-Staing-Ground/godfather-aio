using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.UnitSystem;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.GameSystem.StatusSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Equipment
{
    /// <summary>
    /// Shared subsystems for the merged equipment set: grievous wounds,
    /// penetration, execute, revive stacks, and the three charge resources
    /// (mana / ability haste / move-speed). Each subsystem is a first-class
    /// unit status (layer = stacks/charge) plus small helpers, so items
    /// declare usage instead of re-implementing mechanics.
    ///
    /// Known unknowns (verify in-game):
    /// - Behaviour-op parameter layouts for damage events are not documented;
    ///   handlers defensively scan ParamList for the other unit / first
    ///   number and no-op when absent.
    /// - Property-op combiner semantics for CureMultiplier etc. are assumed
    ///   additive contributions (grievous = -0.5, +25% healing = +0.25).
    /// - Penetration values are assumed fractional (0.40 = 40%); Serpent's
    ///   Fang flat 15 may need rescaling once the unit is confirmed.
    /// - Mana payoff: every 20 consumed sets a -1 cost override on the
    ///   hero's current hand cards (DoSetCardEnergyCostOverride); override
    ///   persistence/stacking across draws is unverified in-game.
    /// - Move-speed payoff grants the derived roam card (DerivedCards);
    ///   whether no-target derived cards are directly playable is
    ///   unverified in-game.
    /// </summary>
    internal static class EquipmentSystems
    {
        public const string GrievousKey = "STATUS_AIO_GRIEVOUS_WOUNDS";
        public const string BurnKey = "STATUS_AIO_BURN";
        public const string ArmorShredKey = "STATUS_AIO_ARMOR_SHRED";
        public const string ManaKey = "STATUS_AIO_MANA";
        public const string HasteKey = "STATUS_AIO_ABILITY_HASTE";
        public const string MoveSpeedKey = "STATUS_AIO_MOVE_SPEED";
        public const string ReviveStackKey = "STATUS_AIO_REVIVE_STACK";
        public const string MejaiStackKey = "STATUS_AIO_MEJAI_STACK";
        public const string JakShoChargeKey = "STATUS_AIO_JAKSHO_CHARGE";
        public const string JakShoArmorKey = "STATUS_AIO_JAKSHO_ARMOR";
        public const string RodGrowthKey = "STATUS_AIO_ROD_OF_AGES_GROWTH";
        public const string HeartsteelGrowthKey = "STATUS_AIO_HEARTSTEEL_GROWTH";
        public const string AbyssalAuraKey = "STATUS_AIO_ABYSSAL_AURA";
        public const string KnightsVowChargeKey = "STATUS_AIO_KNIGHTS_VOW_CHARGE";
        public const string LocketChargeKey = "STATUS_AIO_LOCKET_CHARGE";
        public const string RedemptionChargeKey = "STATUS_AIO_REDEMPTION_CHARGE";
        public const string ShurelyasChargeKey = "STATUS_AIO_SHURELYAS_CHARGE";
        // Phase 4B generic statuses shared by the Hero-only items.
        public const string SlowKey = "STATUS_AIO_SLOW";
        public const string SpeedBuffKey = "STATUS_AIO_SPEED_BUFF";
        public const string AttackBuffKey = "STATUS_AIO_ATTACK_BUFF";
        public const string ArmorBuffKey = "STATUS_AIO_ARMOR_BUFF";
        public const string ResistanceBuffKey = "STATUS_AIO_RESISTANCE_BUFF";
        public const string VulnerabilityKey = "STATUS_AIO_VULNERABILITY";
        public const string RegenKey = "STATUS_AIO_REGEN";
        public const string AdaptivePhysicalKey = "STATUS_AIO_ADAPTIVE_PHYSICAL";
        public const string AdaptiveMagicalKey = "STATUS_AIO_ADAPTIVE_MAGICAL";
        public const string MarkKey = "STATUS_AIO_MARK";

        /// <summary>Per-item stack-counter status key (Phase 4B).</summary>
        public static string StackKey(string slug) { return "STATUS_AIO_STACK_" + slug.ToUpperInvariant(); }
        /// <summary>Per-item cooldown status key (Phase 4B).</summary>
        public static string CooldownKey(string slug) { return "STATUS_AIO_COOLDOWN_" + slug.ToUpperInvariant(); }

        private static readonly Dictionary<string, UnitStatusSetting> Settings =
            new Dictionary<string, UnitStatusSetting>();

        // Per-unit mana bookkeeping (cap from items, consumed total for
        // transform lines). Keyed by unit entity id; battle-scoped in
        // practice because unit entities are respawned per battle.
        internal static readonly Dictionary<Guid, int> ManaCapByUnit = new Dictionary<Guid, int>();
        internal static readonly Dictionary<Guid, int> ManaConsumedByUnit = new Dictionary<Guid, int>();

        private static bool _inHandler;

        public static Mission Empty()
        {
            return Missions.Composite.Sequential();
        }

        /// <summary>Re-entry guard for damage handlers that deal damage.</summary>
        public static bool TryEnterHandler()
        {
            if (_inHandler) return false;
            _inHandler = true;
            return true;
        }

        public static void ExitHandler()
        {
            _inHandler = false;
        }

        public static LogicEntity_Unit InvokerUnit(BehaviourOpInvokeContext context)
        {
            return context?.InvokerEntity as LogicEntity_Unit;
        }

        public static LogicEntity_Unit InvokerUnit(PropertyOpInvokeContext context)
        {
            return context?.InvokerEntity as LogicEntity_Unit;
        }

        /// <summary>First unit in the param list that is not the invoker.</summary>
        public static LogicEntity_Unit OtherUnit(BehaviourOpInvokeContext context)
        {
            LogicEntity_Unit self = InvokerUnit(context);
            if (context?.ParamList == null) return null;
            foreach (Value v in context.ParamList)
            {
                var unit = v.AsObj<LogicEntity_Unit>();
                if (unit != null && (self == null || unit.Id != self.Id)) return unit;
            }
            return null;
        }

        /// <summary>First numeric param (damage amount in damage events).</summary>
        public static float FirstNumber(BehaviourOpInvokeContext context)
        {
            if (context?.ParamList == null) return 0f;
            foreach (Value v in context.ParamList)
            {
                if (v.IsNumber) return v.AsFloat();
            }
            return 0f;
        }

        public static UnitStatusSetting GetStatus(string key)
        {
            UnitStatusSetting setting;
            if (Settings.TryGetValue(key, out setting)) return setting;
            setting = SettingCenter.GetSetting<UnitStatusSetting>(key);
            if (setting != null) Settings[key] = setting;
            return setting;
        }

        public static int StatusLayer(LogicEntity_Unit unit, string key)
        {
            try
            {
                UnitStatusSetting setting = GetStatus(key);
                if (unit == null || setting == null) return 0;
                LogicEntity_UnitStatus status = unit.GetProperty_FirstUnitStatusBySetting(setting);
                return status == null ? 0 : (int)Math.Round(status.GetProperty_ParamLayer());
            }
            catch (Exception) { return 0; }
        }

        public static Mission AddStatus(LogicEntity_Unit unit, string key, int layer, float lifeTime, Guid sourceId)
        {
            try
            {
                UnitStatusSetting setting = GetStatus(key);
                if (unit == null || setting == null || layer == 0) return Empty();
                return unit.GetBehaviour_DoStatusAdd(
                    setting, lifeTime, layer,
                    Value.Null, Value.Null, Value.Null, Value.Null, sourceId) ?? Empty();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] AddStatus " + key + " failed: " + ex.Message);
                return Empty();
            }
        }

        public static Mission RemoveStatus(LogicEntity_Unit unit, string key)
        {
            try
            {
                UnitStatusSetting setting = GetStatus(key);
                if (unit == null || setting == null) return Empty();
                return unit.GetBehaviour_DoStatusRemoveBySetting(setting) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        // ---- subsystem entry points used by item effects ----

        public static Mission ApplyGrievousWounds(LogicEntity_Unit target, Guid sourceId)
        {
            if (!AioOptions.Get(AioOptions.EquipmentGrievousWounds)) return Empty();
            return AddStatus(target, GrievousKey, 1, 3f, sourceId);
        }

        /// <summary>Execute: victim at/below threshold fraction of max HP dies.
        /// Equipment-effect damage is excluded by the re-entry guard.</summary>
        public static Mission TryExecute(LogicEntity_Unit victim, float thresholdFraction)
        {
            if (!AioOptions.Get(AioOptions.EquipmentExecute)) return Empty();
            try
            {
                if (victim == null || !victim.GetProperty_IsFightAlive()) return Empty();
                float pct = victim.GetProperty_FightHpPercentage();
                if (pct > 0f && pct <= thresholdFraction)
                {
                    return victim.GetBehaviour_DoFightDamageKill(victim) ?? Empty();
                }
            }
            catch (Exception) { }
            return Empty();
        }

        public static void AddManaCap(LogicEntity_Unit unit, int cap)
        {
            if (unit == null || !AioOptions.Get(AioOptions.EquipmentMana)) return;
            int current;
            ManaCapByUnit.TryGetValue(unit.Id, out current);
            ManaCapByUnit[unit.Id] = Math.Max(current, cap);
        }

        public static int ManaCap(LogicEntity_Unit unit)
        {
            int cap;
            return unit != null && ManaCapByUnit.TryGetValue(unit.Id, out cap) ? cap : 0;
        }

        /// <summary>Per-round charge tick shared by mana/haste/move-speed.
        /// Returns missions for payoffs that are implemented (haste draw).</summary>
        public static Mission ChargeTick(LogicEntity_Unit unit, Guid sourceId,
            int manaGain, int hasteGain, int moveSpeedGain)
        {
            var missions = new List<Mission>();
            try
            {
                if (unit == null) return Empty();

                if (manaGain > 0 && AioOptions.Get(AioOptions.EquipmentMana))
                {
                    int cap = ManaCap(unit);
                    int have = StatusLayer(unit, ManaKey);
                    int gain = cap > 0 ? Math.Min(manaGain, Math.Max(0, cap - have)) : manaGain;
                    if (gain > 0) missions.Add(AddStatus(unit, ManaKey, gain, 0f, sourceId));
                    // Consume 20 mana -> -1 cost on the hero's hand cards.
                    // Consumption is also tracked for transform lines.
                    int mana = StatusLayer(unit, ManaKey);
                    while (mana >= 20)
                    {
                        missions.Add(AddStatus(unit, ManaKey, -20, 0f, sourceId));
                        int consumed;
                        ManaConsumedByUnit.TryGetValue(unit.Id, out consumed);
                        ManaConsumedByUnit[unit.Id] = consumed + 20;
                        mana -= 20;
                        ReduceHandCardCosts(unit, 1);
                    }
                }

                if (hasteGain > 0 && AioOptions.Get(AioOptions.EquipmentAbilityHaste))
                {
                    missions.Add(AddStatus(unit, HasteKey, hasteGain, 0f, sourceId));
                    int haste = StatusLayer(unit, HasteKey);
                    while (haste >= 20)
                    {
                        missions.Add(AddStatus(unit, HasteKey, -20, 0f, sourceId));
                        haste -= 20;
                        LogicEntity_BattleTeam team = unit.GetProperty_Team();
                        if (team != null)
                        {
                            // Documented payoff: draw 1 extra hero skill card.
                            // Standard draw is the closest confident API.
                            missions.Add(team.GetBehaviour_DoDrawCardsStandard(1) ?? Empty());
                        }
                    }
                }

                if (moveSpeedGain > 0 && AioOptions.Get(AioOptions.EquipmentMoveSpeed))
                {
                    missions.Add(AddStatus(unit, MoveSpeedKey, moveSpeedGain, 0f, sourceId));
                    int speed = StatusLayer(unit, MoveSpeedKey);
                    while (speed >= 20)
                    {
                        missions.Add(AddStatus(unit, MoveSpeedKey, -20, 0f, sourceId));
                        speed -= 20;
                        // Payoff: 0-cost roam derived card into hand.
                        missions.Add(DerivedCards.Grant(unit, DerivedCards.SpeedBonusKey));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] ChargeTick failed: " + ex.Message);
            }
            return missions.Count == 0 ? Empty() : Missions.Composite.Sequential(missions.ToArray());
        }

        /// <summary>-amount cost override on every card currently in the
        /// hero's hand. TODO(verify in-game): override persistence when
        /// cards are redrawn/discarded, and interaction with other cost
        /// overrides (last write wins is assumed).</summary>
        public static void ReduceHandCardCosts(LogicEntity_Unit hero, int amount)
        {
            try
            {
                LogicEntity_BattleTeam team = hero?.GetProperty_Team();
                if (team == null || amount <= 0) return;
                var values = new List<Value>();
                team.GetProperty_CardsStateHero(BattleCardStates.Hand, hero, values);
                foreach (Value v in values)
                {
                    LogicEntity_BattleCard card = v.AsObj<LogicEntity_BattleCard>();
                    if (card == null) continue;
                    int cost = card.GetProperty_CostResult();
                    if (cost <= 0) cost = card.GetProperty_CostCurrent();
                    if (cost <= 0) continue;
                    card.GetBehaviour_DoSetCardEnergyCostOverride(
                        true, Math.Max(0, cost - amount));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] ReduceHandCardCosts failed: " + ex.Message);
            }
        }

        /// <summary>Alive enemy heroes within radius cells of the unit.
        /// teamCode semantics confirmed from the game assembly:
        /// 0 = own team, 1 = enemy team, negative = all.</summary>
        public static List<LogicEntity_Unit> NearbyEnemyHeroes(LogicEntity_Unit unit, int radius)
        {
            var result = new List<LogicEntity_Unit>();
            try
            {
                if (unit == null) return result;
                var values = new List<Value>();
                unit.GetProperty_UnitsNearby(radius, 1, UnitTypes.Hero, false, false, values);
                foreach (Value v in values)
                {
                    LogicEntity_Unit other = v.AsObj<LogicEntity_Unit>();
                    if (other != null && other.Id != unit.Id) result.Add(other);
                }
            }
            catch (Exception) { }
            return result;
        }


        /// <summary>Heroes around a center unit. teamCode is relative to the
        /// center: 0 = center's team, 1 = opposing team.</summary>
        public static List<LogicEntity_Unit> HeroesAround(LogicEntity_Unit center, int radius, int teamCode)
        {
            var result = new List<LogicEntity_Unit>();
            try
            {
                if (center == null) return result;
                var values = new List<Value>();
                center.GetProperty_UnitsNearby(radius, teamCode, UnitTypes.Hero, false, false, values);
                foreach (Value v in values)
                {
                    LogicEntity_Unit other = v.AsObj<LogicEntity_Unit>();
                    if (other != null && other.Id != center.Id) result.Add(other);
                }
            }
            catch (Exception) { }
            return result;
        }

        public static List<LogicEntity_Unit> NearbyAllyHeroes(LogicEntity_Unit unit, int radius)
        {
            return HeroesAround(unit, radius, 0);
        }

        /// <summary>All alive heroes on the unit's team (including itself)
        /// or the opposing team, via the battle entity.</summary>
        public static List<LogicEntity_Unit> TeamHeroes(LogicEntity_Unit unit, bool allies)
        {
            var result = new List<LogicEntity_Unit>();
            try
            {
                LogicEntity_Battle battle = unit?.GetProperty_Battle();
                if (battle == null) return result;
                var values = new List<Value>();
                battle.GetProperty_UnitHeroAliveAll(values);
                foreach (Value v in values)
                {
                    LogicEntity_Unit other = v.AsObj<LogicEntity_Unit>();
                    if (other == null) continue;
                    bool same = other.GetProperty_Team() != null && unit.GetProperty_Team() != null && other.GetProperty_Team().Id == unit.GetProperty_Team().Id;
                    if (same == allies) result.Add(other);
                }
            }
            catch (Exception) { }
            return result;
        }

        public static LogicEntity_Unit LowestHpAlly(LogicEntity_Unit unit)
        {
            LogicEntity_Unit best = null; float bestPct = float.MaxValue;
            foreach (LogicEntity_Unit ally in TeamHeroes(unit, true))
            {
                try
                {
                    float pct = ally.GetProperty_HpPercentage();
                    if (pct < bestPct) { bestPct = pct; best = ally; }
                }
                catch (Exception) { }
            }
            return best;
        }

        public static LogicEntity_Unit LowestHpEnemy(LogicEntity_Unit unit)
        {
            LogicEntity_Unit best = null; float bestPct = float.MaxValue;
            foreach (LogicEntity_Unit enemy in TeamHeroes(unit, false))
            {
                try
                {
                    float pct = enemy.GetProperty_HpPercentage();
                    if (pct < bestPct) { bestPct = pct; best = enemy; }
                }
                catch (Exception) { }
            }
            return best;
        }

        public static LogicEntity_Unit HighestAttackEnemy(LogicEntity_Unit unit)
        {
            LogicEntity_Unit best = null; float bestAtk = -1f;
            foreach (LogicEntity_Unit enemy in TeamHeroes(unit, false))
            {
                try
                {
                    float atk = enemy.GetProperty_Attack();
                    if (atk > bestAtk) { bestAtk = atk; best = enemy; }
                }
                catch (Exception) { }
            }
            return best;
        }

        /// <summary>Add stack layers up to a cap; returns the mission.</summary>
        public static Mission AddStacks(LogicEntity_Unit unit, string slug, int delta, int cap, Guid sourceId)
        {
            if (unit == null || delta == 0) return Empty();
            int have = StatusLayer(unit, StackKey(slug));
            int want = Math.Max(0, Math.Min(cap, have + delta));
            return want == have ? Empty() : AddStatus(unit, StackKey(slug), want - have, 0f, sourceId);
        }

        public static int Stacks(LogicEntity_Unit unit, string slug)
        {
            return StatusLayer(unit, StackKey(slug));
        }

        /// <summary>True when the item's cooldown status is absent; starts
        /// the cooldown (lifetime in turns, assumed) when it returns true
        /// via the out mission.</summary>
        public static bool TryStartCooldown(LogicEntity_Unit unit, string slug, float turns, Guid sourceId, out Mission mission)
        {
            mission = Empty();
            if (unit == null) return false;
            if (StatusLayer(unit, CooldownKey(slug)) > 0) return false;
            mission = AddStatus(unit, CooldownKey(slug), 1, turns, sourceId);
            return true;
        }

        /// <summary>Dispel statuses of a type (cleanse negative / strip
        /// positive). Source-value semantics are unverified; failures no-op.</summary>
        public static Mission Dispel(LogicEntity_Unit unit, StatusTypes type)
        {
            try
            {
                if (unit == null) return Empty();
                return unit.GetBehaviour_DoDispelUnitStatus(Value.NewObj(unit), type, false) ?? Empty();
            }
            catch (Exception) { return Empty(); }
        }

        // ---- status registration ----

        private struct StatusDef
        {
            public string Key; public string NameZh; public StatusTypes Type; public int Index; public string Icon;
        }

        public static void RegisterStatuses(SettingObjectLoadedContext context)
        {
            var defs = new List<StatusDef>
            {
                new StatusDef { Key = GrievousKey, NameZh = "重伤", Type = StatusTypes.Negative, Index = 1, Icon = "grievous_wounds" },
                new StatusDef { Key = BurnKey, NameZh = "折磨灼烧", Type = StatusTypes.Negative, Index = 2, Icon = "burn" },
                new StatusDef { Key = ArmorShredKey, NameZh = "破甲", Type = StatusTypes.Negative, Index = 3, Icon = "armor_shred" },
                new StatusDef { Key = ManaKey, NameZh = "法力值", Type = StatusTypes.Mechanism, Index = 4, Icon = "mana" },
                new StatusDef { Key = HasteKey, NameZh = "技能急速", Type = StatusTypes.Mechanism, Index = 5, Icon = "ability_haste" },
                new StatusDef { Key = MoveSpeedKey, NameZh = "移动速度充能", Type = StatusTypes.Mechanism, Index = 6, Icon = "move_speed" },
                new StatusDef { Key = ReviveStackKey, NameZh = "复活充能", Type = StatusTypes.Positive, Index = 7, Icon = "revive_stack" },
                new StatusDef { Key = MejaiStackKey, NameZh = "荣耀层数", Type = StatusTypes.Positive, Index = 8 },
                new StatusDef { Key = JakShoChargeKey, NameZh = "千变者充能", Type = StatusTypes.Mechanism, Index = 9 },
                new StatusDef { Key = JakShoArmorKey, NameZh = "千变者护甲", Type = StatusTypes.Positive, Index = 10 },
                new StatusDef { Key = RodGrowthKey, NameZh = "时光成长", Type = StatusTypes.Positive, Index = 11 },
                new StatusDef { Key = HeartsteelGrowthKey, NameZh = "心之钢成长", Type = StatusTypes.Positive, Index = 12 },
                new StatusDef { Key = AbyssalAuraKey, NameZh = "深渊侵蚀", Type = StatusTypes.Negative, Index = 13 },
                new StatusDef { Key = KnightsVowChargeKey, NameZh = "骑士之誓充能", Type = StatusTypes.Mechanism, Index = 14, Icon = "make_sacrifices" },
                new StatusDef { Key = LocketChargeKey, NameZh = "钢铁烈阳充能", Type = StatusTypes.Mechanism, Index = 15 },
                new StatusDef { Key = RedemptionChargeKey, NameZh = "救赎充能", Type = StatusTypes.Mechanism, Index = 16 },
                new StatusDef { Key = ShurelyasChargeKey, NameZh = "舒瑞娅充能", Type = StatusTypes.Mechanism, Index = 17, Icon = "move_speed" },
                new StatusDef { Key = SlowKey, NameZh = "迟缓", Type = StatusTypes.Negative, Index = 18 },
                new StatusDef { Key = SpeedBuffKey, NameZh = "疾风", Type = StatusTypes.Positive, Index = 19 },
                new StatusDef { Key = AttackBuffKey, NameZh = "战意", Type = StatusTypes.Positive, Index = 20 },
                new StatusDef { Key = ArmorBuffKey, NameZh = "坚甲", Type = StatusTypes.Positive, Index = 21 },
                new StatusDef { Key = ResistanceBuffKey, NameZh = "抗性强化", Type = StatusTypes.Positive, Index = 22 },
                new StatusDef { Key = VulnerabilityKey, NameZh = "易伤", Type = StatusTypes.Negative, Index = 23 },
                new StatusDef { Key = RegenKey, NameZh = "再生", Type = StatusTypes.Positive, Index = 24 },
                new StatusDef { Key = AdaptivePhysicalKey, NameZh = "物理适应", Type = StatusTypes.Positive, Index = 25 },
                new StatusDef { Key = AdaptiveMagicalKey, NameZh = "魔法适应", Type = StatusTypes.Positive, Index = 26 },
                new StatusDef { Key = MarkKey, NameZh = "标记", Type = StatusTypes.Negative, Index = 27 },
            };
            // Per-item stack/cooldown counters for the 62 Hero-only items.
            int nextIndex = 100;
            foreach (EquipmentEntry entry in EquipmentRegistry.All)
            {
                if (entry.Source != "hero-battleground") continue;
                defs.Add(new StatusDef { Key = StackKey(entry.Slug), NameZh = entry.NameZh + "层数", Type = StatusTypes.Positive, Index = nextIndex++ });
                defs.Add(new StatusDef { Key = CooldownKey(entry.Slug), NameZh = entry.NameZh + "冷却", Type = StatusTypes.Mechanism, Index = nextIndex++ });
            }
            // Phase 7C: stack/cooldown counters for hero-exclusive items
            // (appended after the 62 so existing status GUIDs are stable).
            foreach (ExclusiveEntry entry in ExclusiveEquipment.All)
            {
                defs.Add(new StatusDef { Key = StackKey(entry.Slug), NameZh = entry.NameZh + "层数", Type = StatusTypes.Positive, Index = nextIndex++ });
                defs.Add(new StatusDef { Key = CooldownKey(entry.Slug), NameZh = entry.NameZh + "冷却", Type = StatusTypes.Mechanism, Index = nextIndex++ });
            }

            foreach (StatusDef def in defs)
            {
                try
                {
                    var obj = new UnitStatusSettingObject
                    {
                        Id = def.Index < 100
                            ? Guid.Parse("a10a0002-7c3d-4e21-9b5a-0000000002" + def.Index.ToString("00"))
                            : Guid.Parse("a10a0002-7c3d-4e21-9b5a-00000001" + def.Index.ToString("0000")),
                        statusType = def.Type,
                        showType = UnitStatusSetting.ShowTypes.All,
                        effectTipShowType = UnitStatusSetting.ShowTypes.All,
                        sameSourceMergeType = StatusMergeTypes.Merge,
                        differSourceMergeType = StatusMergeTypes.Merge,
                        layerCombineSetting = new SettingRef<ValueCombinerSetting>(BuiltinValueCombinerSettings.Number_Sum),
                    };
                    obj.name = def.Key;
                    obj.ShowName = def.NameZh;
                    if (!string.IsNullOrEmpty(def.Icon))
                        obj.statusTextureUrl = "Texture/status/" + def.Icon + ".png";
                    WireStatusEffector(def.Key, obj.effector);
                    context.AddObject(obj);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Equipment] Status " + def.Key + " registration failed: " + ex.Message);
                }
            }
        }

        private static void WireStatusEffector(string key, EffectorSettingObject effector)
        {
            switch (key)
            {
                case GrievousKey:
                    // -50% healing received (assumed additive combiner).
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.CureMultiplier,
                        ctx => ctx.AddValue(Value.New(-0.5f)));
                    break;
                case ArmorShredKey:
                    // -10 armor per layer, capped at 6 layers by applier.
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded,
                        ctx =>
                        {
                            LogicEntity_Unit unit = InvokerUnit(ctx);
                            int layers = Math.Min(6, StatusLayer(unit, ArmorShredKey));
                            ctx.AddValue(Value.New(-10f * layers));
                        });
                    break;
                case JakShoArmorKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(25f)));
                    break;
                case RodGrowthKey:
                    // Layer = growth stacks (max 20, capped by applier):
                    // +1 attack and +10 max HP per stack.
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            (float)Math.Min(20, StatusLayer(InvokerUnit(ctx), RodGrowthKey)))));
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            10f * Math.Min(20, StatusLayer(InvokerUnit(ctx), RodGrowthKey)))));
                    break;
                case HeartsteelGrowthKey:
                    // Layer = permanent max HP gained from procs.
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            (float)StatusLayer(InvokerUnit(ctx), HeartsteelGrowthKey))));
                    break;
                case AbyssalAuraKey:
                    // Nearby-enemy aura: -10 magical defence resistance.
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(-10f)));
                    break;

                case SlowKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            -5f * Math.Min(3, StatusLayer(InvokerUnit(ctx), SlowKey)))));
                    break;
                case SpeedBuffKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(3, StatusLayer(InvokerUnit(ctx), SpeedBuffKey)))));
                    break;
                case AttackBuffKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(10, StatusLayer(InvokerUnit(ctx), AttackBuffKey)))));
                    break;
                case ArmorBuffKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(10, StatusLayer(InvokerUnit(ctx), ArmorBuffKey)))));
                    break;
                case ResistanceBuffKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(10, StatusLayer(InvokerUnit(ctx), ResistanceBuffKey)))));
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(10, StatusLayer(InvokerUnit(ctx), ResistanceBuffKey)))));
                    break;
                case VulnerabilityKey:
                    // +5% damage taken per layer (assumed fractional combiner).
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityPhysical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            0.05f * Math.Min(5, StatusLayer(InvokerUnit(ctx), VulnerabilityKey)))));
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            0.05f * Math.Min(5, StatusLayer(InvokerUnit(ctx), VulnerabilityKey)))));
                    break;
                case MarkKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(-5f)));
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityPhysical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(0.10f)));
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(0.10f)));
                    break;
                case AdaptivePhysicalKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(6, StatusLayer(InvokerUnit(ctx), AdaptivePhysicalKey)))));
                    break;
                case AdaptiveMagicalKey:
                    effector.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(
                            5f * Math.Min(6, StatusLayer(InvokerUnit(ctx), AdaptiveMagicalKey)))));
                    break;
                case RegenKey:
                    effector.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            int layers = StatusLayer(unit, RegenKey);
                            if (layers <= 0) return Empty();
                            try
                            {
                                return unit.GetBehaviour_DoBattleHealValue(15f * layers, true, unit) ?? Empty();
                            }
                            catch (Exception) { return Empty(); }
                        });
                    break;
                case BurnKey:
                    // 4% max HP magic damage per fight turn, non-lethal intent:
                    // clamp so it cannot reduce below 1 HP where HP is readable.
                    effector.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightUnitTurnStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = InvokerUnit(ctx);
                            if (unit == null || !TryEnterHandler()) return Empty();
                            try
                            {
                                float dmg = unit.GetProperty_MaxHp() * 0.04f;
                                int hp = unit.GetProperty_Hp();
                                if (hp > 1) dmg = Math.Min(dmg, hp - 1);
                                if (dmg <= 0f) return Empty();
                                return unit.GetBehaviour_DoFightDamageDealFixed(
                                    unit, dmg, false, false, true, false, 0f,
                                    false, false, false, false, false, true, true) ?? Empty();
                            }
                            catch (Exception) { return Empty(); }
                            finally { ExitHandler(); }
                        });
                    break;
            }
        }
    }
}

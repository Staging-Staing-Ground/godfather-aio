using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using GameMain.BattleSystem;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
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
    /// Phase 5C trait effector missions for the 30 role traits.
    ///
    /// Heroes registers the traits as inert stubs (canLearn=false). This
    /// block runs after Heroes in OnSettingObjectLoaded, retrieves those
    /// same setting objects, attaches effector missions, and flips
    /// canLearn only when the criteria in <see cref="CanLearnCriteriaMet"/>
    /// hold. If Heroes did not register a trait (e.g. parent wiring calls
    /// Traits alone), the trait is built and registered here instead —
    /// never both, so no duplicate GUIDs.
    ///
    /// All numbers are designed defaults (original trait text/numbers are
    /// undocumented; user veto). Effects scale with trait skill level
    /// 1..4. Collection-path traits (slot 3 of each kind) carry an
    /// explicit cost as a negative property contribution, never a hidden
    /// stat edit. Synergy-path traits (slot 2) condition their payoff on
    /// a nearby ally / assist / heal-shield interaction.
    /// </summary>
    internal static class TraitEffectors
    {
        [Flags]
        internal enum Hook
        {
            None = 0,
            Phase = 1,
            Deal = 2,
            Take = 4,
            KillAssist = 8,
            HealShieldAlly = 16,
            Move = 32,
            EnterWild = 64,
            GainEquipment = 128,
        }

        internal sealed class TraitDef
        {
            public Hook Hooks;
            // Per-level property contributions (0 = none).
            public float Attack, Armor, MaxHp, Speed, Crit, HealMult, ExpRatio;
            public string EffectZh;
            public string EffectEn;
        }

        // Order matches RoleTraitRegistry.All:
        // top/jug/mid/adc/sup x (combat1..3, development1..3).
        private static readonly TraitDef[] Defs =
        {
            // ---- TOP ----
            D(Hook.Phase, atk: 4, zh: "每级+4攻击。阶段开始时若附近有敌方英雄，获得30/级护盾。",
              en: "+4 Attack per level. At phase start, gain 30 shield per level if an enemy hero is nearby."),
            D(Hook.Take, armor: 6, hp: 40, zh: "每级+6护甲、+40生命上限。受到伤害时获得相当于该伤害15%的护盾（每级上限20）。",
              en: "+6 Armor and +40 max HP per level. When damaged, gain a shield for 15% of it (cap 20 per level)."),
            D(Hook.Deal, armor: -3, zh: "收藏：造成伤害时使目标迟缓并额外造成10/级伤害。代价：每级-3护甲。",
              en: "Collection: damaging a target slows it and deals 10 bonus damage per level. Cost: -3 Armor per level."),
            D(Hook.Phase, exp: 0.02f, zh: "每级+2%经验获取。阶段开始时获得5/级金币。",
              en: "+2% experience gain per level. Gain 5 gold per level at phase start."),
            D(Hook.Phase, zh: "阶段开始时获得4/级金币；若附近没有友方英雄，获得战意层数。",
              en: "Gain 4 gold per level at phase start; if no ally is nearby, gain Battle Fury layers."),
            D(Hook.Phase, hp: -20, zh: "收藏：每3个阶段为生命比例最低的友方英雄提供40/级护盾。代价：每级-20生命上限。",
              en: "Collection: every 3 phases, shield the lowest-HP ally for 40 per level. Cost: -20 max HP per level."),
            // ---- JUG ----
            D(Hook.EnterWild, atk: 3, zh: "每级+3攻击。进入野区时获得战意层数。",
              en: "+3 Attack per level. Entering the jungle grants Battle Fury layers."),
            D(Hook.KillAssist, zh: "协同：击杀或助攻时获得疾风层数；助攻时队伍额外回复1点战术点（每阶段至多一次）。",
              en: "Synergy: kills/assists grant Speed layers; assists also refund 1 tactical point (once per phase)."),
            D(Hook.KillAssist, atk: -2, zh: "收藏：击杀时获得15/级金币。代价：每级-2攻击。",
              en: "Collection: kills grant 15 gold per level. Cost: -2 Attack per level."),
            D(Hook.Phase, zh: "阶段开始时获得5/级经验。",
              en: "Gain 5 experience per level at phase start."),
            D(Hook.Phase, zh: "协同：阶段开始时若附近有敌方英雄，为生命比例最低的友方英雄提供30/级护盾。",
              en: "Synergy: at phase start, if an enemy hero is nearby, shield the lowest-HP ally for 30 per level."),
            D(Hook.Phase, hp: -30, zh: "收藏：每4个阶段队伍额外抽1张牌。代价：每级-30生命上限。",
              en: "Collection: every 4 phases your team draws 1 extra card. Cost: -30 max HP per level."),
            // ---- MID ----
            D(Hook.Deal, atk: 5, zh: "每级+5攻击。每造成3次伤害，使目标易伤。",
              en: "+5 Attack per level. Every 3rd damaging hit makes the target Vulnerable."),
            D(Hook.Move, zh: "协同：移动时获得疾风层数，并为生命比例最低的友方英雄提供20/级护盾。",
              en: "Synergy: moving grants Speed layers and shields the lowest-HP ally for 20 per level."),
            D(Hook.Deal, armor: -4, zh: "收藏：造成伤害时额外造成该伤害8%的魔法伤害。代价：每级-4护甲。",
              en: "Collection: damaging hits deal 8% bonus magic damage. Cost: -4 Armor per level."),
            D(Hook.Phase, zh: "阶段开始时获得6/级金币。",
              en: "Gain 6 gold per level at phase start."),
            D(Hook.Phase, zh: "协同：每4个阶段若附近有友方英雄，队伍额外抽1张牌。",
              en: "Synergy: every 4 phases, if an ally is nearby, your team draws 1 extra card."),
            D(Hook.Take, spd: 5, atk: -3, zh: "收藏：每级+5战斗速度。受到伤害时获得25/级护盾。代价：每级-3攻击。",
              en: "Collection: +5 Fight Speed per level; when damaged gain 25 shield per level. Cost: -3 Attack per level."),
            // ---- ADC ----
            D(Hook.Deal, crit: 0.01f, zh: "每级+1%暴击率。攻击造成伤害时获得疾风层数。",
              en: "+1% critical chance per level. Attack damage grants Speed layers."),
            D(Hook.Deal, zh: "协同：每3次攻击造成30/级额外伤害；若附近有友方英雄，同时回复20/级生命。",
              en: "Synergy: every 3rd attack deals 30 bonus damage per level; with an ally nearby also heal 20 per level."),
            D(Hook.KillAssist, hp: -40, zh: "收藏：击杀时回复8%生命上限并获得战意层数。代价：每级-40生命上限。",
              en: "Collection: kills heal 8% of max HP and grant Battle Fury. Cost: -40 max HP per level."),
            D(Hook.Phase, zh: "阶段开始时获得6/级金币。",
              en: "Gain 6 gold per level at phase start."),
            D(Hook.Phase, zh: "协同：阶段开始时若生命低于40%，获得50/级护盾；附近有友方英雄时额外+25/级。",
              en: "Synergy: at phase start below 40% HP, gain 50 shield per level (+25 per level with an ally nearby)."),
            D(Hook.GainEquipment | Hook.Phase, atk: -2, zh: "收藏：获得装备时获得50/级金币；阶段开始时获得3/级经验。代价：每级-2攻击。",
              en: "Collection: gaining equipment grants 50 gold per level; phase start grants 3 experience per level. Cost: -2 Attack per level."),
            // ---- SUP ----
            D(Hook.Phase, armor: 4, zh: "每级+4护甲。阶段开始时使附近敌方英雄迟缓。",
              en: "+4 Armor per level. At phase start, slow nearby enemy heroes."),
            D(Hook.HealShieldAlly, heal: 0.05f, zh: "协同：每级+5%治疗效果。治疗或护盾友方英雄时，额外为其提供30/级护盾（每阶段至多一次）。",
              en: "Synergy: +5% healing per level. Healing/shielding an ally grants them 30 bonus shield per level (once per phase)."),
            D(Hook.Phase, atk: -3, zh: "收藏：每3个阶段队伍额外抽1张牌，并使附近敌方英雄易伤。代价：每级-3攻击。",
              en: "Collection: every 3 phases draw 1 extra card and make nearby enemies Vulnerable. Cost: -3 Attack per level."),
            D(Hook.Move, zh: "协同：移动时为生命比例最低的友方英雄提供25/级护盾。",
              en: "Synergy: moving shields the lowest-HP ally for 25 per level."),
            D(Hook.Deal, zh: "造成伤害时使目标迟缓，并为生命比例最低的友方英雄回复20/级生命。",
              en: "Damaging a target slows it and heals the lowest-HP ally for 20 per level."),
            D(Hook.Phase, hp: -20, zh: "收藏：每4个阶段队伍回复1点战术点。代价：每级-20生命上限。",
              en: "Collection: every 4 phases your team gains 1 tactical point. Cost: -20 max HP per level."),
        };

        private static TraitDef D(Hook hooks, float atk = 0f, float armor = 0f,
            float hp = 0f, float spd = 0f, float crit = 0f, float heal = 0f,
            float exp = 0f, string zh = null, string en = null)
        {
            return new TraitDef
            {
                Hooks = hooks, Attack = atk, Armor = armor, MaxHp = hp,
                Speed = spd, Crit = crit, HealMult = heal, ExpRatio = exp,
                EffectZh = zh, EffectEn = en,
            };
        }

        public static string StackKey(string traitKey)
        {
            return "STATUS_AIO_TRAIT_STACK_" + traitKey.Replace("TRAIT_AIO_", "");
        }

        public static string CooldownKey(string traitKey)
        {
            return "STATUS_AIO_TRAIT_CD_" + traitKey.Replace("TRAIT_AIO_", "");
        }

        /// <summary>Counter/cooldown statuses for every-Nth and
        /// once-per-phase trait procs (hidden, mechanism type).</summary>
        public static void RegisterStatuses(SettingObjectLoadedContext context)
        {
            for (int i = 0; i < RoleTraitRegistry.All.Length; i++)
            {
                RoleTraitEntry t = RoleTraitRegistry.All[i];
                TraitsCommon.RegisterStatus(context, StackKey(t.Key),
                    t.NameZh + "计数", StatusTypes.Mechanism, 100 + i,
                    UnitStatusSetting.ShowTypes.Hide, null);
                TraitsCommon.RegisterStatus(context, CooldownKey(t.Key),
                    t.NameZh + "冷却", StatusTypes.Mechanism, 200 + i,
                    UnitStatusSetting.ShowTypes.Hide, null);
            }
        }

        /// <summary>
        /// canLearn flip criteria (design doc §3 step 4): effector
        /// missions wired, ZH+EN effect text present, role request set,
        /// passive (so vanilla AI needs no initiative logic), and the
        /// role/master toggles on. Icon path is set by Heroes; whether a
        /// missing icon file degrades gracefully is an in-game unknown,
        /// so icon existence is not a gate here.
        /// </summary>
        public static bool CanLearnCriteriaMet(RoleTraitEntry entry, TraitDef def,
            AthleteTraitSettingObject obj, bool wired)
        {
            return wired && def != null &&
                   !string.IsNullOrEmpty(def.EffectZh) &&
                   !string.IsNullOrEmpty(def.EffectEn) &&
                   obj != null && obj.traitRequest.Count > 0 &&
                   !string.IsNullOrEmpty(obj.traitTextureUrl) &&
                   TraitsOptions.RoleTraitsOn(entry.RoleSlug);
        }

        public static int Register(SettingObjectLoadedContext context)
        {
            if (context == null) return 0;
            List<AthleteTraitSettingObject> built = null;
            int wired = 0, learnable = 0;
            for (int i = 0; i < RoleTraitRegistry.All.Length; i++)
            {
                RoleTraitEntry entry = RoleTraitRegistry.All[i];
                TraitDef def = Defs[i];
                try
                {
                    AthleteTraitSettingObject obj = null;
                    try { obj = context.GetObject<AthleteTraitSettingObject>(entry.Key); }
                    catch (Exception) { }
                    if (obj == null)
                    {
                        if (!TraitsOptions.RoleTraitsOn(entry.RoleSlug)) continue;
                        if (built == null) built = RoleTraitRegistry.BuildSettingObjects();
                        obj = built[i];
                        context.AddObject(obj);
                    }

                    if (!TraitsOptions.RoleTraitsOn(entry.RoleSlug))
                    {
                        // Toggle off on a new run: keep the stub inert.
                        obj.canLearn = false;
                        continue;
                    }

                    bool firstWire = TraitsCommon.MarkWired(obj);
                    if (firstWire)
                    {
                        Wire(entry, def, obj, context);
                        wired++;
                    }
                    obj.canLearn = CanLearnCriteriaMet(entry, def, obj, true);
                    if (obj.canLearn) learnable++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Traits] Trait " + entry.Id +
                                     " wiring failed: " + ex.Message);
                }
            }
            Debug.Log("[GodfatherAIO][Traits] Role traits wired=" + wired +
                      " learnable=" + learnable + "/30.");
            return learnable;
        }

        private static void Wire(RoleTraitEntry entry, TraitDef def,
            AthleteTraitSettingObject obj, SettingObjectLoadedContext context)
        {
            obj.activeType = ActiveTypes.Passive;
            obj.passiveActiveInit = true;
            obj.isForbiddenForAI = false;
            obj.aiDisableFlag = HeroRoleFlags.None;
            obj.traitEffect = def.EffectZh;

            // Development traits: potential adjustment data (designed;
            // semantics of potentialAdjust are an in-game unknown).
            if (entry.Kind == RoleTraitKind.Development)
            {
                AthleteAbilityFlags primary = PrimaryAbility(entry.RoleSlug);
                obj.potentialAdjust[primary] = 2;
                if (entry.Path == RoleTraitPath.Collection)
                    obj.potentialAdjust[AthleteAbilityFlags.Farming] =
                        (obj.potentialAdjust.ContainsKey(AthleteAbilityFlags.Farming)
                            ? obj.potentialAdjust[AthleteAbilityFlags.Farming] : 0) - 1;
            }

            // Prime traits reuse base-game card-slot templates like the
            // Anti-AI trait, so they behave in the card-slot system.
            if (entry.Kind == RoleTraitKind.Combat && obj.cardsSlot.Count == 0)
            {
                foreach (string slotKey in new[] { "MT00001", "MT00078", "MT00090" })
                {
                    try
                    {
                        TraitBattleCardsSettingObject slot =
                            context.GetObject<TraitBattleCardsSettingObject>(slotKey);
                        if (slot != null) obj.cardsSlot.Add(slot);
                    }
                    catch (Exception) { }
                }
            }

            EffectorSettingObject fx = obj.effector;

            // AI may use passive traits freely; UseActiveAI=1 documents
            // that intent for any initiative-adjacent AI checks.
            fx.AddPropertyAction(LogicEntity_AthleteTrait.PropertyOpIds.UseActiveAI,
                ctx => ctx.AddValue(Value.New(1f)));

            Property(fx, LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, def.Attack);
            Property(fx, LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, def.Armor);
            Property(fx, LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded, def.MaxHp);
            Property(fx, LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded, def.Speed);
            Property(fx, LogicEntity_Unit.PropertyOpIds.CriticalChance_ExtraAdded, def.Crit);
            Property(fx, LogicEntity_Unit.PropertyOpIds.HealingMultiplier_ExtraAdded, def.HealMult);
            Property(fx, LogicEntity_Unit.PropertyOpIds.GainExpRatio_ExtraAdded, def.ExpRatio);

            string key = entry.Key;
            if ((def.Hooks & Hook.Phase) != 0)
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                    ctx => Run(key, ctx));
            if ((def.Hooks & Hook.Deal) != 0)
            {
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                    ctx => Run(key, ctx));
            }
            if ((def.Hooks & Hook.Take) != 0)
            {
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleTakeDamageAfter,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitTakeDamage,
                    ctx => Run(key, ctx));
            }
            if ((def.Hooks & Hook.KillAssist) != 0)
            {
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleKill,
                    ctx => Run(key + ":kill", ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleAssistKill,
                    ctx => Run(key + ":assist", ctx));
            }
            if ((def.Hooks & Hook.HealShieldAlly) != 0)
            {
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitHealTarget,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitShieldTarget,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitHealTarget,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitShieldTarget,
                    ctx => Run(key, ctx));
            }
            if ((def.Hooks & Hook.Move) != 0)
            {
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnMove,
                    ctx => Run(key, ctx));
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnMoveByCard,
                    ctx => Run(key, ctx));
            }
            if ((def.Hooks & Hook.EnterWild) != 0)
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnEnterRegionWild,
                    ctx => Run(key, ctx));
            if ((def.Hooks & Hook.GainEquipment) != 0)
                fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnGainEquipment,
                    ctx => Run(key, ctx));

            // Objective observation rides on every trait effector as a
            // fallback carrier (deduped in ObjectiveEffectors).
            ObjectiveEffectors.Attach(fx);
        }

        private static AthleteAbilityFlags PrimaryAbility(string roleSlug)
        {
            switch (roleSlug)
            {
                case "top": return AthleteAbilityFlags.Defence;
                case "jug": return AthleteAbilityFlags.Reflection;
                case "mid": return AthleteAbilityFlags.Aggressive;
                case "adc": return AthleteAbilityFlags.Exercise;
                default: return AthleteAbilityFlags.Reflection;
            }
        }

        private static void Property(EffectorSettingObject fx, Guid opId, float perLevel)
        {
            if (perLevel == 0f) return;
            fx.AddPropertyAction(opId, ctx =>
                ctx.AddValue(Value.New(perLevel * TraitsCommon.TraitLevel(ctx))));
        }

        // ---- proc helpers ----

        private static Mission EveryNth(LogicEntity_Unit hero, string traitKey,
            int n, Guid src, out bool proc)
        {
            int stacks = EquipmentSystems.StatusLayer(hero, StackKey(traitKey)) + 1;
            proc = stacks >= n;
            int delta = proc ? -(n - 1) : 1;
            return EquipmentSystems.AddStatus(hero, StackKey(traitKey), delta, 0f, src);
        }

        private static bool TryCooldown(LogicEntity_Unit hero, string traitKey,
            float turns, Guid src, out Mission mission)
        {
            mission = TraitsCommon.Empty();
            if (hero == null) return false;
            if (EquipmentSystems.StatusLayer(hero, CooldownKey(traitKey)) > 0) return false;
            mission = EquipmentSystems.AddStatus(hero, CooldownKey(traitKey), 1, turns, src);
            return true;
        }

        private static LogicEntity_Unit LowestAlly(LogicEntity_Unit hero)
        {
            return EquipmentSystems.LowestHpAlly(hero) ?? hero;
        }

        private static bool AllyNearby(LogicEntity_Unit hero)
        {
            return EquipmentSystems.NearbyAllyHeroes(hero, 2).Count > 0;
        }

        private static bool EnemyNearby(LogicEntity_Unit hero)
        {
            return EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count > 0;
        }

        private static Mission Buff(LogicEntity_Unit target, string key, int layers, Guid src)
        {
            return EquipmentSystems.AddStatus(target, key, layers, 2f, src);
        }

        // ---- per-trait behaviour ----

        private static Mission Run(string keyWithSuffix, BehaviourOpInvokeContext ctx)
        {
            try
            {
                string key = keyWithSuffix;
                bool assist = key.EndsWith(":assist");
                bool kill = key.EndsWith(":kill");
                if (assist || kill) key = key.Substring(0, key.LastIndexOf(':'));

                LogicEntity_Unit hero = TraitsCommon.ResolveHero(ctx);
                if (hero == null) return TraitsCommon.Empty();
                int level = TraitsCommon.TraitLevel(ctx);
                Guid src = hero.Id;
                TraitsCommon.DamageInfo dmg = TraitsCommon.ParseDamage(ctx, hero);
                bool proc;
                Mission count, cd;

                switch (key)
                {
                    case "TRAIT_AIO_TOP_COMBAT_1":
                        return EnemyNearby(hero)
                            ? TraitsCommon.Shield(hero, hero, 30f * level)
                            : TraitsCommon.Empty();
                    case "TRAIT_AIO_TOP_COMBAT_2":
                        if (dmg.Total <= 0f || dmg.IsIndirect) return TraitsCommon.Empty();
                        return TraitsCommon.Shield(hero, hero,
                            Math.Min(20f * level, dmg.Total * 0.15f));
                    case "TRAIT_AIO_TOP_COMBAT_3":
                        if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(
                            TraitsCommon.Slow(dmg.Other, src),
                            TraitsCommon.Damage(hero, dmg.Other, 10f * level, 0f));
                    case "TRAIT_AIO_TOP_DEVELOPMENT_1":
                        return TraitsCommon.Gold(hero, 5 * level);
                    case "TRAIT_AIO_TOP_DEVELOPMENT_2":
                        return TraitsCommon.Seq(TraitsCommon.Gold(hero, 4 * level),
                            AllyNearby(hero) ? TraitsCommon.Empty()
                                : Buff(hero, EquipmentSystems.AttackBuffKey, level, src));
                    case "TRAIT_AIO_TOP_DEVELOPMENT_3":
                        count = EveryNth(hero, key, 3, src, out proc);
                        return proc ? TraitsCommon.Seq(count,
                            TraitsCommon.Shield(hero, LowestAlly(hero), 40f * level)) : count;

                    case "TRAIT_AIO_JUG_COMBAT_1":
                        return Buff(hero, EquipmentSystems.AttackBuffKey, level, src);
                    case "TRAIT_AIO_JUG_COMBAT_2":
                    {
                        Mission speed = Buff(hero, EquipmentSystems.SpeedBuffKey, level, src);
                        if (!assist) return speed;
                        if (!TryCooldown(hero, key, 1f, src, out cd)) return speed;
                        return TraitsCommon.Seq(speed, cd, TraitsCommon.Energy(hero, 1));
                    }
                    case "TRAIT_AIO_JUG_COMBAT_3":
                        return kill ? TraitsCommon.Gold(hero, 15 * level)
                                    : TraitsCommon.Empty();
                    case "TRAIT_AIO_JUG_DEVELOPMENT_1":
                        return TraitsCommon.Exp(hero, 5 * level);
                    case "TRAIT_AIO_JUG_DEVELOPMENT_2":
                        return EnemyNearby(hero)
                            ? TraitsCommon.Shield(hero, LowestAlly(hero), 30f * level)
                            : TraitsCommon.Empty();
                    case "TRAIT_AIO_JUG_DEVELOPMENT_3":
                        count = EveryNth(hero, key, 4, src, out proc);
                        return proc ? TraitsCommon.Seq(count, TraitsCommon.Draw(hero, 1)) : count;

                    case "TRAIT_AIO_MID_COMBAT_1":
                        if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                            return TraitsCommon.Empty();
                        count = EveryNth(hero, key, 3, src, out proc);
                        return proc ? TraitsCommon.Seq(count,
                            TraitsCommon.Vulnerability(dmg.Other, src)) : count;
                    case "TRAIT_AIO_MID_COMBAT_2":
                        if (!TryCooldown(hero, key, 1f, src, out cd))
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(cd,
                            Buff(hero, EquipmentSystems.SpeedBuffKey, level, src),
                            TraitsCommon.Shield(hero, LowestAlly(hero), 20f * level));
                    case "TRAIT_AIO_MID_COMBAT_3":
                        if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                            return TraitsCommon.Empty();
                        return TraitsCommon.Damage(hero, dmg.Other, 0f, dmg.Total * 0.08f);
                    case "TRAIT_AIO_MID_DEVELOPMENT_1":
                        return TraitsCommon.Gold(hero, 6 * level);
                    case "TRAIT_AIO_MID_DEVELOPMENT_2":
                        count = EveryNth(hero, key, 4, src, out proc);
                        return proc && AllyNearby(hero)
                            ? TraitsCommon.Seq(count, TraitsCommon.Draw(hero, 1)) : count;
                    case "TRAIT_AIO_MID_DEVELOPMENT_3":
                        if (dmg.Total <= 0f || dmg.IsIndirect) return TraitsCommon.Empty();
                        if (!TryCooldown(hero, key, 1f, src, out cd))
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(cd,
                            TraitsCommon.Shield(hero, hero, 25f * level));

                    case "TRAIT_AIO_ADC_COMBAT_1":
                        if (dmg.Total <= 0f || dmg.IsIndirect || !dmg.IsAttack)
                            return TraitsCommon.Empty();
                        return Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src);
                    case "TRAIT_AIO_ADC_COMBAT_2":
                        if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect || !dmg.IsAttack)
                            return TraitsCommon.Empty();
                        count = EveryNth(hero, key, 3, src, out proc);
                        if (!proc) return count;
                        return TraitsCommon.Seq(count,
                            TraitsCommon.Damage(hero, dmg.Other, 30f * level, 0f),
                            AllyNearby(hero)
                                ? TraitsCommon.Heal(hero, hero, 20f * level)
                                : TraitsCommon.Empty());
                    case "TRAIT_AIO_ADC_COMBAT_3":
                        if (!kill) return TraitsCommon.Empty();
                        return TraitsCommon.Seq(
                            TraitsCommon.Heal(hero, hero, hero.GetProperty_MaxHp() * 0.08f),
                            Buff(hero, EquipmentSystems.AttackBuffKey, level, src));
                    case "TRAIT_AIO_ADC_DEVELOPMENT_1":
                        return TraitsCommon.Gold(hero, 6 * level);
                    case "TRAIT_AIO_ADC_DEVELOPMENT_2":
                    {
                        float pct = 1f;
                        try { pct = hero.GetProperty_HpPercentage(); } catch (Exception) { }
                        if (pct > 0.40f) return TraitsCommon.Empty();
                        float shield = 50f * level + (AllyNearby(hero) ? 25f * level : 0f);
                        return TraitsCommon.Shield(hero, hero, shield);
                    }
                    case "TRAIT_AIO_ADC_DEVELOPMENT_3":
                        // Phase hook and gain-equipment hook share Run;
                        // equipment gain has an other-unit/equipment param,
                        // phase start does not. Heuristic, documented.
                        return dmg.Other != null || TraitsCommon.OtherUnit(ctx, hero) != null
                            ? TraitsCommon.Gold(hero, 50 * level)
                            : TraitsCommon.Exp(hero, 3 * level);

                    case "TRAIT_AIO_SUP_COMBAT_1":
                    {
                        var missions = new List<Mission>();
                        foreach (LogicEntity_Unit enemy in
                                 EquipmentSystems.NearbyEnemyHeroes(hero, 2))
                            missions.Add(TraitsCommon.Slow(enemy, src, level));
                        return TraitsCommon.Seq(missions.ToArray());
                    }
                    case "TRAIT_AIO_SUP_COMBAT_2":
                    {
                        LogicEntity_Unit target = TraitsCommon.OtherUnit(ctx, hero);
                        if (target == null || target.Id == hero.Id)
                            return TraitsCommon.Empty();
                        if (!TryCooldown(hero, key, 1f, src, out cd))
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(cd,
                            TraitsCommon.Shield(hero, target, 30f * level));
                    }
                    case "TRAIT_AIO_SUP_COMBAT_3":
                    {
                        count = EveryNth(hero, key, 3, src, out proc);
                        if (!proc) return count;
                        var missions = new List<Mission> { count, TraitsCommon.Draw(hero, 1) };
                        foreach (LogicEntity_Unit enemy in
                                 EquipmentSystems.NearbyEnemyHeroes(hero, 2))
                            missions.Add(TraitsCommon.Vulnerability(enemy, src, level));
                        return TraitsCommon.Seq(missions.ToArray());
                    }
                    case "TRAIT_AIO_SUP_DEVELOPMENT_1":
                        if (!TryCooldown(hero, key, 1f, src, out cd))
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(cd,
                            TraitsCommon.Shield(hero, LowestAlly(hero), 25f * level));
                    case "TRAIT_AIO_SUP_DEVELOPMENT_2":
                        if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                            return TraitsCommon.Empty();
                        return TraitsCommon.Seq(
                            TraitsCommon.Slow(dmg.Other, src),
                            TraitsCommon.Heal(hero, LowestAlly(hero), 20f * level));
                    case "TRAIT_AIO_SUP_DEVELOPMENT_3":
                        count = EveryNth(hero, key, 4, src, out proc);
                        return proc ? TraitsCommon.Seq(count, TraitsCommon.Energy(hero, 1)) : count;

                    default:
                        return TraitsCommon.Empty();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Trait proc " + keyWithSuffix +
                                 " failed: " + ex.Message);
                return TraitsCommon.Empty();
            }
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            if (Defs.Length != RoleTraitRegistry.All.Length)
                errors.Add("trait defs " + Defs.Length + " != registry " +
                           RoleTraitRegistry.All.Length);
            for (int i = 0; i < Defs.Length; i++)
            {
                if (string.IsNullOrEmpty(Defs[i].EffectZh))
                    errors.Add(RoleTraitRegistry.All[i].Id + ": missing ZH effect");
                if (string.IsNullOrEmpty(Defs[i].EffectEn))
                    errors.Add(RoleTraitRegistry.All[i].Id + ": missing EN effect");
                if (Defs[i].Hooks == Hook.None)
                    errors.Add(RoleTraitRegistry.All[i].Id + ": no hooks");
            }
            return errors;
        }

        /// <summary>Effect text for localization generation / README.</summary>
        public static string EffectZh(int index) { return Defs[index].EffectZh; }
        public static string EffectEn(int index) { return Defs[index].EffectEn; }
    }
}

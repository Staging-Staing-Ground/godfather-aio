using System;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Equipment
{
    /// <summary>
    /// Effect wiring for all 93 merged entries: the 31 LoL-Equipment
    /// entries plus the 62 Hero-only entries (Phase 4B, WireHero below),
    /// using documented mechanics/numbers where available (original wording in
    /// localization). Overlap items follow the merged-set decision where it
    /// changes behaviour (Mortal Reminder keeps penetration here because the
    /// Hero-core grievous/shield-cut version is Phase 4; Guardian Angel
    /// keeps last-slot). Support-item actives grant derived cards
    /// (DerivedCards) every 4 phase starts; Heartsteel/Abyssal/Rod
    /// growth use the nearby-enemy query and layer-scaled statuses.
    /// </summary>
    internal static class ItemEffects
    {
        private static Mission Empty() { return EquipmentSystems.Empty(); }

        public static void Wire(EquipmentEntry entry, HeroEquipmentSettingObject obj)
        {
            EffectorSettingObject fx = obj.effector;
            if (entry.Source == "hero-battleground") { WireHero(entry, fx); return; }
            switch (entry.Slug)
            {
                case "infinity_edge":
                    // Stat item in this batch (attack/crit in excel table);
                    // crit-damage identity is in the designed stats.
                    break;

                case "rabadons_deathcap":
                    // +70% attack provided by equipment.
                    Property(fx, LogicEntity_Unit.PropertyOpIds.EquipmentAttackRatio, 0.70f);
                    break;

                case "void_staff":
                    Penetration(fx, 0.50f);
                    break;
                case "lord_dominiks_regards":
                case "mortal_reminder":
                    Penetration(fx, 0.40f);
                    if (entry.Slug == "mortal_reminder") GrievousOnDamage(fx);
                    break;
                case "serpents_fang":
                    Penetration(fx, 15f); // flat 15; unit unconfirmed, see README
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                    {
                        // Shield cut: halve current battle shield once per hit.
                        try
                        {
                            int shield = victim.GetProperty_ShieldBattle();
                            if (shield > 0)
                                return victim.GetBehaviour_DoBattleShieldAddValue(-shield / 2f, unit, true) ?? Empty();
                        }
                        catch (Exception) { }
                        return Empty();
                    });
                    break;

                case "spirit_visage":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.CureMultiplier, 0.25f);
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 40f);
                    break;
                case "redemption":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.HealingMultiplier, 0.25f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.AddShieldMultiplier, 0.25f);
                    PhaseTick(fx, mana: 2, haste: 2, speed: 0, heal: 0f);
                    SupportActive(fx, EquipmentSystems.RedemptionChargeKey, DerivedCards.RedemptionKey);
                    break;

                case "randuins_omen":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    OnTakeDamage(fx, (unit, attacker, dmg, src) =>
                        // Crit-specific trigger is not distinguishable from
                        // params yet; shield = 30% of damage taken.
                        unit.GetBehaviour_DoBattleShieldAddValue(dmg * 0.30f, unit, true) ?? Empty());
                    break;
                case "thornmail":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    OnTakeDamage(fx, (unit, attacker, dmg, src) =>
                    {
                        Mission grievous = EquipmentSystems.ApplyGrievousWounds(attacker, src);
                        Mission reflect = attacker == null ? Empty()
                            : unit.GetBehaviour_DoBattleDealDamageFixed(
                                attacker, 30f, false, false, true, false, 0f,
                                false, false, false, false, false) ?? Empty();
                        return Missions.Composite.Sequential(grievous, reflect);
                    });
                    break;

                case "bloodthirster":
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                    {
                        // Heal 20% of damage dealt; overflow shield cap 10 is
                        // approximated by always adding up to 10 shield when
                        // the heal would overheal (HP readable check).
                        float heal = dmg * 0.20f;
                        Mission healMission = unit.GetBehaviour_DoBattleHealValue(heal, true, unit) ?? Empty();
                        try
                        {
                            int missing = unit.GetProperty_MaxHp() - unit.GetProperty_Hp();
                            float overflow = Math.Min(10f, Math.Max(0f, heal - missing));
                            if (overflow > 0f)
                            {
                                Mission shield = unit.GetBehaviour_DoBattleShieldAddValue(overflow, unit, true) ?? Empty();
                                return Missions.Composite.Sequential(healMission, shield);
                            }
                        }
                        catch (Exception) { }
                        return healMission;
                    });
                    break;

                case "the_collector":
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                        EquipmentSystems.TryExecute(victim, 0.05f));
                    break;

                case "liandrys_torment":
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                        EquipmentSystems.AddStatus(victim, EquipmentSystems.BurnKey, 1, 3f, src));
                    break;

                case "guardian_angel":
                    obj.posLimit = EquipmentPosLimitTypes.OnlyLast;
                    PhaseTick(fx, mana: 0, haste: 0, speed: 0, heal: 0f, reviveStack: 1);
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightUnitBeforeDie,
                        ctx =>
                        {
                            if (!AioOptions.Get(AioOptions.EquipmentRevive)) return Empty();
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            if (EquipmentSystems.StatusLayer(unit, EquipmentSystems.ReviveStackKey) < 10)
                                return Empty();
                            Mission clear = EquipmentSystems.RemoveStatus(unit, EquipmentSystems.ReviveStackKey);
                            Mission revive = unit.GetBehaviour_DoFightRevive() ?? Empty();
                            return Missions.Composite.Sequential(clear, revive);
                        });
                    break;

                case "warmogs_armor":
                    PhaseTick(fx, mana: 0, haste: 0, speed: 1, heal: 40f);
                    // Out-of-combat 5% max HP regen: approximated on phase
                    // start when not in a fight.
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            try
                            {
                                if (unit.GetProperty_IsInFight()) return Empty();
                                return unit.GetBehaviour_DoBattleHealValue(
                                    unit.GetProperty_MaxHp() * 0.05f, true, unit) ?? Empty();
                            }
                            catch (Exception) { return Empty(); }
                        });
                    break;

                case "heartsteel":
                    PhaseTick(fx, mana: 0, haste: 0, speed: 0, heal: 60f);
                    // Proc (designed numbers): at phase start, if an enemy
                    // hero is within 2 cells, strike the nearest-listed one
                    // for 80 + 5% own max HP and permanently gain +20 max
                    // HP (layer-scaled growth status, battle-scoped entity
                    // so "permanent" means for the rest of the battle).
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null || !EquipmentSystems.TryEnterHandler())
                                return Empty();
                            try
                            {
                                var enemies = EquipmentSystems.NearbyEnemyHeroes(unit, 2);
                                if (enemies.Count == 0) return Empty();
                                LogicEntity_Unit target = enemies[0];
                                float dmg = 80f + unit.GetProperty_MaxHp() * 0.05f;
                                Mission hit = unit.GetBehaviour_DoBattleDealDamageFixed(
                                    target, dmg, false, false, true, false, 0f,
                                    false, false, false, false, false) ?? Empty();
                                Mission grow = EquipmentSystems.AddStatus(
                                    unit, EquipmentSystems.HeartsteelGrowthKey, 20, 0f, SourceId(ctx));
                                return Missions.Composite.Sequential(hit, grow);
                            }
                            catch (Exception) { return Empty(); }
                            finally { EquipmentSystems.ExitHandler(); }
                        });
                    break;

                case "jaksho_the_protean":
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightUnitTurnStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            int charge = EquipmentSystems.StatusLayer(unit, EquipmentSystems.JakShoChargeKey) + 1;
                            Mission add = EquipmentSystems.AddStatus(
                                unit, EquipmentSystems.JakShoChargeKey, 1, 0f, SourceId(ctx));
                            if (charge >= 4)
                            {
                                Mission armor = EquipmentSystems.AddStatus(
                                    unit, EquipmentSystems.JakShoArmorKey, 1, 0f, SourceId(ctx));
                                return Missions.Composite.Sequential(add, armor);
                            }
                            return add;
                        });
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightEnd,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            return Missions.Composite.Sequential(
                                EquipmentSystems.RemoveStatus(unit, EquipmentSystems.JakShoChargeKey),
                                EquipmentSystems.RemoveStatus(unit, EquipmentSystems.JakShoArmorKey));
                        });
                    break;

                case "overlords_bloodmail":
                    // +1% max HP attack (universal) +5% missing HP (fight,
                    // approximated by always applying both).
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return;
                            try
                            {
                                float bonus = unit.GetProperty_MaxHp() * 0.01f
                                    + Math.Max(0, unit.GetProperty_MaxHp() - unit.GetProperty_Hp()) * 0.05f;
                                ctx.AddValue(Value.New(bonus));
                            }
                            catch (Exception) { }
                        });
                    break;

                case "black_cleaver":
                    PhaseTick(fx, mana: 0, haste: 3, speed: 0, heal: 0f);
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                    {
                        int layers = EquipmentSystems.StatusLayer(victim, EquipmentSystems.ArmorShredKey);
                        if (layers >= 6) return Empty();
                        return EquipmentSystems.AddStatus(victim, EquipmentSystems.ArmorShredKey, 1, 3f, src);
                    });
                    break;

                case "abyssal_mask":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    // Aura (designed numbers): enemy heroes within 2 cells
                    // at phase start gain -10 magical defence resistance
                    // for 2 rounds (refreshed while they stay nearby).
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            var missions = new System.Collections.Generic.List<Mission>();
                            foreach (LogicEntity_Unit enemy in
                                     EquipmentSystems.NearbyEnemyHeroes(unit, 2))
                            {
                                if (EquipmentSystems.StatusLayer(enemy, EquipmentSystems.AbyssalAuraKey) <= 0)
                                    missions.Add(EquipmentSystems.AddStatus(
                                        enemy, EquipmentSystems.AbyssalAuraKey, 1, 2f, SourceId(ctx)));
                            }
                            return missions.Count == 0 ? Empty()
                                : Missions.Composite.Sequential(missions.ToArray());
                        });
                    break;

                case "knights_vow":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 40f);
                    SupportActive(fx, EquipmentSystems.KnightsVowChargeKey, DerivedCards.KnightsVowKey);
                    break;
                case "locket_of_the_iron_solari":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    SupportActive(fx, EquipmentSystems.LocketChargeKey, DerivedCards.LocketKey);
                    break;
                case "shurelyas_battlesong":
                    PhaseTick(fx, mana: 2, haste: 2, speed: 1, heal: 0f);
                    SupportActive(fx, EquipmentSystems.ShurelyasChargeKey, DerivedCards.ShurelyasKey);
                    break;
                case "morellonomicon":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    GrievousOnDamage(fx);
                    break;

                case "essence_reaver":
                    PhaseTick(fx, mana: 0, haste: 3, speed: 0, heal: 0f);
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                    {
                        // +15% total attack as extra physical damage; mana
                        // restore 2.5% of cap.
                        float extra = unit.GetProperty_Attack() * 0.15f;
                        Mission hit = unit.GetBehaviour_DoBattleDealDamageFixed(
                            victim, extra, false, false, true, false, 0f,
                            false, false, false, false, false) ?? Empty();
                        int restore = (int)Math.Round(EquipmentSystems.ManaCap(unit) * 0.025f);
                        Mission mana = restore > 0
                            ? EquipmentSystems.AddStatus(unit, EquipmentSystems.ManaKey, restore, 0f, src)
                            : Empty();
                        return Missions.Composite.Sequential(hit, mana);
                    });
                    break;

                case "mejais_soulstealer":
                    if (!AioOptions.Get(AioOptions.EquipmentStacking)) break;
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            int stacks = Math.Min(25,
                                EquipmentSystems.StatusLayer(unit, EquipmentSystems.MejaiStackKey));
                            ctx.AddValue(Value.New(5f * stacks));
                        });
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleKill,
                        ctx => MejaiChange(ctx, 4));
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleAssistKill,
                        ctx => MejaiChange(ctx, 2));
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleDie,
                        ctx => MejaiChange(ctx, -10));
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            if (EquipmentSystems.StatusLayer(unit, EquipmentSystems.MejaiStackKey) < 10)
                                return Empty();
                            return EquipmentSystems.ChargeTick(unit, SourceId(ctx), 0, 0, 2);
                        });
                    break;

                case "rod_of_ages":
                    ManaItem(fx, cap: 40, attackFromCap: false);
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                        ctx =>
                        {
                            // Growth: +1 stack/round up to 20; the growth
                            // status converts layers to +1 attack / +10 max
                            // HP each. Battle-scoped (unit respawns per
                            // battle), so stacks rebuild each match.
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            if (unit == null) return Empty();
                            Mission charge = EquipmentSystems.ChargeTick(unit, SourceId(ctx), 2, 0, 0);
                            if (EquipmentSystems.StatusLayer(unit, EquipmentSystems.RodGrowthKey) >= 20)
                                return charge;
                            Mission grow = EquipmentSystems.AddStatus(
                                unit, EquipmentSystems.RodGrowthKey, 1, 0f, SourceId(ctx));
                            return Missions.Composite.Sequential(charge, grow);
                        });
                    break;

                case "manamune":
                    ManaItem(fx, cap: 40, attackFromCap: true);
                    PhaseTick(fx, mana: 3, haste: 0, speed: 0, heal: 0f);
                    TransformCheck(fx, "muramana");
                    break;
                case "archangels_staff":
                    ManaItem(fx, cap: 40, attackFromCap: true);
                    PhaseTick(fx, mana: 3, haste: 0, speed: 0, heal: 0f);
                    TransformCheck(fx, "seraphs_embrace");
                    break;
                case "muramana":
                    ManaItem(fx, cap: 80, attackFromCap: true);
                    PhaseTick(fx, mana: 3, haste: 0, speed: 0, heal: 0f);
                    OnDealDamage(fx, (unit, victim, dmg, src) =>
                    {
                        float extra = Math.Max(
                            EquipmentSystems.ManaCap(unit) * 0.50f,
                            unit.GetProperty_Attack() * 0.05f);
                        return unit.GetBehaviour_DoBattleDealDamageFixed(
                            victim, extra, false, false, true, false, 0f,
                            false, false, false, false, false) ?? Empty();
                    });
                    break;
                case "seraphs_embrace":
                    ManaItem(fx, cap: 80, attackFromCap: true);
                    PhaseTick(fx, mana: 3, haste: 0, speed: 0, heal: 0f);
                    OnTakeDamage(fx, (unit, attacker, dmg, src) =>
                    {
                        // Lifeline: damage would drop HP to/below 30% ->
                        // spend 45% current mana, shield 100 + spent*level.
                        try
                        {
                            int hp = unit.GetProperty_Hp();
                            int max = unit.GetProperty_MaxHp();
                            if (max <= 0 || hp - dmg > max * 0.30f) return Empty();
                            int mana = EquipmentSystems.StatusLayer(unit, EquipmentSystems.ManaKey);
                            int spend = (int)Math.Floor(mana * 0.45f);
                            if (spend <= 0) return Empty();
                            Mission consume = EquipmentSystems.AddStatus(
                                unit, EquipmentSystems.ManaKey, -spend, 0f, src);
                            float shield = 100f + spend * Math.Max(1, unit.GetProperty_HeroLevel());
                            Mission shieldMission = unit.GetBehaviour_DoBattleShieldAddValue(shield, unit, true) ?? Empty();
                            return Missions.Composite.Sequential(consume, shieldMission);
                        }
                        catch (Exception) { return Empty(); }
                    });
                    break;
            }
        }


        // ================= Phase 4B: Hero-only items =================
        // Clean-room implementations with designed numbers where the
        // originals are undocumented (see Blocks/Equipment/README.md).
        // Damage classification uses the exact game-assembly event layouts:
        //   Battle deal/take: [other, physical, magical, isAttack, isCrit, isIndirect]
        //   Fight attack deal/take: same + [lostHp]
        //   Fight generic deal/take: [value, other, isCrit, isIndirect]
        // Fight generic damage cannot distinguish attack vs ability or
        // physical vs magical, so attack-only procs use the fight-attack
        // events, magical-only procs only fire on classified magical
        // damage, and non-attack procs treat fight generic damage as
        // non-attack (documented approximation).

        private struct DmgInfo
        {
            public LogicEntity_Unit Unit; public LogicEntity_Unit Other;
            public float Physical; public float Magical; public float Total;
            public bool IsAttack; public bool IsCrit; public bool IsIndirect;
            public bool IsFight; public Guid Src;
        }

        private delegate Mission ClassifiedHandler(DmgInfo d);
        private delegate Mission UnitHandler(LogicEntity_Unit unit, Guid src);

        private static Mission Seq(params Mission[] missions)
        {
            var list = new System.Collections.Generic.List<Mission>();
            foreach (Mission m in missions) if (m != null) list.Add(m);
            return list.Count == 0 ? Empty() : Missions.Composite.Sequential(list.ToArray());
        }

        private static Mission Heal(LogicEntity_Unit healer, LogicEntity_Unit target, float amount)
        {
            if (healer == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleHealValue(amount, true, healer) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        private static Mission Shield(LogicEntity_Unit source, LogicEntity_Unit target, float amount)
        {
            if (source == null || target == null || amount <= 0f) return Empty();
            try { return target.GetBehaviour_DoBattleShieldAddValue(amount, source, true) ?? Empty(); }
            catch (Exception) { return Empty(); }
        }

        private static Mission Dmg(LogicEntity_Unit unit, LogicEntity_Unit victim, float physical, float magical)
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

        private static Mission Slow(LogicEntity_Unit target, Guid src, int layers = 1, float turns = 2f)
        {
            int have = EquipmentSystems.StatusLayer(target, EquipmentSystems.SlowKey);
            int add = Math.Min(layers, Math.Max(0, 3 - have));
            return add <= 0 ? Empty()
                : EquipmentSystems.AddStatus(target, EquipmentSystems.SlowKey, add, turns, src);
        }

        private static Mission Vuln(LogicEntity_Unit target, Guid src, int layers = 1)
        {
            int have = EquipmentSystems.StatusLayer(target, EquipmentSystems.VulnerabilityKey);
            int add = Math.Min(layers, Math.Max(0, 5 - have));
            return add <= 0 ? Empty()
                : EquipmentSystems.AddStatus(target, EquipmentSystems.VulnerabilityKey, add, 3f, src);
        }

        private static Mission Burn(LogicEntity_Unit target, Guid src)
        {
            return EquipmentSystems.AddStatus(target, EquipmentSystems.BurnKey, 1, 3f, src);
        }

        private static Mission Buff(LogicEntity_Unit target, string key, int layers, float turns, Guid src)
        {
            return EquipmentSystems.AddStatus(target, key, layers, turns, src);
        }

        private static bool IsHero(LogicEntity_Unit unit)
        {
            try { return unit != null && (unit.GetProperty_UnitType() & UnitTypes.Hero) != 0; }
            catch (Exception) { return false; }
        }

        private static DmgInfo ParseClassified(BehaviourOpInvokeContext ctx, bool fightGeneric)
        {
            var d = new DmgInfo { Unit = EquipmentSystems.InvokerUnit(ctx), Src = SourceId(ctx) };
            try
            {
                var p = ctx.ParamList;
                if (p == null || p.Count == 0) return d;
                if (fightGeneric)
                {
                    d.IsFight = true;
                    d.Total = p[0].AsFloat();
                    if (p.Count > 1) d.Other = p[1].AsObj<LogicEntity_Unit>();
                    if (p.Count > 2) d.IsCrit = p[2].AsBool();
                    if (p.Count > 3) d.IsIndirect = p[3].AsBool();
                }
                else
                {
                    d.Other = p[0].AsObj<LogicEntity_Unit>();
                    if (p.Count > 1) d.Physical = p[1].AsFloat();
                    if (p.Count > 2) d.Magical = p[2].AsFloat();
                    if (p.Count > 3) d.IsAttack = p[3].AsBool();
                    if (p.Count > 4) d.IsCrit = p[4].AsBool();
                    if (p.Count > 5) d.IsIndirect = p[5].AsBool();
                    d.Total = d.Physical + d.Magical;
                    d.IsFight = p.Count > 6;
                }
            }
            catch (Exception) { }
            if (d.Other == null) d.Other = EquipmentSystems.OtherUnit(ctx);
            if (d.Total <= 0f) d.Total = EquipmentSystems.FirstNumber(ctx);
            return d;
        }

        // mode: 0 = any direct damage, 1 = attack only, 2 = non-attack only.
        private static void OnDeal(EffectorSettingObject fx, int mode, ClassifiedHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                ctx => RunClassified(ctx, false, mode, handler));
            if (mode == 1)
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightAttackDealDamageAfter,
                    ctx => RunClassified(ctx, false, mode, handler));
            else
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                    ctx => RunClassified(ctx, true, mode, handler));
        }

        private static void OnTake(EffectorSettingObject fx, int mode, ClassifiedHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleTakeDamageAfter,
                ctx => RunClassified(ctx, false, mode, handler));
            if (mode == 1)
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightAttackTakeDamageAfter,
                    ctx => RunClassified(ctx, false, mode, handler));
            else
                fx.AddBehaviourMission(
                    LogicEntity_Unit.BehaviourOpIds.OnFightUnitTakeDamage,
                    ctx => RunClassified(ctx, true, mode, handler));
        }

        private static Mission RunClassified(BehaviourOpInvokeContext ctx, bool fightGeneric, int mode, ClassifiedHandler handler)
        {
            DmgInfo d = ParseClassified(ctx, fightGeneric);
            if (d.Unit == null || d.Other == null || d.Total <= 0f || d.IsIndirect) return Empty();
            if (mode == 1 && !d.IsAttack) return Empty();
            if (mode == 2 && d.IsAttack) return Empty();
            if (!EquipmentSystems.TryEnterHandler()) return Empty();
            try { return handler(d) ?? Empty(); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Classified handler failed: " + ex.Message);
                return Empty();
            }
            finally { EquipmentSystems.ExitHandler(); }
        }

        private static void OnPhase(EffectorSettingObject fx, UnitHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null) return Empty();
                    try { return handler(unit, SourceId(ctx)) ?? Empty(); }
                    catch (Exception) { return Empty(); }
                });
        }

        private static void OnKillAssist(EffectorSettingObject fx, bool kills, bool assists, UnitHandler handler)
        {
            System.Func<BehaviourOpInvokeContext, Mission> run = ctx =>
            {
                LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                if (unit == null) return Empty();
                try { return handler(unit, SourceId(ctx)) ?? Empty(); }
                catch (Exception) { return Empty(); }
            };
            if (kills) fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleKill, run);
            if (assists) fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleAssistKill, run);
        }

        private static void OnHealOrShieldAlly(EffectorSettingObject fx, System.Func<LogicEntity_Unit, LogicEntity_Unit, Guid, Mission> handler)
        {
            System.Func<BehaviourOpInvokeContext, Mission> run = ctx =>
            {
                LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                LogicEntity_Unit target = EquipmentSystems.OtherUnit(ctx);
                if (unit == null || target == null || target.Id == unit.Id) return Empty();
                try { return handler(unit, target, SourceId(ctx)) ?? Empty(); }
                catch (Exception) { return Empty(); }
            };
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitHealTarget, run);
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitShieldTarget, run);
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitHealTarget, run);
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitShieldTarget, run);
        }

        private static Mission EveryNth(LogicEntity_Unit unit, string slug, int n, Guid src, out bool proc)
        {
            int stacks = EquipmentSystems.Stacks(unit, slug) + 1;
            proc = stacks >= n;
            return EquipmentSystems.AddStacks(unit, slug, proc ? -(n - 1) : 1, n, src);
        }

        private static void WireHero(EquipmentEntry entry, EffectorSettingObject fx)
        {
            string slug = entry.Slug;
            switch (slug)
            {
                case "deaths_dance":
                    OnTake(fx, 0, d => Shield(d.Unit, d.Unit, d.Total * 0.20f));
                    OnKillAssist(fx, true, false, (unit, src) =>
                        Heal(unit, unit, unit.GetProperty_MaxHp() * 0.15f));
                    break;

                case "trinity_force":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnDeal(fx, 1, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other, d.Unit.GetProperty_Attack() * 0.75f, 0f)) : count;
                    });
                    break;

                case "eclipse":
                    OnDeal(fx, 0, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 3f, d.Src, out cd)) return Empty();
                        return Seq(cd,
                            Dmg(d.Unit, d.Other, 0f, d.Other.GetProperty_MaxHp() * 0.06f),
                            Shield(d.Unit, d.Unit, 80f + d.Unit.GetProperty_MaxHp() * 0.10f));
                    });
                    break;

                case "goredrinker":
                    OnPhase(fx, (unit, src) =>
                    {
                        var enemies = EquipmentSystems.NearbyEnemyHeroes(unit, 2);
                        if (enemies.Count == 0) return Empty();
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(unit, slug, 3f, src, out cd)) return Empty();
                        var missions = new System.Collections.Generic.List<Mission> { cd };
                        float dmg = 60f + unit.GetProperty_Attack() * 0.30f;
                        foreach (LogicEntity_Unit e in enemies) missions.Add(Dmg(unit, e, dmg, 0f));
                        missions.Add(Heal(unit, unit, 40f * Math.Min(3, enemies.Count)));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "spear_of_shojin":
                    PhaseTick(fx, mana: 0, haste: 3, speed: 0, heal: 0f);
                    OnDeal(fx, 2, d => Heal(d.Unit, d.Unit, d.Total * 0.08f));
                    break;

                case "galeforce":
                    OnDeal(fx, 0, d => d.IsCrit ? Dmg(d.Unit, d.Other, 40f, 0f) : Empty());
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.GaleforceKey);
                    break;

                case "kraken_slayer":
                    OnDeal(fx, 1, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other,
                            80f + d.Other.GetProperty_MaxHp() * 0.04f, 0f)) : count;
                    });
                    break;

                case "immortal_shieldbow":
                    OnDeal(fx, 1, d => Heal(d.Unit, d.Unit, d.Total * 0.10f));
                    OnTake(fx, 0, d => Lifeline(d, slug, 0.30f, 0.25f, 8f));
                    break;

                case "blackfire_torch":
                    OnDeal(fx, 0, d => d.Magical > 0f ? Seq(Burn(d.Other, d.Src), Vuln(d.Other, d.Src)) : Empty());
                    break;

                case "shadowflame":
                    OnDeal(fx, 0, d =>
                    {
                        if (d.Magical <= 0f) return Empty();
                        bool shielded = false; float pct = 1f;
                        try { shielded = d.Other.GetProperty_ShieldBattle() > 0; pct = d.Other.GetProperty_HpPercentage(); }
                        catch (Exception) { }
                        return (shielded || pct < 0.40f) ? Dmg(d.Unit, d.Other, 0f, d.Magical * 0.15f) : Empty();
                    });
                    break;

                case "zhonyas_hourglass":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 10f);
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.ZhonyasKey);
                    break;

                case "explosive_orb":
                    OnDeal(fx, 0, d =>
                    {
                        if (d.Magical <= 0f) return Empty();
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 2f, d.Src, out cd)) return Empty();
                        var missions = new System.Collections.Generic.List<Mission> { cd };
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Dmg(d.Unit, e, 0f, d.Magical * 0.50f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "everfrost":
                    PhaseTick(fx, mana: 2, haste: 2, speed: 0, heal: 0f);
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.EverfrostKey);
                    break;

                case "duskblade_of_draktharr":
                    OnDeal(fx, 1, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 4f, d.Src, out cd)) return Empty();
                        return Seq(cd,
                            Dmg(d.Unit, d.Other, 100f + d.Unit.GetProperty_Attack() * 0.50f, 0f),
                            Slow(d.Other, d.Src));
                    });
                    OnKillAssist(fx, true, false, (unit, src) =>
                        EquipmentSystems.RemoveStatus(unit, EquipmentSystems.CooldownKey(slug)));
                    break;

                case "prowlers_claw":
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.ProwlersKey);
                    break;

                case "electroshock_vortex_blade":
                    OnDeal(fx, 1, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 3f, d.Src, out cd)) return Empty();
                        var missions = new System.Collections.Generic.List<Mission> { cd };
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Dmg(d.Unit, e, 0f, d.Total * 0.40f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "malefic_ember_axe":
                    OnDeal(fx, 0, d => Seq(Burn(d.Other, d.Src),
                        EquipmentSystems.StatusLayer(d.Other, EquipmentSystems.ArmorShredKey) < 6
                            ? EquipmentSystems.AddStatus(d.Other, EquipmentSystems.ArmorShredKey, 1, 3f, d.Src)
                            : Empty()));
                    break;

                case "regicide":
                    OnDeal(fx, 0, d =>
                    {
                        try
                        {
                            return d.Other.GetProperty_Attack() >= d.Unit.GetProperty_Attack()
                                ? Dmg(d.Unit, d.Other, d.Total * 0.12f, 0f) : Empty();
                        }
                        catch (Exception) { return Empty(); }
                    });
                    OnKillAssist(fx, true, false, (unit, src) =>
                    {
                        try { return unit.GetBehaviour_DoBattleGoldGainPure(50, UnitGoldSourceTypes.Bonus) ?? Empty(); }
                        catch (Exception) { return Empty(); }
                    });
                    break;

                case "gargoyle_stoneplate":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 10f);
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.GargoyleKey);
                    break;

                case "molten_shield":
                    OnPhase(fx, (unit, src) => Shield(unit, unit, 60f));
                    OnTake(fx, 0, d => d.Other == null ? Empty()
                        : Dmg(d.Unit, d.Other, 0f, 30f + d.Unit.GetProperty_MaxHp() * 0.03f));
                    break;

                case "starry_night_cloak":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.HealingMultiplier, 0.10f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.AddShieldMultiplier, 0.10f);
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit ally in EquipmentSystems.NearbyAllyHeroes(unit, 2))
                            missions.Add(Shield(unit, ally, 50f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "moonstone_renewer":
                    OnHealOrShieldAlly(fx, (unit, target, src) =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(unit, slug, 2f, src, out cd)) return Empty();
                        LogicEntity_Unit lowest = EquipmentSystems.LowestHpAlly(unit);
                        return Seq(cd, Heal(unit, lowest, 60f));
                    });
                    break;

                case "ardent_censer":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnHealOrShieldAlly(fx, (unit, target, src) =>
                        EquipmentSystems.StatusLayer(target, EquipmentSystems.AttackBuffKey) < 5
                            ? Buff(target, EquipmentSystems.AttackBuffKey, 1, 3f, src) : Empty());
                    break;

                case "mikaels_crucible":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.HealingMultiplier, 0.15f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.AddShieldMultiplier, 0.15f);
                    OnPhase(fx, (unit, src) => Heal(unit, EquipmentSystems.LowestHpAlly(unit), 40f));
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.MikaelsKey);
                    break;

                case "echoes_of_helia":
                    OnDeal(fx, 0, d => EquipmentSystems.AddStacks(d.Unit, slug, 1, 5, d.Src));
                    OnHealOrShieldAlly(fx, (unit, target, src) =>
                    {
                        int stacks = EquipmentSystems.Stacks(unit, slug);
                        if (stacks <= 0) return Empty();
                        LogicEntity_Unit enemy = EquipmentSystems.LowestHpEnemy(unit);
                        return Seq(
                            EquipmentSystems.AddStacks(unit, slug, -stacks, 5, src),
                            Heal(unit, target, 20f * stacks),
                            enemy == null ? Empty() : Dmg(unit, enemy, 0f, 20f * stacks));
                    });
                    break;

                case "imperial_mandate":
                    OnDeal(fx, 0, d =>
                    {
                        bool marked = EquipmentSystems.StatusLayer(d.Other, EquipmentSystems.VulnerabilityKey) > 0;
                        return Seq(Slow(d.Other, d.Src), Vuln(d.Other, d.Src),
                            marked ? Dmg(d.Unit, d.Other, 0f, d.Total * 0.10f) : Empty());
                    });
                    break;

                case "guinsoos_rageblade":
                    OnDeal(fx, 1, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        Mission buff = EquipmentSystems.StatusLayer(d.Unit, EquipmentSystems.AttackBuffKey) < 5
                            ? Buff(d.Unit, EquipmentSystems.AttackBuffKey, 1, 3f, d.Src) : Empty();
                        return proc
                            ? Seq(count, buff, Dmg(d.Unit, d.Other, 0f, 60f + d.Unit.GetProperty_Attack() * 0.30f))
                            : Seq(count, buff);
                    });
                    break;

                case "innervating_locket":
                    PhaseTick(fx, mana: 2, haste: 0, speed: 0, heal: 0f);
                    OnHealOrShieldAlly(fx, (unit, target, src) =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(unit, slug, 2f, src, out cd)) return Empty();
                        return Seq(cd,
                            EquipmentSystems.ChargeTick(unit, src, 0, 2, 0),
                            EquipmentSystems.ChargeTick(target, src, 0, 2, 0),
                            Heal(unit, unit, 30f));
                    });
                    break;

                case "sanguine_gift":
                    OnDeal(fx, 0, d => Heal(d.Unit, d.Unit, d.Total * 0.15f));
                    OnKillAssist(fx, true, false, (unit, src) =>
                        EquipmentSystems.StatusLayer(unit, EquipmentSystems.AttackBuffKey) < 10
                            ? Buff(unit, EquipmentSystems.AttackBuffKey, 1, 0f, src) : Empty());
                    break;

                case "cruelty":
                    OnDeal(fx, 0, d =>
                    {
                        Mission extra = Empty();
                        try
                        {
                            if (d.Other.GetProperty_HpPercentage() < 0.40f)
                                extra = Dmg(d.Unit, d.Other, d.Total * 0.15f, 0f);
                        }
                        catch (Exception) { }
                        return Seq(extra, EquipmentSystems.TryExecute(d.Other, 0.08f));
                    });
                    break;

                case "carnivorous_axe":
                    OnDeal(fx, 0, d => Heal(d.Unit, d.Unit, d.Total * 0.08f));
                    StackProperty(fx, slug, 10, 3f, 15f, 0f);
                    OnKillAssist(fx, true, true, (unit, src) =>
                        EquipmentSystems.AddStacks(unit, slug, 1, 10, src));
                    break;

                case "hextech_boltsling":
                    OnDeal(fx, 1, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 4, d.Src, out proc);
                        if (!proc) return count;
                        var missions = new System.Collections.Generic.List<Mission>
                            { count, Slow(d.Other, d.Src), EquipmentSystems.ChargeTick(d.Unit, d.Src, 0, 0, 5) };
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Dmg(d.Unit, e, 0f, d.Total * 0.40f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "crown_of_the_shattered_queen":
                    OnPhase(fx, (unit, src) =>
                    {
                        try { return unit.GetProperty_ShieldBattle() > 0 ? Empty() : Shield(unit, unit, 150f); }
                        catch (Exception) { return Empty(); }
                    });
                    fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, ctx =>
                    {
                        LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                        try
                        {
                            if (unit != null && unit.GetProperty_ShieldBattle() > 0)
                                ctx.AddValue(Value.New(30f));
                        }
                        catch (Exception) { }
                    });
                    break;

                case "night_harvester":
                    OnDeal(fx, 0, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 4f, d.Src, out cd)) return Empty();
                        return Seq(cd,
                            Dmg(d.Unit, d.Other, 0f, 90f + d.Unit.GetProperty_Attack() * 0.40f),
                            Heal(d.Unit, d.Unit, 50f),
                            EquipmentSystems.ChargeTick(d.Unit, d.Src, 0, 0, 5));
                    });
                    break;

                case "riftmaker":
                    StackProperty(fx, slug, 5, 4f, 0f, 0f);
                    OnPhase(fx, (unit, src) => EquipmentSystems.AddStacks(unit, slug, 1, 5, src));
                    OnDeal(fx, 0, d => Heal(d.Unit, d.Unit,
                        d.Total * 0.02f * Math.Min(5, EquipmentSystems.Stacks(d.Unit, slug))));
                    break;

                case "stridebreaker":
                    PhaseTick(fx, mana: 0, haste: 0, speed: 1, heal: 0f);
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.StridebreakerKey);
                    break;

                case "sundered_sky":
                    OnDeal(fx, 1, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 4f, d.Src, out cd)) return Empty();
                        float missing = Math.Max(0, d.Unit.GetProperty_MaxHp() - d.Unit.GetProperty_Hp());
                        return Seq(cd,
                            Dmg(d.Unit, d.Other, d.Unit.GetProperty_Attack() * 0.80f, 0f),
                            Heal(d.Unit, d.Unit, missing * 0.10f));
                    });
                    break;

                case "unending_despair":
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        float total = 0f;
                        foreach (LogicEntity_Unit e in EquipmentSystems.NearbyEnemyHeroes(unit, 2))
                        {
                            float dmg = e.GetProperty_MaxHp() * 0.03f;
                            total += dmg;
                            missions.Add(Dmg(unit, e, 0f, dmg));
                        }
                        if (total > 0f) missions.Add(Heal(unit, unit, total * 0.50f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "steraks_gage":
                    OnTake(fx, 0, d =>
                    {
                        Mission shield = Lifeline(d, slug, 0.35f, 0.25f, 8f);
                        // Lifeline returns Empty when not triggered / cooling down.
                        return shield;
                    });
                    break;

                case "cryptbloom":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnKillAssist(fx, true, false, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit ally in EquipmentSystems.TeamHeroes(unit, true))
                            missions.Add(Heal(unit, ally, 100f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "profane_hydra":
                    OnDeal(fx, 1, d =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Dmg(d.Unit, e, d.Total * 0.40f, 0f));
                        missions.Add(EquipmentSystems.TryExecute(d.Other, 0.05f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "anathemas_chains":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 10f);
                    OnPhase(fx, (unit, src) =>
                    {
                        LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(unit);
                        return target == null ? Empty()
                            : EquipmentSystems.AddStatus(target, EquipmentSystems.MarkKey, 1, 2f, src);
                    });
                    break;

                case "lord_van_damms_pillager":
                    Penetration(fx, 0.25f);
                    OnDeal(fx, 0, d =>
                    {
                        if (!d.IsCrit) return Empty();
                        try { return d.Unit.GetBehaviour_DoBattleGoldGainPure(10, UnitGoldSourceTypes.Bonus) ?? Empty(); }
                        catch (Exception) { return Empty(); }
                    });
                    break;

                case "odyns_veil":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 20f);
                    OnPhase(fx, (unit, src) => Shield(unit, unit, 50f));
                    OnTake(fx, 0, d => d.Magical > 0f ? Shield(d.Unit, d.Unit, d.Magical * 0.25f) : Empty());
                    break;

                case "hextech_sweeper":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit e in EquipmentSystems.NearbyEnemyHeroes(unit, 2))
                            missions.Add(Slow(e, src));
                        return Seq(missions.ToArray());
                    });
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.HextechSweeperKey);
                    break;

                case "rite_of_ruin":
                    OnDeal(fx, 0, d =>
                    {
                        int stacks = EquipmentSystems.Stacks(d.Unit, slug) + 1;
                        if (stacks < 5) return EquipmentSystems.AddStacks(d.Unit, slug, 1, 5, d.Src);
                        var missions = new System.Collections.Generic.List<Mission>
                            { EquipmentSystems.AddStacks(d.Unit, slug, -4, 5, d.Src) };
                        float dmg = 120f + d.Unit.GetProperty_Attack() * 0.50f;
                        missions.Add(Seq(Dmg(d.Unit, d.Other, 0f, dmg), Vuln(d.Other, d.Src)));
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Seq(Dmg(d.Unit, e, 0f, dmg), Vuln(e, d.Src)));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "demonic_embrace":
                    fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, ctx =>
                    {
                        LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                        try
                        {
                            if (unit != null)
                                ctx.AddValue(Value.New(unit.GetProperty_MaxHp() * 0.02f));
                        }
                        catch (Exception) { }
                    });
                    OnDeal(fx, 0, d => Burn(d.Other, d.Src));
                    break;

                case "hemomancers_helm":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.HealingMultiplier, 0.15f);
                    OnDeal(fx, 0, d => Heal(d.Unit, d.Unit, d.Total * 0.12f));
                    break;

                case "empyrean_promise":
                    OnPhase(fx, (unit, src) =>
                    {
                        LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(unit);
                        if (ally == null) return Empty();
                        Mission heal = Empty();
                        try
                        {
                            if (ally.GetProperty_HpPercentage() < 0.40f)
                                heal = Heal(unit, ally, 120f);
                        }
                        catch (Exception) { }
                        return Seq(Shield(unit, ally, 80f), heal);
                    });
                    break;

                case "reverberation":
                    OnDeal(fx, 2, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other, 0f, d.Total * 0.25f)) : count;
                    });
                    break;

                case "pyromancers_cloak":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 15f);
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit e in EquipmentSystems.NearbyEnemyHeroes(unit, 2))
                            missions.Add(Burn(e, src));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "deathfire_grasp":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    SupportActive(fx, EquipmentSystems.StackKey(slug), DerivedCards.DeathfireKey);
                    break;

                case "sword_of_the_divine":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnDeal(fx, 1, d =>
                    {
                        bool proc; Mission count = EveryNth(d.Unit, slug, 3, d.Src, out proc);
                        return proc ? Seq(count, Dmg(d.Unit, d.Other, d.Unit.GetProperty_Attack(), 0f)) : count;
                    });
                    break;

                case "madreds_bloodrazor":
                    PhaseTick(fx, mana: 0, haste: 2, speed: 0, heal: 0f);
                    OnDeal(fx, 1, d => Dmg(d.Unit, d.Other, 0f, d.Other.GetProperty_Hp() * 0.03f));
                    break;

                case "leviathan":
                    StackProperty(fx, slug, 10, 3f, 15f, 2f);
                    OnKillAssist(fx, true, true, (unit, src) =>
                        EquipmentSystems.AddStacks(unit, slug, 1, 10, src));
                    fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleDie, ctx =>
                    {
                        LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                        if (unit == null) return Empty();
                        int stacks = EquipmentSystems.Stacks(unit, slug);
                        return EquipmentSystems.AddStacks(unit, slug, -(stacks / 2), 10, SourceId(ctx));
                    });
                    break;

                case "adaptive_helm":
                    OnTake(fx, 0, d =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        if (d.Physical > 0f && EquipmentSystems.StatusLayer(d.Unit, EquipmentSystems.AdaptivePhysicalKey) < 6)
                            missions.Add(Buff(d.Unit, EquipmentSystems.AdaptivePhysicalKey, 1, 3f, d.Src));
                        if (d.Magical > 0f && EquipmentSystems.StatusLayer(d.Unit, EquipmentSystems.AdaptiveMagicalKey) < 6)
                            missions.Add(Buff(d.Unit, EquipmentSystems.AdaptiveMagicalKey, 1, 3f, d.Src));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "aegis_of_the_legion":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistancePhysical_ExtraAdded, 10f);
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 10f);
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>();
                        foreach (LogicEntity_Unit ally in EquipmentSystems.NearbyAllyHeroes(unit, 2))
                        {
                            missions.Add(Buff(ally, EquipmentSystems.ArmorBuffKey, 1, 2f, src));
                            missions.Add(Buff(ally, EquipmentSystems.ResistanceBuffKey, 1, 2f, src));
                        }
                        return Seq(missions.ToArray());
                    });
                    break;

                case "ludens_tempest":
                    PhaseTick(fx, mana: 2, haste: 2, speed: 0, heal: 0f);
                    OnDeal(fx, 2, d =>
                    {
                        Mission cd;
                        if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, 3f, d.Src, out cd)) return Empty();
                        float dmg = 70f + d.Unit.GetProperty_Attack() * 0.30f;
                        var missions = new System.Collections.Generic.List<Mission>
                            { cd, Dmg(d.Unit, d.Other, 0f, dmg) };
                        foreach (LogicEntity_Unit e in EquipmentSystems.HeroesAround(d.Other, 2, 0))
                            if (e.Id != d.Other.Id) missions.Add(Dmg(d.Unit, e, 0f, dmg * 0.50f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "radiant_virtue":
                    OnPhase(fx, (unit, src) =>
                    {
                        var missions = new System.Collections.Generic.List<Mission>
                            { Shield(unit, unit, 60f) };
                        foreach (LogicEntity_Unit ally in EquipmentSystems.NearbyAllyHeroes(unit, 2))
                            missions.Add(Heal(unit, ally, 60f));
                        return Seq(missions.ToArray());
                    });
                    break;

                case "hullbreaker":
                    OnPhase(fx, (unit, src) =>
                    {
                        if (EquipmentSystems.NearbyAllyHeroes(unit, 2).Count > 0) return Empty();
                        return Seq(
                            EquipmentSystems.StatusLayer(unit, EquipmentSystems.AttackBuffKey) < 5
                                ? Buff(unit, EquipmentSystems.AttackBuffKey, 1, 2f, src) : Empty(),
                            EquipmentSystems.StatusLayer(unit, EquipmentSystems.ArmorBuffKey) < 5
                                ? Buff(unit, EquipmentSystems.ArmorBuffKey, 1, 2f, src) : Empty());
                    });
                    OnDeal(fx, 0, d => IsHero(d.Other) ? Empty()
                        : Dmg(d.Unit, d.Other, d.Total * 0.20f, 0f));
                    break;

                case "blade_of_the_ruined_king":
                    OnDeal(fx, 0, d => Heal(d.Unit, d.Unit, d.Total * 0.12f));
                    OnDeal(fx, 1, d =>
                    {
                        Mission cd;
                        Mission slow = EquipmentSystems.TryStartCooldown(d.Unit, slug, 3f, d.Src, out cd)
                            ? Seq(cd, Slow(d.Other, d.Src)) : Empty();
                        return Seq(Dmg(d.Unit, d.Other, d.Other.GetProperty_Hp() * 0.04f, 0f), slow);
                    });
                    break;

                case "force_of_nature":
                    Property(fx, LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded, 15f);
                    StackProperty(fx, slug, 5, 0f, 0f, 0f);
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceResistanceMagical_ExtraAdded,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            ctx.AddValue(Value.New(
                                3f * Math.Min(5, EquipmentSystems.Stacks(unit, slug))));
                        });
                    OnTake(fx, 0, d => d.Magical > 0f
                        ? EquipmentSystems.AddStacks(d.Unit, slug, 1, 5, d.Src) : Empty());
                    PhaseTick(fx, mana: 0, haste: 0, speed: 2, heal: 30f);
                    break;
            }
        }

        private static Mission Lifeline(DmgInfo d, string slug, float threshold, float shieldFraction, float cooldown)
        {
            try
            {
                int hp = d.Unit.GetProperty_Hp();
                int max = d.Unit.GetProperty_MaxHp();
                if (max <= 0 || hp > max * threshold) return Empty();
                Mission cd;
                if (!EquipmentSystems.TryStartCooldown(d.Unit, slug, cooldown, d.Src, out cd)) return Empty();
                Mission extra = slug == "steraks_gage"
                    ? Seq(EquipmentSystems.Dispel(d.Unit, Utility.GameSystem.StatusSystem.StatusTypes.Negative),
                          Buff(d.Unit, EquipmentSystems.AttackBuffKey, 3, 3f, d.Src))
                    : Empty();
                return Seq(cd, Shield(d.Unit, d.Unit, max * shieldFraction), extra);
            }
            catch (Exception) { return Empty(); }
        }

        private static void StackProperty(EffectorSettingObject fx, string slug, int cap,
            float attackPer, float hpPer, float armorPer)
        {
            if (attackPer != 0f)
                fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, ctx =>
                    ctx.AddValue(Value.New(attackPer *
                        Math.Min(cap, EquipmentSystems.Stacks(EquipmentSystems.InvokerUnit(ctx), slug)))));
            if (hpPer != 0f)
                fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded, ctx =>
                    ctx.AddValue(Value.New(hpPer *
                        Math.Min(cap, EquipmentSystems.Stacks(EquipmentSystems.InvokerUnit(ctx), slug)))));
            if (armorPer != 0f)
                fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, ctx =>
                    ctx.AddValue(Value.New(armorPer *
                        Math.Min(cap, EquipmentSystems.Stacks(EquipmentSystems.InvokerUnit(ctx), slug)))));
        }

        private static Guid SourceId(BehaviourOpInvokeContext ctx)
        {
            return ctx?.CurrentEntity?.Id ?? Guid.Empty;
        }

        private static void Property(EffectorSettingObject fx, Guid opId, float value)
        {
            fx.AddPropertyAction(opId, ctx => ctx.AddValue(Value.New(value)));
        }

        private static void Penetration(EffectorSettingObject fx, float value)
        {
            if (!AioOptions.Get(AioOptions.EquipmentPenetration)) return;
            Property(fx, LogicEntity_Unit.PropertyOpIds.AttackArmorPenetration_ExtraAdded, value);
        }

        private delegate Mission DamageHandler(LogicEntity_Unit unit, LogicEntity_Unit other, float damage, Guid sourceId);

        private static void OnDealDamage(EffectorSettingObject fx, DamageHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                ctx => Damage(ctx, handler));
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                ctx => Damage(ctx, handler));
        }

        private static void OnTakeDamage(EffectorSettingObject fx, DamageHandler handler)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleTakeDamageAfter,
                ctx => Damage(ctx, handler));
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnFightUnitTakeDamage,
                ctx => Damage(ctx, handler));
        }

        private static Mission Damage(BehaviourOpInvokeContext ctx, DamageHandler handler)
        {
            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
            LogicEntity_Unit other = EquipmentSystems.OtherUnit(ctx);
            if (unit == null || other == null) return Empty();
            if (!EquipmentSystems.TryEnterHandler()) return Empty();
            try
            {
                return handler(unit, other, EquipmentSystems.FirstNumber(ctx), SourceId(ctx)) ?? Empty();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Damage handler failed: " + ex.Message);
                return Empty();
            }
            finally { EquipmentSystems.ExitHandler(); }
        }

        private static void GrievousOnDamage(EffectorSettingObject fx)
        {
            OnDealDamage(fx, (unit, victim, dmg, src) =>
                EquipmentSystems.ApplyGrievousWounds(victim, src));
        }

        /// <summary>Support-item active: +1 charge per phase start; at 4
        /// charges grant the item's derived card and reset. Gated by the
        /// SupportActive option at wiring time.</summary>
        private static void SupportActive(EffectorSettingObject fx, string chargeKey, string cardKey)
        {
            if (!AioOptions.Get(AioOptions.EquipmentSupportActive)) return;
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null) return Empty();
                    int charge = EquipmentSystems.StatusLayer(unit, chargeKey) + 1;
                    if (charge < 4)
                        return EquipmentSystems.AddStatus(unit, chargeKey, 1, 0f, SourceId(ctx));
                    Mission reset = EquipmentSystems.AddStatus(
                        unit, chargeKey, -(charge - 1), 0f, SourceId(ctx));
                    Mission grant = DerivedCards.Grant(unit, cardKey);
                    return Missions.Composite.Sequential(reset, grant);
                });
        }

        private static void PhaseTick(EffectorSettingObject fx, int mana, int haste, int speed, float heal, int reviveStack = 0)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null) return Empty();
                    Mission charge = EquipmentSystems.ChargeTick(unit, SourceId(ctx), mana, haste, speed);
                    Mission healMission = heal > 0f
                        ? unit.GetBehaviour_DoBattleHealValue(heal, true, unit) ?? Empty()
                        : Empty();
                    Mission revive = reviveStack > 0 && AioOptions.Get(AioOptions.EquipmentRevive)
                        ? EquipmentSystems.AddStatus(unit, EquipmentSystems.ReviveStackKey, reviveStack, 0f, SourceId(ctx))
                        : Empty();
                    return Missions.Composite.Sequential(charge, healMission, revive);
                });
        }

        private static Mission MejaiChange(BehaviourOpInvokeContext ctx, int delta)
        {
            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
            if (unit == null) return Empty();
            int current = EquipmentSystems.StatusLayer(unit, EquipmentSystems.MejaiStackKey);
            int next = Math.Max(0, Math.Min(25, current + delta));
            if (next == current) return Empty();
            return EquipmentSystems.AddStatus(
                unit, EquipmentSystems.MejaiStackKey, next - current, 0f, SourceId(ctx));
        }

        private static void ManaItem(EffectorSettingObject fx, int cap, bool attackFromCap)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    EquipmentSystems.AddManaCap(EquipmentSystems.InvokerUnit(ctx), cap);
                    return Empty();
                });
            if (attackFromCap)
            {
                fx.AddPropertyAction(
                    LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                    ctx =>
                    {
                        LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                        EquipmentSystems.AddManaCap(unit, cap);
                        ctx.AddValue(Value.New(EquipmentSystems.ManaCap(unit) * 0.50f));
                    });
            }
        }

        private static void TransformCheck(EffectorSettingObject fx, string targetSlug)
        {
            fx.AddBehaviourMission(
                LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null) return Empty();
                    int consumed;
                    if (!EquipmentSystems.ManaConsumedByUnit.TryGetValue(unit.Id, out consumed)
                        || consumed < 120)
                        return Empty();
                    try
                    {
                        var target = Utility.SettingSystem.SettingCenter
                            .GetSetting<HeroEquipmentSetting>("EQUIP_AIO_" + targetSlug.ToUpperInvariant());
                        var current = ctx.CurrentEntity as LogicEntity_HeroEquipment;
                        if (target == null || current == null) return Empty();
                        return unit.GetBehaviour_DoEquipmentReplace(current, target) ?? Empty();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[GodfatherAIO][Equipment] Transform failed: " + ex.Message);
                        return Empty();
                    }
                });
        }
    }
}

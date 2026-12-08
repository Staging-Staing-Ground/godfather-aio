using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
using GodfatherAio.Blocks.Traits;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.HeroAbilities
{
    /// <summary>
    /// Phase 7A hero ability effector missions. Each named ability
    /// setting object gets missions on its own effector, so a mechanic
    /// fires once per event (not once per ability). State lives in
    /// carrier statuses (HeroAbilityCommon). Numbers follow the
    /// pure-logic models in Blocks/Heroes where they exist; cadence
    /// numbers for passive triggers are designed defaults (user veto),
    /// because abilities have no active-cast hook in the official API —
    /// actives are approximated as cooldown-gated phase/kill procs.
    /// Every handler is exception-guarded and re-entry-guarded; a
    /// failing hero safe-disables itself for the session.
    /// </summary>
    internal static class HeroAbilityEffects
    {
        public static readonly string[] Slugs =
        {
            "janna", "ahri", "anivia", "aphelios", "camille", "essa",
            "evelynn", "jhin", "kaisa", "kayn", "kindred", "pyke",
            "qiyana", "shuangjin", "thresh", "viego", "yone", "zed",
        };

        private static readonly HashSet<string> Disabled = new HashSet<string>();

        public static bool IsDisabled(string slug) { return Disabled.Contains(slug); }

        /// <summary>Ability keys per hero, in registration order.</summary>
        public static string[] AbilityKeys(string slug)
        {
            switch (slug)
            {
                case "janna": return new[] { "AIO_ABILITY_JANNA_TAILWIND" };
                case "ahri": return new[] { "AIO_ABILITY_AHRI_SPIRIT_CHARGES", "AIO_ABILITY_AHRI_CHARM", "AIO_ABILITY_AHRI_SPIRIT_RUSH" };
                case "anivia": return new[] { "AIO_ABILITY_ANIVIA_REBIRTH", "AIO_ABILITY_ANIVIA_ICE_WALL", "AIO_ABILITY_ANIVIA_GLACIAL_STORM" };
                case "aphelios": return new[] { "AIO_ABILITY_APHELIOS_WEAPON_ROTATION", "AIO_ABILITY_APHELIOS_CHAKRAMS", "AIO_ABILITY_APHELIOS_MOONFALL" };
                case "camille": return new[] { "AIO_ABILITY_CAMILLE_TWO_KICKS", "AIO_ABILITY_CAMILLE_HOOKSHOT_PURSUIT", "AIO_ABILITY_CAMILLE_ULTIMATUM" };
                case "essa": return new[] { "AIO_ABILITY_ESSA_BLADE_OF_SIN", "AIO_ABILITY_ESSA_CALAMITY_FLURRY", "AIO_ABILITY_ESSA_ABSOLUTION" };
                case "evelynn": return new[] { "AIO_ABILITY_EVELYNN_STEALTH", "AIO_ABILITY_EVELYNN_ALLURE", "AIO_ABILITY_EVELYNN_FINISHER" };
                case "jhin": return new[] { "AIO_ABILITY_JHIN_FOUR_SHOTS", "AIO_ABILITY_JHIN_GRENADE", "AIO_ABILITY_JHIN_CURTAIN_CALL" };
                case "kaisa": return new[] { "AIO_ABILITY_KAISA_PLASMA", "AIO_ABILITY_KAISA_VOID_SEEKER", "AIO_ABILITY_KAISA_KILLER_INSTINCT" };
                case "kayn": return new[] { "AIO_ABILITY_KAYN_FORM_CHOICE", "AIO_ABILITY_KAYN_REAPING_SLASH", "AIO_ABILITY_KAYN_SHADOW_STEP" };
                case "kindred": return new[] { "AIO_ABILITY_KINDRED_MARKS", "AIO_ABILITY_KINDRED_ARROWS", "AIO_ABILITY_KINDRED_LAMBS_RESPITE" };
                case "pyke": return new[] { "AIO_ABILITY_PYKE_EXECUTE_LINE", "AIO_ABILITY_PYKE_HOOK", "AIO_ABILITY_PYKE_DEATH_FROM_BELOW" };
                case "qiyana": return new[] { "AIO_ABILITY_QIYANA_ELEMENTAL_ENCHANT", "AIO_ABILITY_QIYANA_TERRAIN_BLADE", "AIO_ABILITY_QIYANA_SUPREME_DISPLAY" };
                case "shuangjin": return new[] { "AIO_ABILITY_SHUANGJIN_FROSTPLATE_GROWTH", "AIO_ABILITY_SHUANGJIN_EMBERGUARD_AEGIS", "AIO_ABILITY_SHUANGJIN_FROST_EMBER_TRANSFORM" };
                case "thresh": return new[] { "AIO_ABILITY_THRESH_SOULS", "AIO_ABILITY_THRESH_HOOK", "AIO_ABILITY_THRESH_LANTERN" };
                case "viego": return new[] { "AIO_ABILITY_VIEGO_SOUL_CLAIM", "AIO_ABILITY_VIEGO_SEVEN_SWORDS", "AIO_ABILITY_VIEGO_HEARTBREAKER" };
                case "yone": return new[] { "AIO_ABILITY_YONE_STEEL", "AIO_ABILITY_YONE_SPIRIT_FORM", "AIO_ABILITY_YONE_FATE_SEALED" };
                case "zed": return new[] { "AIO_ABILITY_ZED_SHADOWS", "AIO_ABILITY_ZED_SHADOW_SWAP", "AIO_ABILITY_ZED_DEATH_MARK" };
                default: return new string[0];
            }
        }

        /// <summary>Wire one hero. Returns abilities wired (0 = hero
        /// toggle off, not registered, or safe-disabled).</summary>
        public static int WireHero(SettingObjectLoadedContext context, string slug)
        {
            HeroEntry entry = HeroRegistry.Find(slug);
            if (entry == null || !HeroRegistry.IsEnabled(entry)) return 0;
            if (Disabled.Contains(slug)) return 0;
            int wired = 0;
            try
            {
                string[] keys = AbilityKeys(slug);
                for (int i = 0; i < keys.Length; i++)
                {
                    HeroAbilitySettingObject ability = null;
                    try { ability = context.GetObject<HeroAbilitySettingObject>(keys[i]); }
                    catch (Exception) { }
                    if (ability == null) continue;
                    if (!TraitsCommon.MarkWired(ability)) { wired++; continue; }
                    WireAbility(slug, i, ability.effector);
                    wired++;
                }
            }
            catch (Exception ex)
            {
                Disabled.Add(slug);
                Debug.LogWarning("[GodfatherAIO][HeroAbilities] " + slug +
                                 " safe-disabled: " + ex.Message);
                return 0;
            }
            return wired;
        }

        private static void WireAbility(string slug, int index, EffectorSettingObject fx)
        {
            // index: 0/1/2 = first/second/third ability of the hero.
            string id = slug + ":" + index;
            switch (slug)
            {
                case "janna":
                    Phase(fx, id); HealShield(fx, id); break;
                case "ahri":
                    if (index == 0) { Deal(fx, id); KillAssist(fx, id); }
                    else if (index == 1) Phase(fx, id);
                    else { KillAssist(fx, id); Deal(fx, id); }
                    break;
                case "anivia":
                    if (index == 0) BeforeDie(fx, id);
                    else Phase(fx, id);
                    break;
                case "aphelios":
                    if (index == 0) Phase(fx, id);
                    else if (index == 1) Deal(fx, id);
                    else { Phase(fx, id); KillAssist(fx, id); }
                    break;
                case "camille":
                    if (index == 0) Deal(fx, id);
                    else if (index == 1) { Move(fx, id); Phase(fx, id); }
                    else { Phase(fx, id); Deal(fx, id); }
                    break;
                case "essa":
                    if (index == 0) Deal(fx, id);
                    else Phase(fx, id);
                    if (index == 2) KillAssist(fx, id);
                    break;
                case "evelynn":
                    if (index == 0) { Phase(fx, id); Deal(fx, id); }
                    else if (index == 1) { Phase(fx, id); Deal(fx, id); }
                    else { Deal(fx, id); KillAssist(fx, id); }
                    break;
                case "jhin":
                    if (index == 0) Deal(fx, id);
                    else Phase(fx, id);
                    break;
                case "kaisa":
                    if (index == 0) Deal(fx, id);
                    else if (index == 1) Phase(fx, id);
                    else { KillAssist(fx, id); Phase(fx, id); }
                    break;
                default:
                    HeroAbilityEffectsB.WireAbility(slug, index, fx, id);
                    break;
            }
        }

        // ---- hook registration helpers (shared with EffectsB) ----

        internal static void Phase(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx => Run(id + ":phase", ctx));
        }
        internal static void Deal(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                ctx => Run(id + ":deal", ctx));
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                ctx => Run(id + ":deal", ctx));
        }
        internal static void Take(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleTakeDamageAfter,
                ctx => Run(id + ":take", ctx));
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitTakeDamage,
                ctx => Run(id + ":take", ctx));
        }
        internal static void KillAssist(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleKill,
                ctx => Run(id + ":kill", ctx));
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleAssistKill,
                ctx => Run(id + ":assist", ctx));
        }
        internal static void HealShield(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitHealTarget,
                ctx => Run(id + ":healshield", ctx));
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitShieldTarget,
                ctx => Run(id + ":healshield", ctx));
        }
        internal static void Move(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnMove,
                ctx => Run(id + ":move", ctx));
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnMoveByCard,
                ctx => Run(id + ":move", ctx));
        }
        internal static void BeforeDie(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightUnitBeforeDie,
                ctx => Run(id + ":beforedie", ctx));
        }
        internal static void FightEnd(EffectorSettingObject fx, string id)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnFightEnd,
                ctx => Run(id + ":fightend", ctx));
        }

        internal static Mission Run(string id, BehaviourOpInvokeContext ctx)
        {
            string slug = id.Substring(0, id.IndexOf(':'));
            if (Disabled.Contains(slug)) return HeroAbilityCommon.Empty();
            if (!EquipmentSystems.TryEnterHandler()) return HeroAbilityCommon.Empty();
            try
            {
                LogicEntity_Unit hero = HeroAbilityCommon.Hero(ctx);
                if (hero == null) return HeroAbilityCommon.Empty();
                HeroAbilityCommon.Hit hit = HeroAbilityCommon.ParseHit(ctx, hero);
                Mission m = Dispatch(id, hero, hit, ctx);
                return m ?? HeroAbilityCommon.Empty();
            }
            catch (Exception ex)
            {
                Disabled.Add(slug);
                Debug.LogWarning("[GodfatherAIO][HeroAbilities] " + slug +
                                 " proc failed, safe-disabled: " + ex.Message);
                return HeroAbilityCommon.Empty();
            }
            finally { EquipmentSystems.ExitHandler(); }
        }

        private static Mission Dispatch(string id, LogicEntity_Unit hero,
            HeroAbilityCommon.Hit hit, BehaviourOpInvokeContext ctx)
        {
            Guid src = hero.Id;
            Mission cd;
            switch (id)
            {
                // ---------- Janna: Tailwind bond ----------
                case "janna:0:phase":
                {
                    // Bond = lowest-HP ally: shield + speed, and her hand
                    // cards cost 1 less (bond discount approximation via
                    // the equipment cost-override path).
                    LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(hero) ?? hero;
                    EquipmentSystems.ReduceHandCardCosts(hero, TailwindBond.Discount);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Shield(hero, ally, 40f),
                        HeroAbilityCommon.Add(ally, "janna", "TAILWIND", 1, 2f, src),
                        HeroAbilityCommon.Buff(ally, EquipmentSystems.SpeedBuffKey, 1, src));
                }
                case "janna:0:healshield":
                {
                    LogicEntity_Unit target = TraitsCommon.OtherUnit(ctx, hero);
                    if (target == null || target.Id == hero.Id) return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "janna", 1f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Shield(hero, target, 30f));
                }

                // ---------- Ahri ----------
                case "ahri:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    // Orb hits bank a charge every 3rd damaging hit
                    // (cadence approximation); charm/kill bank directly.
                    Mission count = HeroAbilityCommon.AddCapped(hero, "ahri", "CHARGES", 0, 3, src);
                    int charges = HeroAbilityCommon.Layers(hero, "ahri", "CHARGES");
                    Mission bonus = HeroAbilityCommon.Layers(hit.Other, "ahri", "CHARMED") > 0
                        ? HeroAbilityCommon.Damage(hero, hit.Other, 0f, hit.Total * 0.05f * Math.Max(1, charges))
                        : HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(count, bonus,
                        EveryThird(hero, "ahri", src)
                            ? HeroAbilityCommon.AddCapped(hero, "ahri", "CHARGES", 1, AhriSpiritCharges.MaxCharges, src)
                            : HeroAbilityCommon.Empty());
                }
                case "ahri:0:kill":
                case "ahri:0:assist":
                    return HeroAbilityCommon.AddCapped(hero, "ahri", "CHARGES", 1,
                        AhriSpiritCharges.MaxCharges, src);
                case "ahri:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "ahri", 4f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Add(target, "ahri", "CHARMED", 1,
                            AhriSpiritCharges.CharmWindowRounds, src),
                        HeroAbilityCommon.Slow(target, src),
                        HeroAbilityCommon.AddCapped(hero, "ahri", "CHARGES", 1,
                            AhriSpiritCharges.MaxCharges, src));
                }
                case "ahri:2:kill":
                case "ahri:2:assist":
                {
                    int charges = HeroAbilityCommon.Layers(hero, "ahri", "CHARGES");
                    if (charges <= 0) return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.AddCapped(hero, "ahri", "CHARGES", -charges, 3, src),
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, charges, src),
                        target != null
                            ? HeroAbilityCommon.Damage(hero, target, 0f, 25f * charges)
                            : HeroAbilityCommon.Empty());
                }
                case "ahri:2:deal":
                    return HeroAbilityCommon.Empty(); // pursuit bonus rides on CHARGES attack

                // ---------- Anivia ----------
                case "anivia:0:beforedie":
                {
                    if (HeroAbilityCommon.Layers(hero, "anivia", "EGG_CD") > 0)
                        return HeroAbilityCommon.Empty();
                    // Egg approximated as immediate revive at 50% HP +
                    // shield (no egg unit in official API); long cooldown.
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Add(hero, "anivia", "EGG_CD", 1,
                            AniviaRebirth.RebirthCooldownRounds, src),
                        HeroAbilityCommon.Revive(hero, AniviaRebirth.ReviveHpPercent / 100f),
                        HeroAbilityCommon.Shield(hero, hero, HeroAbilityCommon.MaxHp(hero) * 0.20f));
                }
                case "anivia:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "anivia", 4f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    var missions = new List<Mission> { cd };
                    foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(hero, 2))
                    {
                        missions.Add(HeroAbilityCommon.Slow(enemy, src, 2));
                        missions.Add(HeroAbilityCommon.Add(enemy, "anivia", "CHILLED", 1, 2f, src));
                    }
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }
                case "anivia:2:phase":
                {
                    var missions = new List<Mission>();
                    foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(hero, 2))
                    {
                        bool chilled = HeroAbilityCommon.Layers(enemy, "anivia", "CHILLED") > 0;
                        float dmg = 30f * (chilled ? 1f + AniviaRebirth.ChilledBonusPercent / 100f : 1f);
                        missions.Add(HeroAbilityCommon.Damage(hero, enemy, 0f, dmg));
                        missions.Add(HeroAbilityCommon.AddCapped(enemy, "anivia", "CHILLED", 1, 3, src));
                    }
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }

                // ---------- Aphelios ----------
                case "aphelios:0:phase":
                {
                    int weapon = (HeroAbilityCommon.Layers(hero, "aphelios", "WEAPON") + 1) % 5;
                    int have = HeroAbilityCommon.Layers(hero, "aphelios", "WEAPON");
                    Mission set = HeroAbilityCommon.Add(hero, "aphelios", "WEAPON",
                        weapon - have, 0f, src);
                    // Weapon flavour rotation: attack/speed/shield cycle.
                    Mission flavour = weapon % 3 == 0
                        ? HeroAbilityCommon.Buff(hero, EquipmentSystems.AttackBuffKey, 1, src)
                        : weapon % 3 == 1
                            ? HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src)
                            : HeroAbilityCommon.Shield(hero, hero, 30f);
                    return HeroAbilityCommon.Seq(set, flavour,
                        HeroAbilityCommon.AddCapped(hero, "aphelios", "CHAKRAMS", -1,
                            ApheliosArsenal.MaxChakrams, src));
                }
                case "aphelios:1:deal":
                    if (hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.AddCapped(hero, "aphelios", "CHAKRAMS", 1,
                        ApheliosArsenal.MaxChakrams, src);
                case "aphelios:2:phase":
                {
                    if (EquipmentSystems.NearbyEnemyHeroes(hero, 3).Count == 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "aphelios", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    int chakrams = HeroAbilityCommon.Layers(hero, "aphelios", "CHAKRAMS");
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.AoE(hero, 3, 60f + 10f * chakrams, 0f, src),
                        HeroAbilityCommon.AddCapped(hero, "aphelios", "CHAKRAMS",
                            -(chakrams / 2), ApheliosArsenal.MaxChakrams, src));
                }
                case "aphelios:2:kill":
                case "aphelios:2:assist":
                    return HeroAbilityCommon.AddCapped(hero, "aphelios", "CHAKRAMS", 1,
                        ApheliosArsenal.MaxChakrams, src);

                // ---------- Camille ----------
                case "camille:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "camille", "Q_WINDOW") <= 0)
                        return HeroAbilityCommon.Add(hero, "camille", "Q_WINDOW", 1,
                            CamillePrecision.SecondKickWindowRounds, src);
                    // Second kick: 50% converted to true damage (indirect).
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "camille", "Q_WINDOW"),
                        HeroAbilityCommon.Damage(hero, hit.Other,
                            hit.Total * CamillePrecision.SecondKickTruePercent / 100f, 0f));
                }
                case "camille:1:move":
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src),
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.AttackBuffKey, 1, src));
                case "camille:1:phase":
                    return EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count > 0
                        ? HeroAbilityCommon.Shield(hero, hero, 40f)
                        : HeroAbilityCommon.Empty();
                case "camille:2:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "camille", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Add(target, "camille", "LOCKED", 1,
                            CamillePrecision.UltimatumRounds, src),
                        HeroAbilityCommon.Slow(target, src));
                }
                case "camille:2:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hit.Other, "camille", "LOCKED") <= 0)
                        return HeroAbilityCommon.Empty();
                    bool isolated = EquipmentSystems.HeroesAround(hit.Other, 2, 0).Count == 0;
                    float pct = (isolated ? CamillePrecision.IsolatedBonusPercent
                                          : CamillePrecision.LockedBonusPercent) / 100f;
                    return HeroAbilityCommon.Damage(hero, hit.Other, hit.Total * pct, 0f);
                }

                // ---------- Essa ----------
                case "essa:0:deal":
                {
                    if (hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.AddCapped(hero, "essa", "SIN",
                        hit.IsCrit ? 2 : 1, EssaSin.MaxSin, src);
                }
                case "essa:1:phase":
                {
                    if (EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count == 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "essa", EssaSin.FlurryCooldownRounds, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.AddCapped(hero, "essa", "SIN",
                            EssaSin.FlurrySinGain, EssaSin.MaxSin, src),
                        HeroAbilityCommon.AoE(hero, 2, 35f, 0f, src));
                }
                case "essa:2:phase":
                {
                    if (HeroAbilityCommon.Layers(hero, "essa", "ABSOLUTION") > 0)
                        return HeroAbilityCommon.Heal(hero, hero,
                            HeroAbilityCommon.MaxHp(hero) * EssaSin.AbsolutionSustainPercent / 100f);
                    if (HeroAbilityCommon.Layers(hero, "essa", "SIN") < EssaSin.MaxSin)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "essa", "SIN"),
                        HeroAbilityCommon.Add(hero, "essa", "ABSOLUTION", 1,
                            EssaSin.AbsolutionRounds + EssaSin.AbsolutionFightExtensionRounds, src),
                        HeroAbilityCommon.AoE(hero, 2, 50f, 0f, src));
                }
                case "essa:2:kill":
                case "essa:2:assist":
                    // Takedowns extend Absolution (refresh duration).
                    return HeroAbilityCommon.Layers(hero, "essa", "ABSOLUTION") > 0
                        ? HeroAbilityCommon.Add(hero, "essa", "ABSOLUTION", 0, 1f, src)
                        : HeroAbilityCommon.Empty();

                // ---------- Evelynn ----------
                case "evelynn:0:phase":
                {
                    bool inFight = false;
                    try { inFight = hero.GetProperty_IsInFight(); } catch (Exception) { }
                    return inFight ? HeroAbilityCommon.Empty()
                        : HeroAbilityCommon.Add(hero, "evelynn", "STEALTH", 1, 2f, src);
                }
                case "evelynn:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "evelynn", "STEALTH") <= 0)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "evelynn", "STEALTH"),
                        HeroAbilityCommon.Damage(hero, hit.Other, 0f, hit.Total * 0.25f));
                }
                case "evelynn:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "evelynn", 4f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Add(target, "evelynn", "ALLURE", 1,
                            EvelynnStealth.AllureChargeRounds, src));
                }
                case "evelynn:1:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hit.Other, "evelynn", "ALLURE") <= 0)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hit.Other, "evelynn", "ALLURE"),
                        HeroAbilityCommon.Slow(hit.Other, src, 2),
                        HeroAbilityCommon.Vuln(hit.Other, src));
                }
                case "evelynn:2:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.HpPct(hit.Other) * 100f > EvelynnStealth.ExecuteHpPercent)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Damage(hero, hit.Other, 0f,
                        hit.Total * EvelynnStealth.ExecuteBonusPercent / 100f);
                }
                case "evelynn:2:kill":
                case "evelynn:2:assist":
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src),
                        HeroAbilityCommon.Add(hero, "evelynn", "STEALTH", 1,
                            EvelynnStealth.RestealthRounds, src));

                // ---------- Jhin ----------
                case "jhin:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    int shot = HeroAbilityCommon.Layers(hero, "jhin", "SHOTS") + 1;
                    if (shot < JhinShotCycle.ShotsPerCycle)
                        return HeroAbilityCommon.AddCapped(hero, "jhin", "SHOTS", 1, 4, src);
                    float missing = 1f - HeroAbilityCommon.HpPct(hit.Other);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "jhin", "SHOTS"),
                        HeroAbilityCommon.Damage(hero, hit.Other,
                            hit.Total * JhinShotCycle.FourthShotMissingHpBonusPercent / 100f * missing
                            + 20f, 0f),
                        HeroAbilityCommon.Execute(hit.Other, 0.05f));
                }
                case "jhin:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "jhin", 3f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    var missions = new List<Mission> { cd };
                    float dmg = 25f;
                    foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(hero, 3))
                    {
                        missions.Add(HeroAbilityCommon.Damage(hero, enemy, dmg, 0f));
                        dmg *= 1.5f; // each bounce hits harder
                    }
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }
                case "jhin:2:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "jhin", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                    if (target == null) return cd;
                    float atk = HeroAbilityCommon.Attack(hero);
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, target, atk * 0.6f + 40f, 0f),
                        HeroAbilityCommon.Execute(target, 0.10f));
                }

                // ---------- Kai'Sa ----------
                case "kaisa:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    int stacks = HeroAbilityCommon.Layers(hit.Other, "kaisa", "PLASMA") + 1;
                    if (stacks < KaisaPlasma.MaxStacks)
                        return HeroAbilityCommon.AddCapped(hit.Other, "kaisa", "PLASMA", 1,
                            KaisaPlasma.MaxStacks, src);
                    float missing = 1f - HeroAbilityCommon.HpPct(hit.Other);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hit.Other, "kaisa", "PLASMA"),
                        HeroAbilityCommon.Damage(hero, hit.Other, 0f,
                            30f + HeroAbilityCommon.MaxHp(hit.Other) * 0.05f
                            + hit.Total * KaisaPlasma.RuptureMissingHpBonusPercent / 100f * missing));
                }
                case "kaisa:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "kaisa", 3f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                    if (target == null) return cd;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, target, 0f, 35f),
                        HeroAbilityCommon.AddCapped(target, "kaisa", "PLASMA",
                            KaisaPlasma.VoidSeekerStacks, KaisaPlasma.MaxStacks, src));
                }
                case "kaisa:2:kill":
                case "kaisa:2:assist":
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Shield(hero, hero, 50f),
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src));
                case "kaisa:2:phase":
                {
                    foreach (LogicEntity_Unit enemy in EquipmentSystems.TeamHeroes(hero, false))
                        if (HeroAbilityCommon.Layers(enemy, "kaisa", "PLASMA") >= 3)
                            return HeroAbilityCommon.Shield(hero, hero, 40f);
                    return HeroAbilityCommon.Empty();
                }

                default:
                    return HeroAbilityEffectsB.Dispatch(id, hero, hit, ctx);
            }
        }

        // Every-3rd-hit cadence counter riding the hero cooldown status
        // of a synthetic slug is avoided; use a hidden counter via the
        // CHARGES-adjacent weapon status pattern: store count in layers
        // of a dedicated mechanism status registered as cooldown of
        // "ahri" is taken, so count with speed buff layers is wrong.
        // Instead: deterministic 1-in-3 via damage total parity is also
        // wrong. Use static per-unit counter dictionary.
        private static readonly Dictionary<Guid, int> HitCounters =
            new Dictionary<Guid, int>();

        internal static bool EveryThird(LogicEntity_Unit hero, string slug, Guid src)
        {
            int n;
            HitCounters.TryGetValue(hero.Id, out n);
            n++;
            if (HitCounters.Count > 256) HitCounters.Clear();
            HitCounters[hero.Id] = n;
            return n % 3 == 0;
        }
    }
}

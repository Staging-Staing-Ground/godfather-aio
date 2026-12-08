using System;
using System.Collections.Generic;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
using GodfatherAio.Blocks.Traits;
using LogicFramework;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;

namespace GodfatherAio.Blocks.HeroAbilities
{
    /// <summary>Phase 7A effects, second half: Kayn, Kindred, Pyke,
    /// Qiyana, Shuangjin, Thresh, Viego, Yone, Zed. Same conventions as
    /// HeroAbilityEffects (passive cadence approximations, designed
    /// numbers, model constants where they exist).</summary>
    internal static class HeroAbilityEffectsB
    {
        internal static void WireAbility(string slug, int index,
            EffectorSettingObject fx, string id)
        {
            switch (slug)
            {
                case "kayn":
                    if (index == 0) { HeroAbilityEffects.Deal(fx, id); HeroAbilityEffects.Phase(fx, id); }
                    else if (index == 1) { HeroAbilityEffects.Deal(fx, id); HeroAbilityEffects.Phase(fx, id); }
                    else { HeroAbilityEffects.Move(fx, id); HeroAbilityEffects.Deal(fx, id); }
                    break;
                case "kindred":
                    if (index == 0) HeroAbilityEffects.KillAssist(fx, id);
                    else if (index == 1) HeroAbilityEffects.Deal(fx, id);
                    else { HeroAbilityEffects.Phase(fx, id); HeroAbilityEffects.BeforeDie(fx, id); }
                    break;
                case "pyke":
                    if (index == 0) HeroAbilityEffects.Deal(fx, id);
                    else if (index == 1) HeroAbilityEffects.Phase(fx, id);
                    else { HeroAbilityEffects.KillAssist(fx, id); HeroAbilityEffects.Deal(fx, id); }
                    break;
                case "qiyana":
                    if (index == 0) HeroAbilityEffects.Phase(fx, id);
                    else if (index == 1) HeroAbilityEffects.Deal(fx, id);
                    else HeroAbilityEffects.Phase(fx, id);
                    break;
                case "shuangjin":
                    if (index == 0) { HeroAbilityEffects.Take(fx, id); HeroAbilityEffects.Phase(fx, id); }
                    else HeroAbilityEffects.Phase(fx, id);
                    break;
                case "thresh":
                    if (index == 0) { HeroAbilityEffects.KillAssist(fx, id); HeroAbilityEffects.Phase(fx, id); }
                    else HeroAbilityEffects.Phase(fx, id);
                    break;
                case "viego":
                    if (index == 0) HeroAbilityEffects.KillAssist(fx, id);
                    else if (index == 1) HeroAbilityEffects.KillAssist(fx, id);
                    else HeroAbilityEffects.Phase(fx, id);
                    break;
                case "yone":
                    if (index == 0) HeroAbilityEffects.Deal(fx, id);
                    else if (index == 1)
                    {
                        HeroAbilityEffects.Phase(fx, id);
                        HeroAbilityEffects.Deal(fx, id);
                        HeroAbilityEffects.FightEnd(fx, id);
                    }
                    else HeroAbilityEffects.Phase(fx, id);
                    break;
                case "zed":
                    if (index == 0) { HeroAbilityEffects.Phase(fx, id); HeroAbilityEffects.Deal(fx, id); }
                    else if (index == 1) HeroAbilityEffects.Move(fx, id);
                    else
                    {
                        HeroAbilityEffects.Phase(fx, id);
                        HeroAbilityEffects.Deal(fx, id);
                        HeroAbilityEffects.FightEnd(fx, id);
                    }
                    break;
            }
        }

        internal static Mission Dispatch(string id, LogicEntity_Unit hero,
            HeroAbilityCommon.Hit hit, BehaviourOpInvokeContext ctx)
        {
            Guid src = hero.Id;
            Mission cd;
            switch (id)
            {
                // ---------- Kayn ----------
                case "kayn:0:deal":
                {
                    if (hit.Total <= 0f || hit.IsIndirect) return HeroAbilityCommon.Empty();
                    KaynForms state = DerivedCards.ReadKaynState(hero);
                    if (state.Form != KaynForm.Base) return HeroAbilityCommon.Empty();
                    // Attack damage = melee progress, other = ranged
                    // (target-role query is not in the official surface).
                    // 4 per damage event (model fight = 12).
                    bool melee = hit.IsAttack;
                    bool wasFavoured = state.FavouredUnlocked;
                    bool wasUnfavoured = wasFavoured &&
                        state.IsUnlocked(state.UnfavouredForm);
                    state.OnProgress(melee, KaynForms.MeleeProgressPerFight / 3);
                    var missions = new List<Mission>
                    {
                        HeroAbilityCommon.AddCapped(hero, "kayn",
                            melee ? "MELEE_PROGRESS" : "RANGED_PROGRESS",
                            KaynForms.MeleeProgressPerFight / 3,
                            KaynForms.ProgressCap, src),
                    };
                    if (!wasFavoured && state.FavouredUnlocked)
                    {
                        // Combined 100: lock favoured form, snapshot
                        // unfavoured baseline, grant favoured card.
                        // No auto-transform.
                        missions.Add(HeroAbilityCommon.Add(hero, "kayn", "FAVOURED",
                            state.FavouredForm == KaynForm.Rhaast ? 1 : 2, 0f, src));
                        if (state.UnfavouredBaselineProgress > 0)
                            missions.Add(HeroAbilityCommon.Add(hero, "kayn",
                                "UNFAVOURED_BASELINE",
                                state.UnfavouredBaselineProgress, 0f, src));
                        missions.Add(GrantKaynCard(hero, state.FavouredForm, true, src));
                    }
                    else if (wasFavoured && !wasUnfavoured &&
                             state.IsUnlocked(state.UnfavouredForm))
                    {
                        // +50 own-track path reached.
                        missions.Add(GrantKaynCard(hero, state.UnfavouredForm, false, src));
                    }
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }
                case "kayn:0:phase":
                {
                    KaynForms state = DerivedCards.ReadKaynState(hero);
                    if (state.Form != KaynForm.Base || !state.FavouredUnlocked)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "kayn", "UNFAVOURED_CARD") > 0)
                        return HeroAbilityCommon.Empty();
                    if (state.IsUnlocked(state.UnfavouredForm))
                        return GrantKaynCard(hero, state.UnfavouredForm, false, src);
                    // Wait path: 10 phase ticks after favoured unlock.
                    bool justUnlocked = state.TickRound();
                    Mission tick = HeroAbilityCommon.AddCapped(hero, "kayn",
                        "WAIT_ROUNDS", 1, KaynForms.UnfavouredWaitRounds, src);
                    return justUnlocked
                        ? HeroAbilityCommon.Seq(tick,
                            GrantKaynCard(hero, state.UnfavouredForm, false, src))
                        : tick;
                }
                case "kayn:1:deal":
                    if (hit.Total <= 0f || hit.IsIndirect) return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Layers(hero, "kayn", "RHAAST") > 0
                        ? HeroAbilityCommon.Heal(hero, hero,
                            hit.Total * KaynForms.RhaastSustainPercent / 100f)
                        : HeroAbilityCommon.Empty();
                case "kayn:1:phase":
                    return EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count > 0
                        ? HeroAbilityCommon.AoE(hero, 2, 30f, 0f, src)
                        : HeroAbilityCommon.Empty();
                case "kayn:2:move":
                    return HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey,
                        HeroAbilityCommon.Layers(hero, "kayn", "SHADOW") > 0 ? 2 : 1, src);
                case "kayn:2:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "kayn", "SHADOW") <= 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "kayn", 3f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, hit.Other,
                            hit.Total * KaynForms.ShadowBurstPercent / 100f, 0f));
                }

                // ---------- Kindred ----------
                case "kindred:0:kill":
                case "kindred:0:assist":
                    return HeroAbilityCommon.AddCapped(hero, "kindred", "MARKS", 1,
                        KindredMarks.MaxBonusPercent / KindredMarks.BonusPercentPerMark, src);
                case "kindred:1:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityEffects.EveryThird(hero, "kindred", src))
                        return HeroAbilityCommon.Empty();
                    // Dance of Arrows: three arrows, approximated as one
                    // bonus hit + speed.
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Damage(hero, hit.Other, 30f, 0f),
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src));
                }
                case "kindred:2:phase":
                {
                    LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(hero);
                    if (ally == null || HeroAbilityCommon.HpPct(ally) > 0.25f)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "kindred", 8f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    var missions = new List<Mission> { cd };
                    foreach (LogicEntity_Unit a in EquipmentSystems.TeamHeroes(hero, true))
                    {
                        missions.Add(HeroAbilityCommon.Add(a, "kindred", "RESPITE", 1,
                            KindredMarks.RespiteRounds, src));
                        missions.Add(HeroAbilityCommon.Shield(hero, a,
                            HeroAbilityCommon.MaxHp(a) * KindredMarks.RespiteHpFloorPercent / 100f));
                        missions.Add(HeroAbilityCommon.Heal(hero, a,
                            HeroAbilityCommon.MaxHp(a) * KindredMarks.RespiteHealPercent / 100f));
                    }
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }
                case "kindred:2:beforedie":
                {
                    if (HeroAbilityCommon.Layers(hero, "kindred", "RESPITE") <= 0)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "kindred", "RESPITE"),
                        HeroAbilityCommon.Revive(hero,
                            KindredMarks.RespiteHpFloorPercent / 100f));
                }

                // ---------- Pyke ----------
                case "pyke:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    // Penetration raises the line: flat designed +5%
                    // over base (penetration total is not readable).
                    float threshold = Math.Min(PykeExecute.MaxThresholdPercent,
                        PykeExecute.BaseThresholdPercent + 5) / 100f;
                    return HeroAbilityCommon.Execute(hit.Other, threshold);
                }
                case "pyke:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "pyke",
                            PykeExecute.HookCooldownRounds, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, target, 40f, 0f),
                        HeroAbilityCommon.Slow(target, src, 2),
                        HeroAbilityCommon.Vuln(target, src),
                        HeroAbilityCommon.Shield(hero, hero, 30f));
                }
                case "pyke:2:kill":
                case "pyke:2:assist":
                    // Shared spoils + chain window.
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Add(hero, "pyke", "CHAIN", 1, 3f, src),
                        TraitsCommon.Gold(hero, 50),
                        HeroAbilityCommon.Heal(hero, hero, HeroAbilityCommon.MaxHp(hero) * 0.10f));
                case "pyke:2:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "pyke", "CHAIN") <= 0)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Execute(hit.Other,
                        PykeExecute.BaseThresholdPercent / 100f);
                }

                // ---------- Qiyana ----------
                case "qiyana:0:phase":
                {
                    int cycle = HeroAbilityCommon.Layers(hero, "qiyana", "ELEMENT_CYCLE");
                    string[] parts = { "ENCHANT_RIVER", "ENCHANT_BRUSH", "ENCHANT_ROCK" };
                    var missions = new List<Mission>
                    {
                        HeroAbilityCommon.Add(hero, "qiyana", "ELEMENT_CYCLE",
                            ((cycle + 1) % 3) - cycle, 0f, src),
                    };
                    foreach (string part in parts)
                        missions.Add(HeroAbilityCommon.Clear(hero, "qiyana", part));
                    missions.Add(HeroAbilityCommon.Add(hero, "qiyana", parts[cycle % 3], 1, 0f, src));
                    return HeroAbilityCommon.Seq(missions.ToArray());
                }
                case "qiyana:1:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    if (HeroAbilityCommon.Layers(hero, "qiyana", "ENCHANT_RIVER") > 0)
                        return HeroAbilityCommon.Seq(
                            HeroAbilityCommon.Clear(hero, "qiyana", "ENCHANT_RIVER"),
                            HeroAbilityCommon.Slow(hit.Other, src, 3),
                            HeroAbilityCommon.Vuln(hit.Other, src));
                    if (HeroAbilityCommon.Layers(hero, "qiyana", "ENCHANT_BRUSH") > 0)
                        return HeroAbilityCommon.Seq(
                            HeroAbilityCommon.Clear(hero, "qiyana", "ENCHANT_BRUSH"),
                            HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 2, src),
                            HeroAbilityCommon.Shield(hero, hero, 40f));
                    if (HeroAbilityCommon.Layers(hero, "qiyana", "ENCHANT_ROCK") > 0)
                    {
                        Mission clear = HeroAbilityCommon.Clear(hero, "qiyana", "ENCHANT_ROCK");
                        return HeroAbilityCommon.HpPct(hit.Other) * 100f <= QiyanaElements.RockExecuteHpPercent
                            ? HeroAbilityCommon.Seq(clear,
                                HeroAbilityCommon.Damage(hero, hit.Other,
                                    hit.Total * QiyanaElements.RockExecuteBonusPercent / 100f, 0f))
                            : clear;
                    }
                    return HeroAbilityCommon.Empty();
                }
                case "qiyana:2:phase":
                {
                    if (EquipmentSystems.NearbyEnemyHeroes(hero, 3).Count == 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "qiyana", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.AoE(hero, 3, 70f, 0f, src, slow: true));
                }

                // ---------- Shuangjin ----------
                case "shuangjin:0:take":
                    return HeroAbilityCommon.AddCapped(hero, "shuangjin", "GROWTH", 1,
                        ShuangjinFrostEmber.MaxArmorGrowth, src);
                case "shuangjin:0:phase":
                    return HeroAbilityCommon.AddCapped(hero, "shuangjin", "GROWTH", 1,
                        ShuangjinFrostEmber.MaxArmorGrowth, src);
                case "shuangjin:1:phase":
                {
                    if (HeroAbilityCommon.Layers(hero, "shuangjin", "EMBER_FORM") > 0)
                        return HeroAbilityCommon.Empty(); // cannot guard while transformed
                    LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(hero) ?? hero;
                    float growth = HeroAbilityCommon.Layers(hero, "shuangjin", "GROWTH") /
                                   (float)ShuangjinFrostEmber.MaxArmorGrowth;
                    float pct = (ShuangjinFrostEmber.BaseShieldPercent +
                        (ShuangjinFrostEmber.MaxShieldPercent - ShuangjinFrostEmber.BaseShieldPercent)
                        * growth) / 100f;
                    return HeroAbilityCommon.Shield(hero, ally,
                        HeroAbilityCommon.MaxHp(ally) * pct);
                }
                case "shuangjin:2:phase":
                {
                    if (HeroAbilityCommon.Layers(hero, "shuangjin", "EMBER_FORM") > 0)
                        return HeroAbilityCommon.AoE(hero, 2, 25f, 25f, src);
                    if (EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count == 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "shuangjin",
                            ShuangjinFrostEmber.TransformRounds +
                            ShuangjinFrostEmber.TransformCooldownRounds, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Add(hero, "shuangjin", "EMBER_FORM", 1,
                            ShuangjinFrostEmber.TransformRounds, src),
                        HeroAbilityCommon.AoE(hero, 2, 40f, 40f, src));
                }

                // ---------- Thresh ----------
                case "thresh:0:kill":
                case "thresh:0:assist":
                    return HeroAbilityCommon.AddCapped(hero, "thresh", "SOULS", 1,
                        ThreshSouls.MaxSoulBonus, src);
                case "thresh:0:phase":
                    return HeroAbilityCommon.AddCapped(hero, "thresh", "SOULS", 1,
                        ThreshSouls.MaxSoulBonus, src);
                case "thresh:1:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "thresh",
                            ThreshSouls.HookCooldownRounds, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(hero) ?? hero;
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, target, 0f, 35f),
                        HeroAbilityCommon.Slow(target, src, 2),
                        HeroAbilityCommon.Shield(hero, ally, 40f));
                }
                case "thresh:2:phase":
                {
                    LogicEntity_Unit ally = EquipmentSystems.LowestHpAlly(hero);
                    if (ally == null || HeroAbilityCommon.HpPct(ally) > 0.60f)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "thresh",
                            ThreshSouls.LanternCooldownRounds, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Shield(hero, ally,
                            HeroAbilityCommon.MaxHp(ally) * ThreshSouls.LanternShieldPercent / 100f),
                        HeroAbilityCommon.Heal(hero, ally, 40f));
                }

                // ---------- Viego ----------
                case "viego:0:kill":
                case "viego:0:assist":
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.AddCapped(hero, "viego", "SOULS", 1,
                            ViegoSwords.MaxAttackBonusPercent / ViegoSwords.AttackBonusPerSoulPercent, src),
                        HeroAbilityCommon.Heal(hero, hero, HeroAbilityCommon.MaxHp(hero) * 0.08f),
                        TraitsCommon.Draw(hero, 1));
                case "viego:1:kill":
                case "viego:1:assist":
                {
                    int sword = HeroAbilityCommon.Layers(hero, "viego", "SWORD");
                    int next = (sword + 1) % ViegoSwords.SwordCount;
                    Mission flavour = next % 3 == 0
                        ? HeroAbilityCommon.Buff(hero, EquipmentSystems.AttackBuffKey, 1, src)
                        : next % 3 == 1
                            ? HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src)
                            : HeroAbilityCommon.Shield(hero, hero, 30f);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Add(hero, "viego", "SWORD", next - sword, 0f, src),
                        flavour);
                }
                case "viego:2:phase":
                {
                    if (!HeroAbilityCommon.TryCooldown(hero, "viego", 5f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                    if (target == null) return cd;
                    float missing = 1f - HeroAbilityCommon.HpPct(target);
                    // Heartbreaker never crits: indirect damage.
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Damage(hero, target,
                            60f + HeroAbilityCommon.Attack(hero) * 0.5f + 80f * missing, 0f));
                }

                // ---------- Yone ----------
                case "yone:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    int steel = HeroAbilityCommon.Layers(hero, "yone", "STEEL");
                    if (steel < YoneSteel.MaxSteelStacks)
                        return HeroAbilityCommon.AddCapped(hero, "yone", "STEEL", 1,
                            YoneSteel.MaxSteelStacks, src);
                    // Tornado engage: mixed damage (50% magical share).
                    float total = 50f + hit.Total * 0.3f;
                    float magical = total * YoneSteel.MagicalSharePercent / 100f;
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "yone", "STEEL"),
                        HeroAbilityCommon.AoE(hero, 2, total - magical, magical, src, slow: true));
                }
                case "yone:1:phase":
                {
                    if (HeroAbilityCommon.Layers(hero, "yone", "SPIRIT") > 0)
                        return HeroAbilityCommon.Empty();
                    // Settle a previous spirit record when the form has
                    // expired (expiry itself has no hook).
                    int recorded = HeroAbilityCommon.Layers(hero, "yone", "SPIRIT_RECORD");
                    if (recorded > 0)
                    {
                        LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                        return HeroAbilityCommon.Seq(
                            HeroAbilityCommon.Clear(hero, "yone", "SPIRIT_RECORD"),
                            target != null
                                ? HeroAbilityCommon.Damage(hero, target,
                                    recorded * 20f * YoneSteel.ReturnTrueDamagePercent / 100f, 0f)
                                : HeroAbilityCommon.Empty());
                    }
                    if (!HeroAbilityCommon.TryCooldown(hero, "yone", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.Add(hero, "yone", "SPIRIT", 1,
                            YoneSteel.SpiritRounds, src));
                }
                case "yone:1:deal":
                    if (hit.Total <= 0f || hit.IsIndirect) return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Layers(hero, "yone", "SPIRIT") > 0
                        ? HeroAbilityCommon.AddCapped(hero, "yone", "SPIRIT_RECORD",
                            Math.Max(1, (int)(hit.Total / 20f)), 100, src)
                        : HeroAbilityCommon.Empty();
                case "yone:1:fightend":
                {
                    int recorded = HeroAbilityCommon.Layers(hero, "yone", "SPIRIT_RECORD");
                    if (recorded <= 0) return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "yone", "SPIRIT_RECORD"),
                        HeroAbilityCommon.Clear(hero, "yone", "SPIRIT"),
                        target != null
                            ? HeroAbilityCommon.Damage(hero, target,
                                recorded * 20f * YoneSteel.ReturnTrueDamagePercent / 100f, 0f)
                            : HeroAbilityCommon.Empty());
                }
                case "yone:2:phase":
                {
                    if (EquipmentSystems.NearbyEnemyHeroes(hero, 3).Count == 0)
                        return HeroAbilityCommon.Empty();
                    if (!HeroAbilityCommon.TryCooldown(hero, "yone", 6f, src, out cd))
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Seq(cd,
                        HeroAbilityCommon.AoE(hero, 3, 35f, 35f, src, slow: true));
                }

                // ---------- Zed ----------
                case "zed:0:phase":
                    return HeroAbilityCommon.AddCapped(hero, "zed", "SHADOWS", 1,
                        ZedShadows.MaxShadows, src);
                case "zed:0:deal":
                {
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect || !hit.IsAttack)
                        return HeroAbilityCommon.Empty();
                    int shadows = HeroAbilityCommon.Layers(hero, "zed", "SHADOWS");
                    if (shadows <= 0) return HeroAbilityCommon.Empty();
                    if (!HeroAbilityEffects.EveryThird(hero, "zed", src))
                        return HeroAbilityCommon.Empty();
                    // Shadow mirror, cadence-gated (model percent kept).
                    return HeroAbilityCommon.Damage(hero, hit.Other,
                        hit.Total * ZedShadows.ShadowMirrorPercent / 100f * shadows / 2f, 0f);
                }
                case "zed:1:move":
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Buff(hero, EquipmentSystems.SpeedBuffKey, 1, src),
                        HeroAbilityCommon.Shield(hero, hero, 30f));
                case "zed:2:phase":
                {
                    // Detonate an expired mark first (no expiry hook).
                    int recorded = HeroAbilityCommon.Layers(hero, "zed", "MARK_RECORD");
                    LogicEntity_Unit marked = null;
                    foreach (LogicEntity_Unit enemy in EquipmentSystems.TeamHeroes(hero, false))
                        if (HeroAbilityCommon.Layers(enemy, "zed", "DEATH_MARK") > 0)
                            marked = enemy;
                    if (marked != null && recorded <= 0)
                        return HeroAbilityCommon.Empty(); // mark window still open
                    if (marked == null)
                    {
                        if (!HeroAbilityCommon.TryCooldown(hero, "zed", 5f, src, out cd))
                            return HeroAbilityCommon.Empty();
                        LogicEntity_Unit target = EquipmentSystems.HighestAttackEnemy(hero);
                        if (target == null) return cd;
                        return HeroAbilityCommon.Seq(cd,
                            HeroAbilityCommon.Add(target, "zed", "DEATH_MARK", 1,
                                ZedShadows.MarkRounds, src));
                    }
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "zed", "MARK_RECORD"),
                        HeroAbilityCommon.Clear(marked, "zed", "DEATH_MARK"),
                        HeroAbilityCommon.Damage(hero, marked,
                            recorded * 20f * ZedShadows.DetonatePercent / 100f, 0f));
                }
                case "zed:2:deal":
                    if (hit.Other == null || hit.Total <= 0f || hit.IsIndirect)
                        return HeroAbilityCommon.Empty();
                    return HeroAbilityCommon.Layers(hit.Other, "zed", "DEATH_MARK") > 0
                        ? HeroAbilityCommon.AddCapped(hero, "zed", "MARK_RECORD",
                            Math.Max(1, (int)(hit.Total / 20f)), 100, src)
                        : HeroAbilityCommon.Empty();
                case "zed:2:fightend":
                {
                    int recorded = HeroAbilityCommon.Layers(hero, "zed", "MARK_RECORD");
                    if (recorded <= 0) return HeroAbilityCommon.Empty();
                    LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                    return HeroAbilityCommon.Seq(
                        HeroAbilityCommon.Clear(hero, "zed", "MARK_RECORD"),
                        target != null
                            ? HeroAbilityCommon.Damage(hero, target,
                                recorded * 20f * ZedShadows.DetonatePercent / 100f, 0f)
                            : HeroAbilityCommon.Empty());
                }

                default:
                    return HeroAbilityCommon.Empty();
            }
        }

        /// <summary>Grant a Kayn form-choice card once (flag status
        /// prevents duplicates across events). Playing the card is
        /// what transforms Kayn; see DerivedCards.Play.</summary>
        private static Mission GrantKaynCard(LogicEntity_Unit hero,
            KaynForm form, bool favoured, Guid src)
        {
            // favoured is passed explicitly: at favoured-unlock time
            // the FAVOURED status mission has not executed yet, so
            // re-reading state here would misclassify the grant.
            string flag = favoured ? "FAVOURED_CARD" : "UNFAVOURED_CARD";
            if (HeroAbilityCommon.Layers(hero, "kayn", flag) > 0)
                return HeroAbilityCommon.Empty();
            string key = form == KaynForm.Rhaast
                ? DerivedCards.KaynRhaastKey : DerivedCards.KaynShadowKey;
            return HeroAbilityCommon.Seq(
                HeroAbilityCommon.Add(hero, "kayn", flag, 1, 0f, src),
                DerivedCards.Grant(hero, key));
        }
    }
}

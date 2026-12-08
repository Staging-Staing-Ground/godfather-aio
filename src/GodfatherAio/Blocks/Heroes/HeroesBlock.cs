using System;
using System.Collections.Generic;
using Mod;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Phase 3B/4A facade — heroes / role traits / career personalities /
    /// objectives framework. Standalone: parent wiring is two calls
    /// (OnModInit + OnSettingObjectLoaded) and no existing file changes.
    ///
    /// Implemented now: 18-hero registry with per-hero toggles (default
    /// ON) and disabled-hero pool exclusion, 30 role traits as inert
    /// registered stubs, 10 career personalities as data + settlement
    /// model (registration gated), Baron/dragon-soul/recon-lamp state
    /// model, and Janna as the first fieldable hero via template copy.
    /// Stubbed pending API confirmation: hero mechanics beyond Janna,
    /// trait effectors, personality pool registration, objective battle
    /// hooks, card-cost pipeline for Tailwind. See README.md in this
    /// folder for the full implemented-vs-stubbed list.
    /// No Harmony, network, process, reflection, or P/Invoke anywhere.
    /// </summary>
    internal static class HeroesBlock
    {
        public static void OnModInit(ModInitContext context)
        {
            HeroesOptions.Register(context);
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[GodfatherAIO][Heroes] Phase 3B registries valid: " +
                          HeroRegistry.All.Length + " heroes, " +
                          RoleTraitRegistry.All.Length + " role traits, " +
                          CareerPersonalities.All.Length + " personalities, " +
                          Objectives.Souls.Length + " dragon souls. Self-tests: " +
                          (RunSelfTests() ? "pass" : "FAIL") + ".");
            }
            else
            {
                foreach (string error in errors)
                    Debug.LogWarning("[GodfatherAIO][Heroes] Registry error: " + error);
            }
        }

        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null) return;
            try
            {
                RoleTraitRegistry.Register(context);
                CareerPersonalities.Register(context, force: false);
                JannaHero.Register(context);
                AhriHero.Register(context);
                PykeHero.Register(context);
                KindredHero.Register(context);
                JhinHero.Register(context);
                CamilleHero.Register(context);
                KaynHero.Register(context);
                ThreshHero.Register(context);
                ZedHero.Register(context);
                EvelynnHero.Register(context);
                AniviaHero.Register(context);
                QiyanaHero.Register(context);
                ViegoHero.Register(context);
                KaisaHero.Register(context);
                ApheliosHero.Register(context);
                YoneHero.Register(context);
                ShuangjinHero.Register(context);
                EssaHero.Register(context);
                // Pool exclusion last, so it sees the final toggle state
                // and the just-registered hero.
                HeroRegistry.ApplyPoolExclusion(context);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Heroes] Block registration failed: " + ex.Message);
            }
        }

        public static List<string> ValidateAll()
        {
            var errors = new List<string>();
            errors.AddRange(HeroRegistry.Validate());
            errors.AddRange(RoleTraitRegistry.Validate());
            errors.AddRange(CareerPersonalities.Validate());
            errors.AddRange(Objectives.Validate());
            return errors;
        }

        /// <summary>Pure-logic self-tests (no game state touched).</summary>
        public static bool RunSelfTests()
        {
            try
            {
                // Pool filter keeps vanilla + implemented AIO heroes,
                // drops unimplemented AIO heroes.
                List<string> filtered = HeroRegistry.FilterPoolKeys(
                    new[] { "HERO001", "AIO_HERO_AHRI", "AIO_HERO_JANNA", "AIO_HERO_ANIVIA",
                        "AIO_HERO_SHUANGJIN", "AIO_HERO_ESSA", "AIO_HERO_NOT_A_HERO" });
                if (!filtered.Contains("HERO001")) return false;
                if (!filtered.Contains("AIO_HERO_AHRI")) return false; // implemented
                if (!filtered.Contains("AIO_HERO_ANIVIA")) return false; // implemented
                if (!filtered.Contains("AIO_HERO_SHUANGJIN")) return false;
                if (!filtered.Contains("AIO_HERO_ESSA")) return false;
                if (filtered.Contains("AIO_HERO_NOT_A_HERO")) return false; // unknown

                // Tailwind discount + consume + rearm.
                var bond = new TailwindBond();
                Guid ally = Guid.NewGuid();
                bond.Bind(ally);
                if (bond.DiscountedCost(ally, 3) != 2) return false;
                if (bond.DiscountedCost(Guid.NewGuid(), 3) != 3) return false;
                if (!bond.Consume(ally)) return false;
                if (bond.DiscountedCost(ally, 3) != 3) return false;
                bond.Rearm();
                if (bond.DiscountedCost(ally, 0) != 0) return false;

                // Ahri charges: gain, cap, spend, charm window.
                var ahri = new AhriSpiritCharges();
                ahri.OnOrbHit(); ahri.OnOrbHit(); ahri.OnCharmHit(); ahri.OnOrbHit();
                if (ahri.Charges != AhriSpiritCharges.MaxCharges) return false;
                if (!ahri.CharmActive) return false;
                if (!ahri.TrySpendForPursuit()) return false;
                ahri.TickRound(); ahri.TickRound();
                if (ahri.CharmActive) return false;

                // Pyke execute line scales with penetration and caps.
                if (PykeExecute.ThresholdPercent(0) != 15) return false;
                if (PykeExecute.ThresholdPercent(100) != 35) return false;
                if (!PykeExecute.CanExecute(20, 20)) return false;
                if (PykeExecute.CanExecute(30, 0)) return false;
                var pyke = new PykeExecute();
                if (!pyke.TryHook() || pyke.TryHook()) return false;
                if (pyke.OnExecute() != 1) return false;

                // Kindred marks cap and Respite floor/heal.
                var kindred = new KindredMarks();
                for (int i = 0; i < 20; i++) kindred.OnMarkedPreyTaken();
                if (kindred.AttackBonusPercent != KindredMarks.MaxBonusPercent) return false;
                kindred.CastRespite();
                if (kindred.ClampHpPercent(1) != KindredMarks.RespiteHpFloorPercent) return false;
                if (kindred.TickRound() != 0) return false;
                if (kindred.TickRound() != KindredMarks.RespiteHealPercent) return false;

                // Jhin four-shot cycle and crit conversion.
                var jhin = new JhinShotCycle();
                if (jhin.Fire() || jhin.Fire() || jhin.Fire()) return false;
                if (!jhin.NextIsFourth || !jhin.Fire()) return false;
                if (!jhin.Reloading) return false;
                jhin.Reload();
                if (JhinShotCycle.CritToAttackBonusPercent(50, 200) != 100) return false;
                if (JhinShotCycle.FourthShotBonusPercent(0) != 25) return false;

                // Camille two-kick window and ultimatum bonus.
                var camille = new CamillePrecision();
                if (camille.TrySecondKick() != -1) return false;
                camille.OnFirstKick();
                if (camille.TrySecondKick() != CamillePrecision.SecondKickTruePercent)
                    return false;
                camille.CastUltimatum(targetIsolated: true);
                if (camille.DamageBonusPercent(true) != CamillePrecision.IsolatedBonusPercent)
                    return false;
                if (camille.DamageBonusPercent(false) != 0) return false;

                // Kayn: combined 100 locks favoured (higher track);
                // unfavoured needs +50 own progress or 10 ticks wait.
                var kayn = new KaynForms();
                if (kayn.TryChoose(KaynForm.Rhaast)) return false;
                for (int i = 0; i < 5; i++) kayn.OnFight(againstMelee: true);  // 60 melee
                for (int i = 0; i < 3; i++) kayn.OnFight(againstMelee: false); // 36 ranged, total 96
                if (kayn.FavouredUnlocked || kayn.CanChoose) return false;
                kayn.OnFight(againstMelee: false); // 48 ranged, total 108 -> favoured Rhaast, baseline 48
                if (kayn.FavouredForm != KaynForm.Rhaast) return false;
                if (kayn.UnfavouredBaselineProgress != 48) return false;
                if (!kayn.IsUnlocked(KaynForm.Rhaast)) return false;
                if (kayn.IsUnlocked(KaynForm.ShadowAssassin)) return false;
                if (kayn.TryChoose(KaynForm.ShadowAssassin)) return false;
                // +50 own-track path: 48 -> 98 ranged unlocks Shadow.
                for (int i = 0; i < 4; i++) kayn.OnFight(againstMelee: false); // 96, still short
                if (kayn.IsUnlocked(KaynForm.ShadowAssassin)) return false;
                kayn.OnFight(againstMelee: false); // 108 >= 98
                if (!kayn.IsUnlocked(KaynForm.ShadowAssassin)) return false;
                if (!kayn.TryChoose(KaynForm.ShadowAssassin)) return false;
                if (kayn.BurstPercent != KaynForms.ShadowBurstPercent) return false;
                if (kayn.TryChoose(KaynForm.Rhaast)) return false;
                // Wait path: 10 ticks after favoured unlock, no progress.
                var kaynWait = new KaynForms();
                for (int i = 0; i < 10; i++) kaynWait.OnFight(againstMelee: false);
                if (kaynWait.FavouredForm != KaynForm.ShadowAssassin) return false;
                if (kaynWait.TryChoose(KaynForm.Rhaast)) return false;
                for (int i = 0; i < 9; i++) // approved wait is 10 ticks
                    if (kaynWait.TickRound()) return false;
                if (kaynWait.IsUnlocked(KaynForm.Rhaast)) return false;
                if (!kaynWait.TickRound()) return false; // 10th tick unlocks
                if (!kaynWait.TryChoose(KaynForm.Rhaast)) return false;
                if (kaynWait.SustainPercent != KaynForms.RhaastSustainPercent) return false;
                // Tie at 100 favours Rhaast.
                var kaynTie = new KaynForms(50, 38, KaynForm.Base, 0, 0, KaynForm.Base);
                kaynTie.OnProgress(againstMelee: true, 0); // no-op guard
                kaynTie.OnFight(againstMelee: false); // 50/50, total 100
                if (kaynTie.UnfavouredBaselineProgress != 50) return false;
                if (kaynTie.FavouredForm != KaynForm.Rhaast) return false;

                // Thresh souls diminishing returns, hook/lantern cooldowns.
                var thresh = new ThreshSouls();
                thresh.OnSoulCollected(60);
                if (thresh.SoulDefenceBonus != ThreshSouls.MaxSoulBonus) return false;
                if (!thresh.TryHook() || thresh.TryHook()) return false;
                if (thresh.TryLantern() != ThreshSouls.LanternShieldPercent) return false;
                if (thresh.TryLantern() != -1) return false;

                // Zed shadows cap and mark record/detonate.
                var zed = new ZedShadows();
                if (!zed.TryPlaceShadow() || !zed.TryPlaceShadow()) return false;
                if (zed.TryPlaceShadow()) return false;
                zed.CastMark();
                zed.OnDamageDealt(100);
                if (zed.TryDetonate() != 30) return false;
                if (zed.TryDetonate() != -1) return false;

                // Evelynn stealth/reveal, allure charge, finisher bonus.
                var evelynn = new EvelynnStealth();
                if (!evelynn.Stealthed) return false;
                evelynn.OnRevealed(Objectives.ReconLampRevealRounds);
                if (evelynn.Stealthed) return false;
                evelynn.CastAllure();
                if (evelynn.AllureCharged) return false;
                evelynn.TickMapRound(); evelynn.TickMapRound();
                if (!evelynn.AllureCharged) return false;
                if (EvelynnStealth.FinisherBonusPercent(20) !=
                    EvelynnStealth.ExecuteBonusPercent) return false;
                if (EvelynnStealth.FinisherBonusPercent(80) != 0) return false;

                // Anivia egg: lethal -> egg -> revive; destroyed egg
                // starts cooldown; chilled bonus.
                var anivia = new AniviaRebirth();
                if (!anivia.OnLethalDamage() || !anivia.InEgg) return false;
                if (anivia.TickRound() != 0) return false;
                if (anivia.TickRound() != AniviaRebirth.ReviveHpPercent) return false;
                if (anivia.OnLethalDamage()) return false; // cooldown
                if (AniviaRebirth.FrostbiteBonusPercent(true) != 50) return false;
                if (AniviaRebirth.FrostbiteBonusPercent(false) != 0) return false;

                // Qiyana elements: rock execute, river root, brush
                // stealth, enchant spent on strike, ult lock ticks down.
                var qiyana = new QiyanaElements();
                qiyana.EnchantWith(QiyanaElement.Rock);
                if (qiyana.Strike(0) != 30 || qiyana.HasEnchant) return false;
                qiyana.EnchantWith(QiyanaElement.River);
                if (qiyana.RootRoundsOnStrike != 1) return false;
                qiyana.EnchantWith(QiyanaElement.Brush);
                if (qiyana.StealthRoundsOnStrike != 1) return false;
                qiyana.CastUltimate();
                qiyana.TickRound(); qiyana.TickRound();
                if (qiyana.TerrainLockRoundsLeft != 0) return false;

                // Viego souls cycle seven swords, refresh core strike,
                // cap attack bonus.
                var viego = new ViegoSwords();
                if (!viego.TryCoreStrike() || viego.TryCoreStrike()) return false;
                for (int i = 0; i < ViegoSwords.SwordCount; i++) viego.OnSoulClaimed();
                if (viego.SwordIndex != 0 || !viego.CoreStrikeReady) return false;
                for (int i = 0; i < 20; i++) viego.OnSoulClaimed();
                if (viego.AttackBonusPercent != ViegoSwords.MaxAttackBonusPercent)
                    return false;

                // Kai'Sa plasma stacks, Void Seeker double stack,
                // rupture scaling and reset.
                var kaisa = new KaisaPlasma();
                kaisa.OnVoidSeekerHit(); kaisa.OnHit(); kaisa.OnHit();
                if (kaisa.ReadyToRupture) return false;
                kaisa.OnHit();
                if (!kaisa.ReadyToRupture) return false;
                if (kaisa.Rupture(0) != 20 || kaisa.Stacks != 0) return false;
                if (kaisa.KillerInstinctShieldPercent() != 0) return false;

                // Aphelios pair ammo rotation and chakram stacking.
                var aphelios = new ApheliosArsenal();
                if (aphelios.Main != ApheliosWeapon.Calibrum) return false;
                bool rotated = false;
                for (int i = 0; i < ApheliosArsenal.PairAmmo; i++)
                    rotated = aphelios.Fire();
                if (!rotated || aphelios.Main != ApheliosWeapon.Severum) return false;
                if (aphelios.Ammo != ApheliosArsenal.PairAmmo) return false;
                aphelios.Swap(); aphelios.Swap();
                if (aphelios.Main != ApheliosWeapon.Severum) return false;

                // Yone steel stacks, tornado spend, spirit record and
                // true-damage settlement on return/expiry.
                var yone = new YoneSteel();
                yone.OnSteelHit();
                if (yone.TryTornadoEngage()) return false;
                yone.OnSteelHit();
                if (!yone.TryTornadoEngage() || yone.SteelStacks != 0) return false;
                yone.EnterSpirit();
                yone.RecordDamage(400);
                if (yone.ReturnFromSpirit() != 100) return false;
                yone.EnterSpirit();
                yone.RecordDamage(200);
                yone.TickRound(); yone.TickRound();
                if (yone.TickRound() != 50 || yone.InSpirit) return false;

                // Shuangjin armor growth feeds shield + transform burst;
                // ember expiry starts cooldown, shield off while ember.
                var shuangjin = new ShuangjinFrostEmber();
                if (shuangjin.ProtectionShieldPercent() !=
                    ShuangjinFrostEmber.BaseShieldPercent) return false;
                shuangjin.GainArmorGrowth(100);
                if (shuangjin.ArmorGrowth != ShuangjinFrostEmber.MaxArmorGrowth)
                    return false;
                if (shuangjin.ProtectionShieldPercent() !=
                    ShuangjinFrostEmber.MaxShieldPercent) return false;
                if (!shuangjin.TryTransform() || shuangjin.TryTransform())
                    return false;
                if (shuangjin.ProtectionShieldPercent() != 0) return false;
                if (shuangjin.BurstBonusPercent() !=
                    ShuangjinFrostEmber.MaxBurstPercent) return false;
                shuangjin.TickRound(); shuangjin.TickRound(); shuangjin.TickRound();
                if (shuangjin.InEmberForm || shuangjin.TryTransform()) return false;
                for (int i = 0; i < ShuangjinFrostEmber.TransformCooldownRounds; i++)
                    shuangjin.TickRound();
                if (!shuangjin.TryTransform()) return false;

                // Essa Sin stacks (crit bonus), flurry cooldown,
                // Absolution spend/extension and takedown extension cap.
                var essa = new EssaSin();
                if (essa.TryAbsolution() != -1) return false;
                essa.OnBladeStrike(critical: true);
                if (essa.Sin != 2) return false;
                if (essa.TryFlurry() != EssaSin.FlurrySinGain) return false;
                if (essa.TryFlurry() != -1) return false;
                for (int i = 0; i < 7; i++) essa.OnBladeStrike(critical: false);
                if (!essa.AbsolutionReady || essa.Sin != EssaSin.MaxSin)
                    return false;
                if (essa.TryAbsolution() !=
                    EssaSin.AbsolutionFightExtensionRounds) return false;
                if (essa.Sin != 0 || essa.DamageBonusPercent() !=
                    EssaSin.AbsolutionDamagePercent) return false;
                if (!essa.OnTakedown()) return false;
                essa.TickRound(); essa.TickRound(); essa.TickRound();
                if (!essa.InAbsolution) return false; // extended by takedown
                essa.TickRound();
                if (essa.InAbsolution || essa.OnTakedown()) return false;
                if (essa.TryFlurry() < 0) return false; // cooldown elapsed

                // Objectives: soul unlock, Baron duration, recon cadence.
                var state = new ObjectiveMatchState(42) { EvelynnInMatch = true };
                state.OnDragonWin();
                if (state.SoulUnlocked) return false;
                state.OnDragonWin();
                if (!state.SoulUnlocked) return false;
                state.OnBaronWin();
                if (!state.BaronPowerActive) return false;
                bool lamp = false;
                for (int i = 0; i < Objectives.ReconLampEveryMapRounds; i++)
                    lamp = state.TickMapRound();
                if (!lamp) return false;
                if (state.BaronPowerActive) return false; // 15 rounds elapsed
                state.OnReconLampHit();
                if (state.EvelynnRevealedRoundsLeft != Objectives.ReconLampRevealRounds)
                    return false;

                // Personality settlement caps and respects records.
                var records = new CareerRecordState();
                CareerPersonalityEntry enabler = CareerPersonalities.All[8];
                if (records.SettleBonus(enabler) != 0) return false;
                records.Add(CareerRecordMetric.Assists, 10000);
                if (records.SettleBonus(enabler) != enabler.Cap) return false;

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Heroes] Self-tests threw: " + ex.Message);
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.BattleSystem.CardAI;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Heroes;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;
using Utility.GameSystem.StatusSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.Equipment
{
    /// <summary>
    /// Derived cards granted by equipment systems: the move-speed roam card,
    /// the four support-item actives, and nine Hero-only item actives
    /// (Phase 4B; covers are placeholder Texture/cards/<slug>.png paths). Registered as ordinary
    /// BattleCardSettingObjects through the official setting API and
    /// granted into hand with DoAddNewCardSetHero (the same grant path the
    /// Anti-AI block uses for the base-game think-tank card).
    ///
    /// TODO(verify in-game): whether a no-target Strategy card with an
    /// OnConfirmEffect effector mission is directly playable, whether
    /// OnConfirmEffect (vs OnEffect_Start) is the right trigger, and
    /// whether the AI will play these (battleCardAIType=Special).
    /// Every handler is exception-guarded and degrades to a no-op.
    /// Numbers are designed defaults for this batch (original wording in
    /// Localization Card.json); the roam card does not yet implement the
    /// "return to leftmost hand slot at round end" behaviour.
    /// </summary>
    internal static class DerivedCards
    {
        public const string SpeedBonusKey = "CARD_AIO_SPEED_BONUS";
        public const string KnightsVowKey = "CARD_AIO_KNIGHTS_VOW";
        public const string LocketKey = "CARD_AIO_LOCKET";
        public const string RedemptionKey = "CARD_AIO_REDEMPTION";
        public const string ShurelyasKey = "CARD_AIO_SHURELYAS";
        // Phase 4B Hero-only item actives.
        public const string GaleforceKey = "CARD_AIO_GALEFORCE";
        public const string EverfrostKey = "CARD_AIO_EVERFROST";
        public const string ZhonyasKey = "CARD_AIO_ZHONYAS";
        public const string ProwlersKey = "CARD_AIO_PROWLERS";
        public const string MikaelsKey = "CARD_AIO_MIKAELS";
        public const string GargoyleKey = "CARD_AIO_GARGOYLE";
        public const string StridebreakerKey = "CARD_AIO_STRIDEBREAKER";
        public const string HextechSweeperKey = "CARD_AIO_HEXTECH_SWEEPER";
        public const string DeathfireKey = "CARD_AIO_DEATHFIRE";
        // Kayn form-choice cards (approved design): granted into hand
        // when a form unlocks; playing one transforms Kayn. Favoured
        // form at combined 100 progress, unfavoured after +50 own-track
        // progress or 10 phase ticks (KaynForms constants).
        public const string KaynRhaastKey = "CARD_AIO_KAYN_RHAAST";
        public const string KaynShadowKey = "CARD_AIO_KAYN_SHADOW";

        private struct CardDef
        {
            public string Key; public string NameZh; public string Cover;
            public int Cost; public int Index;
        }

        private static readonly CardDef[] Defs = new[]
        {
            new CardDef { Key = SpeedBonusKey, NameZh = "疾行", Cover = "speed_bonus", Cost = 0, Index = 1 },
            new CardDef { Key = KnightsVowKey, NameZh = "骑士守护", Cover = "make_sacrifices", Cost = 1, Index = 2 },
            new CardDef { Key = LocketKey, NameZh = "烈阳护盾", Cover = "devout", Cost = 1, Index = 3 },
            new CardDef { Key = RedemptionKey, NameZh = "救赎之光", Cover = "interfere", Cost = 1, Index = 4 },
            new CardDef { Key = ShurelyasKey, NameZh = "战歌疾行", Cover = "inspiring_speech", Cost = 1, Index = 5 },
            new CardDef { Key = GaleforceKey, NameZh = "狂风突进", Cover = "galeforce", Cost = 1, Index = 6 },
            new CardDef { Key = EverfrostKey, NameZh = "永霜", Cover = "everfrost", Cost = 1, Index = 7 },
            new CardDef { Key = ZhonyasKey, NameZh = "凝滞", Cover = "zhonyas_hourglass", Cost = 1, Index = 8 },
            new CardDef { Key = ProwlersKey, NameZh = "暗行突袭", Cover = "prowlers_claw", Cost = 1, Index = 9 },
            new CardDef { Key = MikaelsKey, NameZh = "米凯尔净化", Cover = "mikaels_crucible", Cost = 1, Index = 10 },
            new CardDef { Key = GargoyleKey, NameZh = "石像鬼壁垒", Cover = "gargoyle_stoneplate", Cost = 1, Index = 11 },
            new CardDef { Key = StridebreakerKey, NameZh = "挺进横扫", Cover = "stridebreaker", Cost = 1, Index = 12 },
            new CardDef { Key = HextechSweeperKey, NameZh = "海克斯清扫", Cover = "hextech_sweeper", Cost = 1, Index = 13 },
            new CardDef { Key = DeathfireKey, NameZh = "冥火爆发", Cover = "deathfire_grasp", Cost = 1, Index = 14 },
            new CardDef { Key = KaynRhaastKey, NameZh = "暗裔", Cover = "hero_kayn_r", Cost = 0, Index = 15 },
            new CardDef { Key = KaynShadowKey, NameZh = "影流", Cover = "hero_kayn_e", Cost = 0, Index = 16 },
        };

        public static void Register(SettingObjectLoadedContext context)
        {
            foreach (CardDef def in Defs) RegisterDef(context, def);
        }

        /// <summary>Register only the Kayn choice cards (idempotent).
        /// HeroAbilitiesBlock calls this so Kayn's form choice works
        /// even when the Equipment block toggle is off; when Equipment
        /// already registered them this is a no-op.</summary>
        public static void RegisterKaynChoiceCards(SettingObjectLoadedContext context)
        {
            foreach (CardDef def in Defs)
            {
                if (def.Key != KaynRhaastKey && def.Key != KaynShadowKey) continue;
                try
                {
                    if (context.GetObject<BattleCardSettingObject>(def.Key) != null)
                        continue;
                }
                catch (Exception) { }
                RegisterDef(context, def);
            }
        }

        private static void RegisterDef(SettingObjectLoadedContext context, CardDef def)
        {
                try
                {
                    var obj = new BattleCardSettingObject
                    {
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-0000000003" + def.Index.ToString("00")),
                        cardName = def.NameZh,
                        cardCoverUrl = "Texture/cards/" + def.Cover + ".png",
                        battleCardType = BattleCardTypes.Strategy,
                        battleCardTargetSelectType = BattleCardTargetSelectTypes.Normal,
                        battleCardAIType = CardAICardTypes.Special,
                        cardRangeColorType = BattleCardRangeColorTypes.Blue,
                    };
                    obj.name = def.Key;
                    obj.ShowName = def.Key;
                    obj.excelTable.Add(LogicEntity_BattleCard.PropertyOpIds.Cost, Value.New(def.Cost));
                    string key = def.Key;
                    obj.effector.AddBehaviourMission(
                        LogicEntity_BattleCard.BehaviourOpIds.OnConfirmEffect,
                        ctx => Play(key, ctx));
                    context.AddObject(obj);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Equipment] Derived card " + def.Key +
                                     " registration failed: " + ex.Message);
                }
        }

        /// <summary>Grant one copy of a derived card into the hero's hand.</summary>
        public static Mission Grant(LogicEntity_Unit hero, string cardKey)
        {
            try
            {
                if (hero == null) return EquipmentSystems.Empty();
                LogicEntity_BattleTeam team = hero.GetProperty_Team();
                BattleCardSetting setting = SettingCenter.GetSetting<BattleCardSetting>(cardKey);
                if (team == null || setting == null)
                {
                    Debug.LogWarning("[GodfatherAIO][Equipment] Derived card grant skipped, missing team/setting: " + cardKey);
                    return EquipmentSystems.Empty();
                }
                return team.GetBehaviour_DoAddNewCardSetHero(
                    setting, hero, BattleCardStates.Hand, CardLocationTypes.Random,
                    1, false, 0, default(Value), default(Value)) ?? EquipmentSystems.Empty();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Derived card grant " + cardKey +
                                 " failed: " + ex.Message);
                return EquipmentSystems.Empty();
            }
        }

        private static Mission Play(string key, BehaviourOpInvokeContext ctx)
        {
            try
            {
                var card = ctx?.InvokerEntity as LogicEntity_BattleCard;
                LogicEntity_Unit hero = card?.GetProperty_CardHero();
                if (hero == null) return EquipmentSystems.Empty();
                int level = Math.Max(1, hero.GetProperty_HeroLevel());
                var missions = new List<Mission>();

                switch (key)
                {
                    case SpeedBonusKey:
                        // Roam: move the hero one cell forward. Direction
                        // choice via card targeting is not wired yet.
                        missions.Add(hero.GetBehaviour_DoBattleOrderMoveForward(1)
                                     ?? EquipmentSystems.Empty());
                        break;

                    case KnightsVowKey:
                    {
                        LogicEntity_Unit ally = LowestHpAllyHero(hero) ?? hero;
                        float amount = 300f + 20f * level;
                        missions.Add(ally.GetBehaviour_DoBattleShieldAddValue(amount, hero, true)
                                     ?? EquipmentSystems.Empty());
                        missions.Add(ally.GetBehaviour_DoBattleHealValue(amount * 0.5f, true, hero)
                                     ?? EquipmentSystems.Empty());
                        break;
                    }

                    case LocketKey:
                        foreach (LogicEntity_Unit ally in AllyHeroes(hero))
                        {
                            missions.Add(ally.GetBehaviour_DoBattleShieldAddValue(
                                200f + 15f * level, hero, true) ?? EquipmentSystems.Empty());
                        }
                        break;

                    case RedemptionKey:
                        foreach (LogicEntity_Unit ally in AllyHeroes(hero))
                        {
                            missions.Add(ally.GetBehaviour_DoBattleHealValue(
                                250f + 20f * level, true, hero) ?? EquipmentSystems.Empty());
                        }
                        if (EquipmentSystems.TryEnterHandler())
                        {
                            try
                            {
                                foreach (LogicEntity_Unit enemy in EnemyHeroes(hero))
                                {
                                    float dmg = enemy.GetProperty_MaxHp() * 0.10f;
                                    missions.Add(hero.GetBehaviour_DoBattleDealDamageFixed(
                                        enemy, dmg, false, false, true, false, 0f,
                                        false, false, false, false, false)
                                        ?? EquipmentSystems.Empty());
                                }
                            }
                            finally { EquipmentSystems.ExitHandler(); }
                        }
                        break;

                    case ShurelyasKey:
                        foreach (LogicEntity_Unit ally in AllyHeroes(hero))
                        {
                            missions.Add(EquipmentSystems.AddStatus(
                                ally, EquipmentSystems.MoveSpeedKey, 10, 0f, hero.Id));
                        }
                        LogicEntity_BattleTeam team = hero.GetProperty_Team();
                        if (team != null)
                            missions.Add(team.GetBehaviour_DoDrawCardsStandard(1)
                                         ?? EquipmentSystems.Empty());
                        break;

                    case GaleforceKey:
                    case ProwlersKey:
                    {
                        missions.Add(hero.GetBehaviour_DoBattleOrderMoveForward(1)
                                     ?? EquipmentSystems.Empty());
                        LogicEntity_Unit target = NearestEnemyHero(hero);
                        if (target != null)
                        {
                            float dmg = key == GaleforceKey
                                ? 100f + hero.GetProperty_Attack() * 0.50f
                                : 120f + hero.GetProperty_Attack() * 0.60f;
                            missions.Add(Damage(hero, target, dmg, 0f));
                            if (key == ProwlersKey)
                                missions.Add(EquipmentSystems.AddStatus(
                                    target, EquipmentSystems.SlowKey, 1, 2f, hero.Id));
                        }
                        break;
                    }

                    case EverfrostKey:
                        foreach (LogicEntity_Unit enemy in EnemyHeroes(hero))
                        {
                            missions.Add(Damage(hero, enemy, 0f, 80f + hero.GetProperty_Attack() * 0.40f));
                            missions.Add(EquipmentSystems.AddStatus(
                                enemy, EquipmentSystems.SlowKey, 1, 2f, hero.Id));
                        }
                        break;

                    case ZhonyasKey:
                        // Stasis approximation: cleanse + large shield + armor.
                        missions.Add(EquipmentSystems.Dispel(hero, StatusTypes.Negative));
                        missions.Add(hero.GetBehaviour_DoBattleShieldAddValue(
                            300f + hero.GetProperty_MaxHp() * 0.20f, hero, true)
                            ?? EquipmentSystems.Empty());
                        missions.Add(EquipmentSystems.AddStatus(
                            hero, EquipmentSystems.ArmorBuffKey, 3, 2f, hero.Id));
                        break;

                    case MikaelsKey:
                    {
                        LogicEntity_Unit ally = LowestHpAllyHero(hero) ?? hero;
                        missions.Add(EquipmentSystems.Dispel(ally, StatusTypes.Negative));
                        missions.Add(ally.GetBehaviour_DoBattleHealValue(
                            250f + 20f * level, true, hero) ?? EquipmentSystems.Empty());
                        break;
                    }

                    case GargoyleKey:
                    {
                        int nearby = EquipmentSystems.NearbyEnemyHeroes(hero, 2).Count;
                        missions.Add(hero.GetBehaviour_DoBattleShieldAddValue(
                            150f + 75f * nearby, hero, true) ?? EquipmentSystems.Empty());
                        missions.Add(EquipmentSystems.AddStatus(
                            hero, EquipmentSystems.ArmorBuffKey, 2, 2f, hero.Id));
                        missions.Add(EquipmentSystems.AddStatus(
                            hero, EquipmentSystems.ResistanceBuffKey, 2, 2f, hero.Id));
                        break;
                    }

                    case StridebreakerKey:
                        foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(hero, 2))
                        {
                            missions.Add(Damage(hero, enemy, 80f + hero.GetProperty_Attack() * 0.40f, 0f));
                            missions.Add(EquipmentSystems.AddStatus(
                                enemy, EquipmentSystems.SlowKey, 1, 2f, hero.Id));
                        }
                        missions.Add(EquipmentSystems.ChargeTick(hero, hero.Id, 0, 0, 10));
                        break;

                    case HextechSweeperKey:
                        foreach (LogicEntity_Unit enemy in EnemyHeroes(hero))
                        {
                            missions.Add(EquipmentSystems.Dispel(enemy, StatusTypes.Positive));
                            missions.Add(Damage(hero, enemy, 0f, 60f + hero.GetProperty_Attack() * 0.30f));
                            missions.Add(EquipmentSystems.AddStatus(
                                enemy, EquipmentSystems.SlowKey, 1, 2f, hero.Id));
                        }
                        break;

                    case KaynRhaastKey:
                    case KaynShadowKey:
                    {
                        // Form choice: validate against carrier-status
                        // state so a locked/unfavoured form can never
                        // transform early, and a second choice card is
                        // inert after transforming. The other card
                        // staying in hand is a known unknown (no card
                        // removal API confirmed); playing it no-ops.
                        KaynForm want = key == KaynRhaastKey
                            ? KaynForm.Rhaast : KaynForm.ShadowAssassin;
                        KaynForms state = ReadKaynState(hero);
                        if (!state.TryChoose(want))
                        {
                            Debug.Log("[GodfatherAIO][Kayn] Choice card " + key +
                                      " ignored (locked or form already chosen).");
                            break;
                        }
                        missions.Add(EquipmentSystems.AddStatus(hero,
                            want == KaynForm.Rhaast
                                ? KaynForms.RhaastFormKey
                                : KaynForms.ShadowFormKey,
                            1, 0f, hero.Id));
                        if (want == KaynForm.Rhaast)
                            missions.Add(hero.GetBehaviour_DoBattleHealValue(
                                hero.GetProperty_MaxHp() * 0.20f, true, hero)
                                ?? EquipmentSystems.Empty());
                        else
                            missions.Add(EquipmentSystems.AddStatus(hero,
                                EquipmentSystems.AttackBuffKey, 2, 2f, hero.Id));
                        break;
                    }

                    case DeathfireKey:
                    {
                        LogicEntity_Unit target = EquipmentSystems.LowestHpEnemy(hero);
                        if (target != null)
                        {
                            missions.Add(Damage(hero, target, 0f, 150f + hero.GetProperty_Attack() * 0.70f));
                            missions.Add(EquipmentSystems.AddStatus(
                                target, EquipmentSystems.VulnerabilityKey, 2, 3f, hero.Id));
                        }
                        break;
                    }

                }

                return missions.Count == 0
                    ? EquipmentSystems.Empty()
                    : Missions.Composite.Sequential(missions.ToArray());
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Equipment] Derived card play " + key +
                                 " failed: " + ex.Message);
                return EquipmentSystems.Empty();
            }
        }


        /// <summary>Rebuild Kayn form state from carrier statuses
        /// (written by HeroAbilityEffectsB; keys in KaynForms).</summary>
        internal static KaynForms ReadKaynState(LogicEntity_Unit hero)
        {
            int favoured = EquipmentSystems.StatusLayer(hero, KaynForms.FavouredKey);
            KaynForm form = EquipmentSystems.StatusLayer(hero, KaynForms.RhaastFormKey) > 0
                ? KaynForm.Rhaast
                : EquipmentSystems.StatusLayer(hero, KaynForms.ShadowFormKey) > 0
                    ? KaynForm.ShadowAssassin : KaynForm.Base;
            return new KaynForms(
                EquipmentSystems.StatusLayer(hero, KaynForms.MeleeProgressKey),
                EquipmentSystems.StatusLayer(hero, KaynForms.RangedProgressKey),
                favoured == 1 ? KaynForm.Rhaast
                    : favoured == 2 ? KaynForm.ShadowAssassin : KaynForm.Base,
                EquipmentSystems.StatusLayer(hero, KaynForms.UnfavouredBaselineKey),
                EquipmentSystems.StatusLayer(hero, KaynForms.WaitRoundsKey),
                form);
        }

        private static Mission Damage(LogicEntity_Unit hero, LogicEntity_Unit victim, float physical, float magical)
        {
            try
            {
                return hero.GetBehaviour_DoBattleDealDamageComplex(
                    victim, Math.Max(0f, physical), Math.Max(0f, magical),
                    false, false, true, false, 0f, false, false) ?? EquipmentSystems.Empty();
            }
            catch (Exception) { return EquipmentSystems.Empty(); }
        }

        private static LogicEntity_Unit NearestEnemyHero(LogicEntity_Unit hero)
        {
            var nearby = EquipmentSystems.NearbyEnemyHeroes(hero, 3);
            if (nearby.Count > 0) return nearby[0];
            return EquipmentSystems.LowestHpEnemy(hero);
        }

        private static List<LogicEntity_Unit> AllyHeroes(LogicEntity_Unit hero)
        {
            return HeroesOfTeam(hero, sameTeam: true);
        }

        private static List<LogicEntity_Unit> EnemyHeroes(LogicEntity_Unit hero)
        {
            return HeroesOfTeam(hero, sameTeam: false);
        }

        private static List<LogicEntity_Unit> HeroesOfTeam(LogicEntity_Unit hero, bool sameTeam)
        {
            var result = new List<LogicEntity_Unit>();
            try
            {
                LogicEntity_Battle battle = hero.GetProperty_Battle();
                LogicEntity_BattleTeam team = hero.GetProperty_Team();
                if (battle == null || team == null) return result;
                var values = new List<Value>();
                battle.GetProperty_UnitHeroAliveAll(values);
                foreach (Value v in values)
                {
                    LogicEntity_Unit unit = v.AsObj<LogicEntity_Unit>();
                    if (unit == null) continue;
                    LogicEntity_BattleTeam unitTeam = unit.GetProperty_Team();
                    bool same = unitTeam != null && unitTeam.Id == team.Id;
                    if (same == sameTeam) result.Add(unit);
                }
            }
            catch (Exception) { }
            return result;
        }

        private static LogicEntity_Unit LowestHpAllyHero(LogicEntity_Unit hero)
        {
            LogicEntity_Unit best = null;
            float bestPct = float.MaxValue;
            foreach (LogicEntity_Unit ally in AllyHeroes(hero))
            {
                try
                {
                    int max = ally.GetProperty_MaxHp();
                    if (max <= 0) continue;
                    float pct = (float)ally.GetProperty_Hp() / max;
                    if (pct < bestPct) { bestPct = pct; best = ally; }
                }
                catch (Exception) { }
            }
            return best;
        }
    }
}

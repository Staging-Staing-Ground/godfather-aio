using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using GameMain.BattleSystem;
using GameMain.BattleSystem.CardAI;
using GameMain.UnitSystem;
using GodfatherAio.Blocks.Equipment;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.GameSystem.StatusSystem;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks.HeroCards
{
    /// <summary>
    /// Phase 5D+6B — hero skill cards + mastery trees for the 16 fieldable
    /// heroes (Janna/Ahri/Pyke/Kindred/Jhin + Camille/Kayn/Thresh/Zed/
    /// Evelynn/Anivia/Qiyana/Viego/Kai'Sa/Aphelios/Yone), replacing the template
    /// cardsRef/masteryTreeRef placeholders HeroBuilder copies.
    ///
    /// API findings (ILSpy on game assemblies only):
    /// - HeroCardTupleSettingObject { List&lt;BattleCardDecoratorSettingObject&gt;
    ///   cards }; a decorator is { cardRef, spawnInStart, heroLevel,
    ///   targetState }. UnitSettingObject.cardsRef is the list of tuple
    ///   variants; RuleComponent.GetHeroCardTuple picks the active one.
    /// - Deck entry (BattleTeam.Cards.Co_Init): spawnInStart decorators
    ///   enter the deck at battle start, duplicates count as copies;
    ///   mastery CardAdjust then adds/removes copies by card setting.
    ///   Non-spawn decorators are added (Co_AddNewCard, targetState,
    ///   DrawPile = random position, otherwise top) when the hero's
    ///   show level reaches decorator.heroLevel exactly (Unit level-up).
    /// - HeroMasteryTreeSettingObject { levelItems: dict level ->
    ///   List&lt;HeroMasteryUnitItemSettingObject&gt; }; an item is
    ///   { cardAdjustRef, valueTable, effector, statGainGold/Level tables }.
    ///   UnitSetting.GetMasteryItems(level) indexes levelItems[level]
    ///   directly, so only levels present in the tree may be queried —
    ///   we populate exactly M3/M5/M7 (design tiers), two branches each
    ///   (GetBranchIndex supports multi-item levels). Mastery display
    ///   text comes from Localization block "MasteryItem" (Name /
    ///   Description / Type) keyed by item key; card text from "Card".
    ///
    /// Standalone wiring (parent, after HeroesBlock so the AIO units
    /// exist): HeroCardsBlock.OnSettingObjectLoaded(context). It
    /// registers cards/tuples/mastery items/trees, then rewrites
    /// cardsRef + masteryTreeRef on the already-registered AIO hero
    /// UnitSettingObjects. If no AIO unit is found it logs and leaves
    /// everything registered but unattached (template placeholders stay).
    /// No script/build changes were made by this phase.
    ///
    /// Card effects are automatic-target Strategy-style missions on
    /// OnConfirmEffect (same pattern as Equipment DerivedCards; TODO
    /// verify in-game that Hero-type no-target cards are playable and
    /// AI-played). Slow/vulnerability/move-speed use Equipment statuses
    /// and no-op if the Equipment block is disabled. All numbers are
    /// designed defaults for Li to veto. No Harmony, network, process,
    /// reflection, or P/Invoke.
    /// </summary>
    internal static class HeroCardsBlock
    {
        public static int OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null) return 0;
            int applied = 0;
            try
            {
                foreach (HeroCardDef def in HeroCardDefs.Cards)
                    TryAdd(context, BuildCard(def), def.Key);

                for (int h = 0; h < HeroCardDefs.HeroSlugs.Length; h++)
                {
                    string slug = HeroCardDefs.HeroSlugs[h];
                    for (int v = 0; v < 2; v++)
                        TryAdd(context, BuildTuple(slug, h, v),
                               HeroCardDefs.TupleKey(slug, v));
                    TryAdd(context, BuildMasteryTree(slug, h),
                           HeroCardDefs.MasteryTreeKey(slug));
                }
                // Mastery items are embedded in their tree's levelItems
                // (HeroMasteryTreeSetting resolves them via GetSettings()
                // on the embedded objects), so they are not registered
                // separately — that would duplicate their IDs.

                applied = ApplyToUnits(context);
                Debug.Log("[GodfatherAIO][HeroCards] Registered " +
                          HeroCardDefs.Cards.Length + " hero cards, " +
                          (HeroCardDefs.HeroSlugs.Length * 2) + " tuples, " +
                          HeroCardDefs.Mastery.Length + " mastery items; " +
                          "applied to " + applied + " hero unit(s)." +
                          (applied == 0
                              ? " WARNING: no AIO hero units found — call " +
                                "after HeroesBlock.OnSettingObjectLoaded."
                              : ""));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroCards] Registration failed: " +
                                 ex.Message);
            }
            return applied;
        }

        private static void TryAdd(
            SettingObjectLoadedContext context, ISettingObject obj, string key)
        {
            try { context.AddObject(obj); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroCards] AddObject " + key +
                                 " failed: " + ex.Message);
            }
        }

        /// <summary>Rewrite cardsRef/masteryTreeRef on registered AIO hero
        /// units. Returns how many units were updated.</summary>
        public static int ApplyToUnits(SettingObjectLoadedContext context)
        {
            int applied = 0;
            foreach (UnitSettingObject unit in context.GetObjects<UnitSettingObject>())
            {
                if (unit == null || unit.name == null) continue;
                for (int h = 0; h < HeroCardDefs.HeroSlugs.Length; h++)
                {
                    string slug = HeroCardDefs.HeroSlugs[h];
                    if (unit.name != "AIO_HERO_" + slug.ToUpperInvariant())
                        continue;
                    unit.cardsRef = new List<SettingRef<HeroCardTupleSetting>>
                    {
                        new SettingRef<HeroCardTupleSetting>(
                            HeroCardDefs.TupleId(h, 0)),
                        new SettingRef<HeroCardTupleSetting>(
                            HeroCardDefs.TupleId(h, 1)),
                    };
                    unit.masteryTreeRef =
                        new SettingRef<HeroMasteryTreeSetting>(
                            HeroCardDefs.MasteryTreeId(h));
                    applied++;
                }
            }
            return applied;
        }

        public static BattleCardSettingObject BuildCard(HeroCardDef def)
        {
            var obj = new BattleCardSettingObject
            {
                Id = HeroCardDefs.CardId(HeroCardDefs.CardIndex(def)),
                cardName = def.NameZh,
                cardDetail = def.DescZh,
                cardCoverUrl = "Texture/cards/" + def.CoverSlug + ".png",
                battleCardType = BattleCardTypes.Hero,
                battleCardTargetSelectType = BattleCardTargetSelectTypes.Normal,
                battleCardAIType = def.PhysicalBase > 0f || def.MagicalBase > 0f
                    ? CardAICardTypes.Fight
                    : CardAICardTypes.Guard,
                cardRangeColorType = BattleCardRangeColorTypes.Blue,
            };
            obj.name = def.Key;
            obj.ShowName = def.Key;
            obj.excelTable.Add(
                LogicEntity_BattleCard.PropertyOpIds.Cost, Value.New(def.Cost));
            HeroCardDef captured = def;
            obj.effector.AddBehaviourMission(
                LogicEntity_BattleCard.BehaviourOpIds.OnConfirmEffect,
                ctx => Play(captured, ctx));
            return obj;
        }

        /// <summary>Tuple variant A: Q x2 + W x1 spawn in start, E at
        /// hero level 3, R at level 6 (both into hand). Variant B swaps
        /// the extra copy to W (Q x1 + W x2) for the variant system.</summary>
        public static HeroCardTupleSettingObject BuildTuple(
            string slug, int heroIndex, int variant)
        {
            var tuple = new HeroCardTupleSettingObject
            {
                Id = HeroCardDefs.TupleId(heroIndex, variant),
            };
            tuple.name = HeroCardDefs.TupleKey(slug, variant);
            tuple.ShowName = tuple.name;

            foreach (string slot in new[] { "Q", "W", "E", "R" })
            {
                HeroCardDef def = HeroCardDefs.FindCard(slug, slot);
                if (def == null) continue;
                int copies = def.Copies;
                if (variant == 1 && slot == "Q") copies = 1;
                if (variant == 1 && slot == "W") copies = 2;
                if (def.HeroLevel > 0)
                {
                    tuple.cards.Add(Decorator(def, spawnInStart: false,
                        heroLevel: def.HeroLevel, BattleCardStates.Hand));
                }
                else
                {
                    for (int i = 0; i < copies; i++)
                        tuple.cards.Add(Decorator(def, spawnInStart: true,
                            heroLevel: 0, BattleCardStates.DrawPile));
                }
            }
            return tuple;
        }

        private static BattleCardDecoratorSettingObject Decorator(
            HeroCardDef def, bool spawnInStart, int heroLevel,
            BattleCardStates targetState)
        {
            return new BattleCardDecoratorSettingObject
            {
                cardRef = new SettingRef<BattleCardSetting>(
                    HeroCardDefs.CardId(HeroCardDefs.CardIndex(def))),
                spawnInStart = spawnInStart,
                heroLevel = heroLevel,
                targetState = targetState,
            };
        }

        public static HeroMasteryTreeSettingObject BuildMasteryTree(
            string slug, int heroIndex)
        {
            var tree = new HeroMasteryTreeSettingObject
            {
                Id = HeroCardDefs.MasteryTreeId(heroIndex),
            };
            tree.name = HeroCardDefs.MasteryTreeKey(slug);
            tree.ShowName = tree.name;
            foreach (int level in new[] { 3, 5, 7 })
            {
                var items = new List<HeroMasteryUnitItemSettingObject>();
                for (int i = 0; i < HeroCardDefs.Mastery.Length; i++)
                {
                    HeroMasteryDef def = HeroCardDefs.Mastery[i];
                    if (def.HeroSlug == slug && def.Level == level)
                        items.Add(BuildMasteryItem(def, i));
                }
                tree.levelItems[level] = items;
            }
            return tree;
        }

        public static HeroMasteryUnitItemSettingObject BuildMasteryItem(
            HeroMasteryDef def, int index)
        {
            var item = new HeroMasteryUnitItemSettingObject
            {
                Id = HeroCardDefs.MasteryItemId(index),
            };
            item.name = def.Key;
            item.ShowName = def.Key;

            if (!string.IsNullOrEmpty(def.CardAdjustSlot))
            {
                HeroCardDef card =
                    HeroCardDefs.FindCard(def.HeroSlug, def.CardAdjustSlot);
                if (card != null)
                {
                    item.cardAdjustRef[
                        new SettingRef<BattleCardSetting>(
                            HeroCardDefs.CardId(HeroCardDefs.CardIndex(card)))] = 1;
                }
            }
            if (def.AttackFlat != 0f)
                item.valueTable.Add(
                    LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                    Value.New(def.AttackFlat));
            if (def.HpFlat != 0f)
                item.valueTable.Add(
                    LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded,
                    Value.New(def.HpFlat));
            if (def.ArmorFlat != 0f)
                item.valueTable.Add(
                    LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded,
                    Value.New(def.ArmorFlat));
            if (def.AttackPerLevel != 0f)
                item.statGainLevelValueTable.Add(
                    LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded,
                    Value.New(def.AttackPerLevel));
            if (def.HpPerLevel != 0f)
                item.statGainLevelValueTable.Add(
                    LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded,
                    Value.New(def.HpPerLevel));
            return item;
        }

        // ---- card play ----

        private static Mission Play(HeroCardDef def, BehaviourOpInvokeContext ctx)
        {
            try
            {
                var card = ctx?.InvokerEntity as LogicEntity_BattleCard;
                LogicEntity_Unit hero = card?.GetProperty_CardHero();
                if (hero == null) return EquipmentSystems.Empty();

                float attack = hero.GetProperty_Attack();
                float physical = def.PhysicalBase + def.PhysicalRatio * attack;
                float magical = def.MagicalBase + def.MagicalRatio * attack;
                float heal = def.HealBase + def.HealRatio * attack;
                float shield = def.ShieldBase + def.ShieldRatio * attack;

                var missions = new List<Mission>();
                if (def.MoveForward)
                    missions.Add(hero.GetBehaviour_DoBattleOrderMoveForward(1)
                                 ?? EquipmentSystems.Empty());

                foreach (LogicEntity_Unit target in Targets(def, hero))
                {
                    if (physical > 0f || magical > 0f)
                        missions.Add(Damage(hero, target, physical, magical));
                    if (heal > 0f)
                        missions.Add(target.GetBehaviour_DoBattleHealValue(
                            heal, true, hero) ?? EquipmentSystems.Empty());
                    if (shield > 0f)
                        missions.Add(target.GetBehaviour_DoBattleShieldAddValue(
                            shield, hero, true) ?? EquipmentSystems.Empty());
                    if (def.SlowLayers > 0 &&
                        def.Target != HeroCardTarget.AllAllies &&
                        def.Target != HeroCardTarget.LowestHpAlly &&
                        def.Target != HeroCardTarget.Self)
                        missions.Add(EquipmentSystems.AddStatus(
                            target, EquipmentSystems.SlowKey,
                            def.SlowLayers, 2f, hero.Id));
                    if (def.VulnerabilityLayers > 0)
                        missions.Add(EquipmentSystems.AddStatus(
                            target, EquipmentSystems.VulnerabilityKey,
                            def.VulnerabilityLayers, 3f, hero.Id));
                    if (def.ExecuteFraction > 0f &&
                        target.GetProperty_IsFightAlive() &&
                        target.GetProperty_FightHpPercentage() > 0f &&
                        target.GetProperty_FightHpPercentage() <=
                            def.ExecuteFraction)
                        missions.Add(target.GetBehaviour_DoFightDamageKill(target)
                                     ?? EquipmentSystems.Empty());
                }

                // Monsoon-style: ally-target card that also slows enemies.
                if (def.SlowLayers > 0 && def.Target == HeroCardTarget.AllAllies)
                {
                    foreach (LogicEntity_Unit enemy in
                             EquipmentSystems.TeamHeroes(hero, allies: false))
                        missions.Add(EquipmentSystems.AddStatus(
                            enemy, EquipmentSystems.SlowKey,
                            def.SlowLayers, 2f, hero.Id));
                }
                if (def.SpeedLayers > 0)
                {
                    LogicEntity_Unit who = def.Target == HeroCardTarget.Self
                        ? hero
                        : EquipmentSystems.LowestHpAlly(hero) ?? hero;
                    missions.Add(EquipmentSystems.AddStatus(
                        who, EquipmentSystems.MoveSpeedKey,
                        def.SpeedLayers, 0f, hero.Id));
                }
                if (def.DrawCards > 0)
                {
                    LogicEntity_BattleTeam team = hero.GetProperty_Team();
                    if (team != null)
                        missions.Add(team.GetBehaviour_DoDrawCardsStandard(
                            def.DrawCards) ?? EquipmentSystems.Empty());
                }

                return missions.Count == 0
                    ? EquipmentSystems.Empty()
                    : Missions.Composite.Sequential(missions.ToArray());
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroCards] Card play " +
                                 def.Key + " failed: " + ex.Message);
                return EquipmentSystems.Empty();
            }
        }

        private static List<LogicEntity_Unit> Targets(
            HeroCardDef def, LogicEntity_Unit hero)
        {
            var result = new List<LogicEntity_Unit>();
            switch (def.Target)
            {
                case HeroCardTarget.LowestHpEnemy:
                    AddIfNotNull(result, EquipmentSystems.LowestHpEnemy(hero));
                    break;
                case HeroCardTarget.HighestAttackEnemy:
                    AddIfNotNull(result, EquipmentSystems.HighestAttackEnemy(hero));
                    break;
                case HeroCardTarget.AllEnemies:
                    result.AddRange(EquipmentSystems.TeamHeroes(hero, allies: false));
                    break;
                case HeroCardTarget.LowestHpAlly:
                    AddIfNotNull(result,
                        EquipmentSystems.LowestHpAlly(hero) ?? hero);
                    break;
                case HeroCardTarget.AllAllies:
                    result.AddRange(EquipmentSystems.TeamHeroes(hero, allies: true));
                    break;
                case HeroCardTarget.Self:
                    result.Add(hero);
                    break;
            }
            return result;
        }

        private static void AddIfNotNull(
            List<LogicEntity_Unit> list, LogicEntity_Unit unit)
        {
            if (unit != null) list.Add(unit);
        }

        private static Mission Damage(
            LogicEntity_Unit hero, LogicEntity_Unit victim,
            float physical, float magical)
        {
            try
            {
                return hero.GetBehaviour_DoBattleDealDamageComplex(
                    victim, Math.Max(0f, physical), Math.Max(0f, magical),
                    false, false, true, false, 0f, false, false)
                    ?? EquipmentSystems.Empty();
            }
            catch (Exception) { return EquipmentSystems.Empty(); }
        }

        // ---- validation / self-tests (pure logic) ----

        public static List<string> Validate()
        {
            var errors = new List<string>();
            if (HeroCardDefs.Cards.Length != 72)
                errors.Add("expected 72 hero cards, got " +
                           HeroCardDefs.Cards.Length);
            if (HeroCardDefs.Mastery.Length != 108)
                errors.Add("expected 108 mastery items, got " +
                           HeroCardDefs.Mastery.Length);

            var keys = new HashSet<string>();
            var ids = new HashSet<Guid>();
            foreach (HeroCardDef def in HeroCardDefs.Cards)
            {
                if (!keys.Add(def.Key)) errors.Add("duplicate card " + def.Key);
                if (!ids.Add(HeroCardDefs.CardId(HeroCardDefs.CardIndex(def))))
                    errors.Add("duplicate card id " + def.Key);
                if (def.Cost < 0 || def.Cost > 5)
                    errors.Add(def.Key + ": cost out of range");
                if (string.IsNullOrEmpty(def.NameZh) ||
                    string.IsNullOrEmpty(def.NameEn))
                    errors.Add(def.Key + ": missing name");
            }
            for (int i = 0; i < HeroCardDefs.Mastery.Length; i++)
            {
                HeroMasteryDef def = HeroCardDefs.Mastery[i];
                if (!keys.Add(def.Key))
                    errors.Add("duplicate mastery " + def.Key);
                if (!ids.Add(HeroCardDefs.MasteryItemId(i)))
                    errors.Add("duplicate mastery id " + def.Key);
                if (def.Level != 3 && def.Level != 5 && def.Level != 7)
                    errors.Add(def.Key + ": level not M3/M5/M7");
            }
            foreach (string slug in HeroCardDefs.HeroSlugs)
            {
                foreach (string slot in new[] { "Q", "W", "E", "R" })
                    if (HeroCardDefs.FindCard(slug, slot) == null)
                        errors.Add(slug + " missing card " + slot);
                foreach (int level in new[] { 3, 5, 7 })
                {
                    int count = 0;
                    foreach (HeroMasteryDef def in HeroCardDefs.Mastery)
                        if (def.HeroSlug == slug && def.Level == level) count++;
                    if (count != 2)
                        errors.Add(slug + " M" + level + " branches=" + count);
                }
            }
            return errors;
        }

        public static bool RunSelfTests()
        {
            try
            {
                if (Validate().Count != 0) return false;
                // Tuple A spawn copies: Q2+W1=3, E/R level-gated.
                HeroCardTupleSettingObject tupleA = BuildTuple("janna", 0, 0);
                int spawn = 0, gated = 0;
                foreach (BattleCardDecoratorSettingObject d in tupleA.cards)
                {
                    if (d.spawnInStart) spawn++;
                    else if (d.heroLevel == 3 || d.heroLevel == 6) gated++;
                }
                if (spawn != 3 || gated != 2) return false;
                // Mastery tree has exactly M3/M5/M7 with 2 items each.
                HeroMasteryTreeSettingObject tree = BuildMasteryTree("jhin", 4);
                if (tree.levelItems.Count != 3) return false;
                foreach (int level in new[] { 3, 5, 7 })
                    if (tree.levelItems[level].Count != 2) return false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HeroCards] Self-tests threw: " +
                                 ex.Message);
                return false;
            }
        }
    }
}

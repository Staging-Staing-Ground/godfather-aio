using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using GameMain.BattleSystem;
using GameMain.UnitSystem;
using LogicFramework;
using UnityEngine;
using Utility.GameSystem.LogicFrameworkX;
using Utility.MissionSystem;
using Utility.SettingSystem;
using Utility.ValueStruct;

namespace GodfatherAio.Blocks
{
    /// <summary>
    /// Block 7 — Anti-cheat vs AI （窝要验牌 / "show your cards").
    /// Registers a player-only prime trait available to all five roles.
    /// During battle it records every card the AI team legitimately acquires
    /// into hand (OnCardTransferEnter with state=Hand). When the AI confirms
    /// a card effect for a card that was never recorded as acquired — i.e. it
    /// was played straight out of the draw pile — the player is refunded
    /// 1 tactical point (energy, ignoring the cap) and gains a 智库
    /// (card setting key SC10015) into hand.
    ///
    /// TODO(verify in-game): whether battle behaviour ops are broadcast to
    /// trait effectors with the parameter layout used here
    /// (OnCardTransferEnter: team, card, state, source;
    ///  OnCardEffectConfirm: team, card), and whether initial-hand cards
    /// produce transfer events. If initial-hand cards do not, the first AI
    /// plays of a battle could false-positive. Every handler is wrapped so
    /// any API surprise degrades to a safe no-op instead of crashing.
    /// </summary>
    internal static class AntiAiCheatBlock
    {
        public const string TraitKey = "TRAIT_AIO_VERIFY_CARD";
        private const string ThinkTankCardKey = "SC10015";
        private const int TacticalPointRefund = 1;

        // Fresh, stable ids for our own content (new-save scope).
        private static readonly Guid TraitId =
            Guid.Parse("a10a0001-7c3d-4e21-9b5a-000000000701");

        // Battle-card slot templates reused from the base game so the trait
        // behaves like a normal prime trait in the card-slot system.
        private static readonly string[] CardSlotTemplateKeys = { "MT00001", "MT00078", "MT00090" };

        // Cards recorded as legitimately acquired into a team's hand,
        // keyed by team entity id. Cleared at battle start/end.
        private static readonly Dictionary<Guid, HashSet<Guid>> AcquiredCardsByTeam =
            new Dictionary<Guid, HashSet<Guid>>();

        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (!AioOptions.Get(AioOptions.AntiAiCheatEnabled))
            {
                return;
            }
            if (context == null)
            {
                return;
            }
            try
            {
                var trait = new AthleteTraitSettingObject
                {
                    Id = TraitId,
                    traitType = AthleteTraitTypes.Prime,
                    // Fallback text if localization lookup misses; primary
                    // text comes from Localization/{Chinese,English}/Trait.json.
                    traitName = "窝要验牌",
                    traitEffect = "泥的牌有问题！AI作弊印卡时，玩家回复1战术点并添加一张智库加入手牌。",
                    traitTextureUrl = "Texture/Trait_AioVerifyCard.png",
                    isForbiddenForAI = true,
                    canLearn = true,
                };
                // Setting Key is the Unity object name.
                trait.name = TraitKey;
                trait.ShowName = TraitKey;

                trait.traitRequest.Add(HeroRoleFlags.Top);
                trait.traitRequest.Add(HeroRoleFlags.Mid);
                trait.traitRequest.Add(HeroRoleFlags.Jug);
                trait.traitRequest.Add(HeroRoleFlags.Adc);
                trait.traitRequest.Add(HeroRoleFlags.Sup);

                foreach (string slotKey in CardSlotTemplateKeys)
                {
                    TraitBattleCardsSettingObject slot = null;
                    try
                    {
                        slot = context.GetObject<TraitBattleCardsSettingObject>(slotKey);
                    }
                    catch (Exception)
                    {
                        // Template missing in this game version; trait still
                        // registers without card slots.
                    }
                    if (slot != null)
                    {
                        trait.cardsSlot.Add(slot);
                    }
                }

                EffectorSettingObject effector = trait.effector;
                effector.AddBehaviourMission(
                    LogicEntity_Battle.BehaviourOpIds.OnBattleStart, OnBattleStartOrEnd);
                effector.AddBehaviourMission(
                    LogicEntity_Battle.BehaviourOpIds.OnBattleEnd, OnBattleStartOrEnd);
                effector.AddBehaviourMission(
                    LogicEntity_Battle.BehaviourOpIds.OnCardTransferEnter, OnCardTransferEnter);
                effector.AddBehaviourMission(
                    LogicEntity_Battle.BehaviourOpIds.OnCardEffectConfirm, OnCardEffectConfirm);

                context.AddObject(trait);
                Debug.Log("[GodfatherAIO][AntiAiCheat] Trait registered: " + TraitKey);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][AntiAiCheat] Trait registration failed: " + ex.Message);
            }
        }

        private static Mission Empty()
        {
            return Missions.Composite.Sequential();
        }

        private static Mission OnBattleStartOrEnd(BehaviourOpInvokeContext context)
        {
            AcquiredCardsByTeam.Clear();
            return Empty();
        }

        private static Mission OnCardTransferEnter(BehaviourOpInvokeContext context)
        {
            try
            {
                var team = context.GetParam(0).AsObj<LogicEntity_BattleTeam>();
                var card = context.GetParam(1).AsObj<LogicEntity_BattleCard>();
                BattleCardStates state = context.GetParam(2).AsEnum<BattleCardStates>();
                if (team == null || card == null || state != BattleCardStates.Hand)
                {
                    return Empty();
                }

                HashSet<Guid> set;
                if (!AcquiredCardsByTeam.TryGetValue(team.Id, out set))
                {
                    set = new HashSet<Guid>();
                    AcquiredCardsByTeam[team.Id] = set;
                }
                set.Add(card.Id);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][AntiAiCheat] Transfer tracking failed: " + ex.Message);
            }
            return Empty();
        }

        private static Mission OnCardEffectConfirm(BehaviourOpInvokeContext context)
        {
            try
            {
                var team = context.GetParam(0).AsObj<LogicEntity_BattleTeam>();
                var card = context.GetParam(1).AsObj<LogicEntity_BattleCard>();
                if (team == null || card == null)
                {
                    return Empty();
                }

                LogicEntity_BattleTeam playerTeam;
                LogicEntity_Unit playerHero;
                if (!TryResolvePlayer(context, out playerTeam, out playerHero))
                {
                    return Empty();
                }
                if (team.Id == playerTeam.Id)
                {
                    return Empty();
                }

                HashSet<Guid> acquired;
                bool wasAcquired =
                    AcquiredCardsByTeam.TryGetValue(team.Id, out acquired) &&
                    acquired.Contains(card.Id);
                if (wasAcquired)
                {
                    // Consume the record: replaying the same card entity
                    // without re-acquiring it should count again.
                    acquired.Remove(card.Id);
                    return Empty();
                }

                // AI played a card that never entered its hand through a
                // recorded transfer: treat as cheating and reward the player.
                // (CardAICantUseInDraw is logged for tuning; the acquisition
                // record is the primary predicate.)
                bool cantUseInDraw = false;
                try
                {
                    cantUseInDraw = card.GetProperty_CardAICantUseInDraw();
                }
                catch (Exception)
                {
                }
                Debug.Log("[GodfatherAIO][AntiAiCheat] AI card not acquired into hand " +
                          "(cantUseInDraw=" + cantUseInDraw + "); refunding tactical point.");

                Mission refund = playerTeam.GetBehaviour_DoEnergyGainIgnoreLimit(TacticalPointRefund);

                BattleCardSetting thinkTank =
                    SettingCenter.GetSetting<BattleCardSetting>(ThinkTankCardKey);
                if (thinkTank == null || playerHero == null)
                {
                    return refund ?? Empty();
                }

                Mission addCard = playerTeam.GetBehaviour_DoAddNewCardSetHero(
                    thinkTank,
                    playerHero,
                    BattleCardStates.Hand,
                    CardLocationTypes.Random,
                    1,
                    false,
                    0,
                    default(Value),
                    default(Value));

                if (refund == null)
                {
                    return addCard ?? Empty();
                }
                if (addCard == null)
                {
                    return refund;
                }
                return Missions.Composite.Sequential(refund, addCard);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][AntiAiCheat] Detection failed: " + ex.Message);
                return Empty();
            }
        }

        /// <summary>
        /// Resolves the trait owner's battle team + hero unit from the effect
        /// context: trait entity -> athlete -> hero unit -> team.
        /// </summary>
        private static bool TryResolvePlayer(
            BehaviourOpInvokeContext context,
            out LogicEntity_BattleTeam playerTeam,
            out LogicEntity_Unit playerHero)
        {
            playerTeam = null;
            playerHero = null;
            try
            {
                var traitEntity = context.CurrentEntity as LogicEntity_AthleteTrait;
                LogicEntity_Athlete athlete = traitEntity?.GetProperty_Athlete();
                playerHero = athlete?.GetProperty_UnitHero();
                playerTeam = playerHero?.GetProperty_Team();
                return playerTeam != null;
            }
            catch (Exception)
            {
                playerTeam = null;
                playerHero = null;
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using GameMain.BattleSystem;
using GameMain.BattleSystem.CardAI;
using GameMain.BattleSystem.Preparation.BanPick;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using HarmonyLib;
using UnityEngine;
using Utility.MissionSystem;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// MatchAI choice substitution via Harmony (Li approved Harmony
    /// 2026-12-10). Patch targets, signatures verified via ILSpy on the
    /// game assembly only:
    ///   AgentAI.Co_Action(DataAction) : IEnumerator&lt;YieldCmd&gt;
    ///   Unit.GetAIEquipments(Athlete, UnitSetting)
    ///       : IEnumerable&lt;HeroEquipmentSetting&gt;   (static)
    ///   Unit.SelectEquipment(HeroEquipmentSetting, int,
    ///       out HeroEquipment) : bool
    ///   AIHelper.UseCard(BattleCard) : void
    ///   BattleTeamAgentScriptAI.Co_OnTeamPhaseAction()
    ///       : IEnumerator&lt;YieldCmd&gt;
    ///
    /// Registration: Blocks/Compat/CompatBlock owns the single patch
    /// registry (private PatchDef[]). This file exposes
    /// <see cref="MatchAiPatchRegistration.All"/> in exactly that shape
    /// (Id / ToggleKey / Target / Apply(Harmony)) for the parent merge:
    /// add one PatchDef per entry. ToggleKeys are the existing
    /// Content.MatchAI.* keys (already registered by MatchAiOptions,
    /// default ON), so the merge must NOT re-register them as Compat
    /// toggles; Compat master toggle still gates application, and each
    /// patch body additionally checks its MatchAI submodule toggle, so
    /// Compat fixes stay independent of MatchAI and vice versa.
    ///
    /// Fail-soft contract: every patch body is fully guarded. Any
    /// exception, null, or uncertainty returns true / leaves __result
    /// untouched, i.e. vanilla behaviour. No patch body throws into
    /// game code. Trace logging behind Content.MatchAI.Trace.
    /// </summary>
    internal static class MatchAiPatchRegistration
    {
        internal sealed class Entry
        {
            public string Id;
            public string ToggleKey;
            public string Target;
            public Action<Harmony> Apply;
        }

        public static readonly Entry[] All =
        {
            new Entry
            {
                Id = "matchai.draft-substitution",
                ToggleKey = MatchAiOptions.Draft,
                Target = "AgentAI.Co_Action(DataAction) prefix",
                Apply = MatchAiHarmonyPatches.ApplyDraft,
            },
            new Entry
            {
                Id = "matchai.item-loadout-order",
                ToggleKey = MatchAiOptions.Items,
                Target = "Unit.GetAIEquipments(Athlete,UnitSetting) postfix",
                Apply = MatchAiHarmonyPatches.ApplyItemLoadout,
            },
            new Entry
            {
                Id = "matchai.item-purchase-substitution",
                ToggleKey = MatchAiOptions.Items,
                Target = "Unit.SelectEquipment(HeroEquipmentSetting,int,out HeroEquipment) prefix",
                Apply = MatchAiHarmonyPatches.ApplyItemPurchase,
            },
            new Entry
            {
                Id = "matchai.card-substitution",
                ToggleKey = MatchAiOptions.Cards,
                Target = "AIHelper.UseCard(BattleCard) prefix",
                Apply = MatchAiHarmonyPatches.ApplyCard,
            },
            new Entry
            {
                Id = "matchai.map-bias",
                ToggleKey = MatchAiOptions.Map,
                Target = "BattleTeamAgentScriptAI.Co_OnTeamPhaseAction() prefix (bias only)",
                Apply = MatchAiHarmonyPatches.ApplyMap,
            },
        };
    }

    internal static class MatchAiHarmonyPatches
    {
        private static void Trace(string message)
        {
            if (MatchAiOptions.TraceOn)
                Debug.Log("[GodfatherAIO][MatchAI][Harmony] " + message);
        }

        private static MethodInfo Require(Type type, string name,
                                          params Type[] args)
        {
            MethodInfo m = AccessTools.Method(type, name, args);
            if (m == null)
                throw new MissingMethodException(
                    type.FullName + "." + name + " not found");
            return m;
        }

        // ---------------- Draft ----------------

        public static void ApplyDraft(Harmony harmony)
        {
            harmony.Patch(
                Require(typeof(AgentAI), "Co_Action", typeof(DataAction)),
                prefix: new HarmonyMethod(
                    typeof(MatchAiHarmonyPatches), nameof(DraftPrefix)));
        }

        /// <summary>
        /// Substitute the AI ban/pick: populate optional units exactly
        /// as vanilla does (Agent.CollectOptionalUnits), score the
        /// legal targets with DraftAi, and drive DataAction.Done with
        /// our choice inside a replacement coroutine. Any uncertainty
        /// (no manager/teams/targets, model returns null, choice not
        /// among legal targets) falls through to vanilla.
        /// </summary>
        private static bool DraftPrefix(
            AgentAI __instance, DataAction action,
            ref IEnumerator<YieldCmd> __result)
        {
            try
            {
                if (!MatchAiOptions.DraftOn) return true;
                if (__instance == null || action == null ||
                    action.manager == null || action.done) return true;
                if (action.actionType == BanPickActionTypes.None)
                    return true;
                List<DataTeam> teams = action.manager.dataTeams;
                if (teams == null || teams.Count < 2 ||
                    action.teamIndex < 0 || action.teamIndex >= teams.Count)
                    return true;
                DataTeam ours = teams[action.teamIndex];
                DataTeam enemy = teams[1 - action.teamIndex];
                if (ours == null || enemy == null ||
                    ours.team == null || enemy.team == null) return true;

                __instance.CollectOptionalUnits(action);
                List<DataUnit> targets = null;
                try { targets = action.GetTargetUnits(); }
                catch (Exception) { targets = null; }
                if (targets == null || targets.Count == 0)
                    targets = action.teamIndex == 0
                        ? action.optionalUnits0 : action.optionalUnits1;
                if (targets == null || targets.Count == 0) return true;

                var pool = new List<UnitSetting>();
                var byKey = new Dictionary<string, DataUnit>();
                foreach (DataUnit du in targets)
                {
                    if (du == null || du.unitSetting == null) continue;
                    string key = MatchAiAdapters.Safe(() => du.unitSetting.Key);
                    if (key == null || byKey.ContainsKey(key)) continue;
                    byKey[key] = du;
                    pool.Add(du.unitSetting);
                }
                if (pool.Count == 0) return true;

                List<DraftCandidate> candidates =
                    MatchAiAdapters.DraftCandidates(ours.team, enemy.team, pool);
                foreach (DraftCandidate c in candidates)
                {
                    // Legal-target list is authoritative for availability
                    // during BP (adapter ban/pick state lags the draft).
                    c.Available = byKey.ContainsKey(c.HeroKey) &&
                        !ContainsSetting(ours.pickedSettings, c.HeroKey) &&
                        !ContainsSetting(enemy.pickedSettings, c.HeroKey) &&
                        !ContainsSetting(ours.bannedSettings, c.HeroKey) &&
                        !ContainsSetting(enemy.bannedSettings, c.HeroKey);
                }

                var ctx = new DraftContext
                {
                    Action = action.actionType == BanPickActionTypes.Ban
                        ? DraftActionKind.Ban : DraftActionKind.Pick,
                    Hell = false, // difficulty not exposed here; Ordinary
                };
                CollectPicks(ours, ctx.OurPicks, ctx.OurFilledRoles);
                CollectPicks(enemy, ctx.EnemyPicks, null);

                DraftDecision decision = DraftAi.Decide(
                    candidates, ctx, AiProfiles.Ordinary.Draft);
                if (decision == null || decision.Choice == null) return true;
                DataUnit choice;
                if (!byKey.TryGetValue(decision.Choice.HeroKey, out choice) ||
                    choice == null) return true;

                Trace("draft " + ctx.Action + " team=" + action.teamIndex +
                      " choice=" + decision.Choice.HeroKey +
                      " score=" + decision.Score.ToString("0.0") +
                      " reasons=[" + string.Join(", ", decision.Reasons) +
                      "] legal=" + pool.Count);
                __result = Co_DraftDone(action, choice);
                return false;
            }
            catch (Exception ex)
            {
                Trace("draft substitution failed, vanilla: " + ex.Message);
                return true;
            }
        }

        private static IEnumerator<YieldCmd> Co_DraftDone(
            DataAction action, DataUnit choice)
        {
            // Runs on first MoveNext, like the vanilla coroutine body.
            try
            {
                if (!action.done) action.Done(choice);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI][Harmony] " +
                                 "DataAction.Done failed: " + ex.Message);
            }
            yield break;
        }

        private static bool ContainsSetting(
            HashSet<UnitSetting> settings, string heroKey)
        {
            if (settings == null) return false;
            foreach (UnitSetting s in settings)
                if (MatchAiAdapters.Safe(() => s.Key) == heroKey) return true;
            return false;
        }

        private static void CollectPicks(
            DataTeam team, List<string> picks, HashSet<string> filledRoles)
        {
            if (team == null || team.pickedSettings == null) return;
            foreach (UnitSetting s in team.pickedSettings)
            {
                string key = MatchAiAdapters.Safe(() => s.Key);
                if (key != null && !picks.Contains(key)) picks.Add(key);
                if (filledRoles != null)
                    foreach (string role in MatchAiAdapters.RoleNames(
                                 MatchAiAdapters.Safe(() => s.RoleFlags)))
                        filledRoles.Add(role);
            }
        }

        // ---------------- Items ----------------

        public static void ApplyItemLoadout(Harmony harmony)
        {
            harmony.Patch(
                Require(typeof(Unit), "GetAIEquipments",
                        typeof(GameMain.AthleteSystem.Athlete),
                        typeof(UnitSetting)),
                postfix: new HarmonyMethod(
                    typeof(MatchAiHarmonyPatches), nameof(ItemLoadoutPostfix)));
        }

        /// <summary>
        /// Reorder the AI equipment loadout by ItemAi score. Ordering
        /// is the purchase priority the game consumes as gold unlocks;
        /// affordability is ignored here (loadout, not a purchase).
        /// Unknown/vanilla items keep score 0 and relative order
        /// (stable sort). Any failure leaves the vanilla order.
        /// </summary>
        private static void ItemLoadoutPostfix(
            object __0, UnitSetting __1,
            ref IEnumerable<HeroEquipmentSetting> __result)
        {
            try
            {
                if (!MatchAiOptions.ItemsOn || __result == null) return;
                var settings = new List<HeroEquipmentSetting>(__result);
                if (settings.Count < 2) return;

                var ctx = new ItemContext
                {
                    HeroSlug = __1 != null
                        ? MatchAiAdapters.Safe(() => __1.Key) : null,
                    Role = __1 != null
                        ? MatchAiAdapters.RoleName(
                              MatchAiAdapters.Safe(() => __1.RoleFlags))
                        : null,
                    Gold = int.MaxValue,
                };
                Dictionary<string, ItemCandidate> byId = CandidatesById();
                var scored = new List<KeyValuePair<HeroEquipmentSetting, double>>();
                foreach (HeroEquipmentSetting s in settings)
                {
                    double score = 0.0;
                    ItemCandidate c;
                    string key = s != null
                        ? MatchAiAdapters.Safe(() => s.Key) : null;
                    if (key != null && byId.TryGetValue(key, out c))
                    {
                        double v = ItemAi.Score(
                            c, ctx, AiProfiles.Ordinary.Items, null);
                        if (!double.IsNegativeInfinity(v)) score = v;
                    }
                    scored.Add(new KeyValuePair<HeroEquipmentSetting, double>(
                        s, score));
                }
                // Stable descending sort (List.Sort is unstable).
                for (int i = 1; i < scored.Count; i++)
                {
                    var item = scored[i];
                    int j = i - 1;
                    while (j >= 0 && scored[j].Value < item.Value)
                    {
                        scored[j + 1] = scored[j];
                        j--;
                    }
                    scored[j + 1] = item;
                }
                var ordered = new List<HeroEquipmentSetting>();
                foreach (var kv in scored) ordered.Add(kv.Key);
                __result = ordered;
                Trace("item loadout reordered for " +
                      (ctx.HeroSlug ?? "?") + ": top=" +
                      (ordered.Count > 0
                          ? MatchAiAdapters.Safe(() => ordered[0].Key)
                          : "?") + " of " + ordered.Count);
            }
            catch (Exception ex)
            {
                Trace("item loadout reorder failed, vanilla: " + ex.Message);
            }
        }

        public static void ApplyItemPurchase(Harmony harmony)
        {
            harmony.Patch(
                Require(typeof(Unit), "SelectEquipment",
                        typeof(HeroEquipmentSetting), typeof(int),
                        typeof(HeroEquipment).MakeByRefType()),
                prefix: new HarmonyMethod(
                    typeof(MatchAiHarmonyPatches), nameof(ItemPurchasePrefix)));
        }

        /// <summary>
        /// Substitute an AI hero's equipment selection at purchase
        /// time: score the unit's default-pool settings with ItemAi
        /// (real gold/owned/loadout context from the adapter) and
        /// replace the setting argument when our legal choice differs.
        /// Player heroes are never touched. If the pool or context is
        /// unavailable, vanilla selection proceeds unchanged.
        /// </summary>
        private static bool ItemPurchasePrefix(
            Unit __instance, ref HeroEquipmentSetting setting, int index)
        {
            try
            {
                if (!MatchAiOptions.ItemsOn) return true;
                if (__instance == null || setting == null) return true;
                BattleTeam team = MatchAiAdapters.Safe(() => __instance.BattleTeam);
                if (team == null || team.C_Agent == null ||
                    !team.C_Agent.IsAI) return true;
                Battle battle = MatchAiAdapters.Safe(() => team.Battle);
                if (battle == null) return true;

                var pool = MatchAiAdapters.Safe(
                    () => __instance.C_Equipment.DefaultSetting
                              .HeroEquipmentSettings);
                if (pool == null || pool.Count == 0) return true;

                Dictionary<string, ItemCandidate> byId = CandidatesById();
                var candidates = new List<ItemCandidate>();
                var settingById = new Dictionary<string, HeroEquipmentSetting>();
                foreach (HeroEquipmentSetting s in pool)
                {
                    if (s == null) continue;
                    string key = MatchAiAdapters.Safe(() => s.Key);
                    if (key == null || settingById.ContainsKey(key)) continue;
                    ItemCandidate c;
                    if (!byId.TryGetValue(key, out c))
                    {
                        // Vanilla item: synthesise a neutral candidate so
                        // it competes fairly instead of being invisible.
                        c = new ItemCandidate
                        {
                            ItemId = key,
                            Slug = key.ToLowerInvariant(),
                            Price = MatchAiAdapters.SafeInt(() => s.GetPrice(), 0),
                            Category = MatchAiAdapters.SafeBool(() => s.IsSupport)
                                ? "support"
                                : MatchAiAdapters.SafeBool(
                                      () => s.DefenceEquipment)
                                    ? "defense" : "special",
                        };
                    }
                    candidates.Add(c);
                    settingById[key] = s;
                }
                if (candidates.Count == 0) return true;

                ItemContext ctx = MatchAiAdapters.ItemContextFor(__instance, battle);
                if (index > ctx.OrdinarySlotsUsed)
                    ctx.OrdinarySlotsUsed = index;
                ItemDecision decision = ItemAi.Decide(
                    candidates, ctx, AiProfiles.Ordinary.Items);
                if (decision == null || decision.Choice == null) return true;
                HeroEquipmentSetting replacement;
                if (!settingById.TryGetValue(decision.Choice.ItemId,
                                             out replacement) ||
                    replacement == null) return true;

                HeroEquipmentSetting vanillaSetting = setting;
                string vanillaKey = MatchAiAdapters.Safe(
                    () => vanillaSetting.Key);
                if (vanillaKey != decision.Choice.ItemId)
                {
                    Trace("item purchase team=" + team.BattleTeamIndexSelf +
                          " hero=" + (ctx.HeroSlug ?? "?") +
                          " vanilla=" + (vanillaKey ?? "?") +
                          " -> ours=" + decision.Choice.ItemId +
                          " score=" + decision.Score.ToString("0.0") +
                          " reasons=[" +
                          string.Join(", ", decision.Reasons) + "]");
                    setting = replacement;
                }
                return true; // vanilla SelectEquipment does the grant
            }
            catch (Exception ex)
            {
                Trace("item purchase substitution failed, vanilla: " +
                      ex.Message);
                return true;
            }
        }

        private static Dictionary<string, ItemCandidate> CandidatesById()
        {
            var byId = new Dictionary<string, ItemCandidate>();
            foreach (ItemCandidate c in MatchAiAdapters.ItemCandidates())
                byId[c.ItemId] = c;
            return byId;
        }

        // ---------------- Cards + Map ----------------

        /// <summary>Map decision bias consumed by card substitution,
        /// keyed by team index; refreshed each phase action.</summary>
        private static readonly Dictionary<int, MapDecision> MapBias =
            new Dictionary<int, MapDecision>();

        public static void ApplyMap(Harmony harmony)
        {
            harmony.Patch(
                Require(typeof(BattleTeamAgentScriptAI),
                        "Co_OnTeamPhaseAction"),
                prefix: new HarmonyMethod(
                    typeof(MatchAiHarmonyPatches), nameof(MapPrefix)));
        }

        /// <summary>
        /// Map decisions have no direct movement seam: movement is
        /// executed through cards inside the vanilla phase machinery.
        /// This prefix therefore computes the MapAi decision at phase
        /// start and stores it as bias for card substitution (which
        /// prefers move/fight/objective cards on Push/Fight/Objective,
        /// support on Retreat, derived/recon on Recon). It never
        /// skips or replaces the vanilla phase coroutine.
        /// </summary>
        private static bool MapPrefix(BattleTeamAgentScriptAI __instance)
        {
            try
            {
                if (!MatchAiOptions.MapOn || __instance == null) return true;
                BattleTeam team = MatchAiAdapters.Safe(() => __instance.BattleTeam);
                Battle battle = MatchAiAdapters.Safe(() => __instance.Battle);
                if (team == null || battle == null) return true;
                BattleTeam enemy = MatchAiAdapters.Safe(() => team.BattleTeamEnemy);
                MapDecision decision = MapAi.Decide(
                    MatchAiAdapters.MapActions(battle, team, enemy),
                    MatchAiAdapters.MapContextFor(team, enemy),
                    AiProfiles.Ordinary.Map);
                if (decision != null && decision.Choice != null)
                {
                    MapBias[team.BattleTeamIndexSelf] = decision;
                    Trace("map team=" + team.BattleTeamIndexSelf +
                          " choice=" + decision.Choice.Id +
                          " kind=" + decision.Choice.Kind +
                          " score=" + decision.Score.ToString("0.0") +
                          " reasons=[" +
                          string.Join(", ", decision.Reasons) + "]");
                }
            }
            catch (Exception ex)
            {
                Trace("map bias failed, vanilla: " + ex.Message);
            }
            return true;
        }

        public static void ApplyCard(Harmony harmony)
        {
            harmony.Patch(
                Require(typeof(AIHelper), "UseCard", typeof(BattleCard)),
                prefix: new HarmonyMethod(
                    typeof(MatchAiHarmonyPatches), nameof(CardPrefix)));
        }

        /// <summary>
        /// Substitute the card the vanilla planner is about to play,
        /// at the execution seam (AIHelper.UseCard). Vanilla phase
        /// machinery, target selection, energy payment and end-turn
        /// handling all stay intact; only the card argument changes,
        /// and only when CardAi's plan (biased by the MapAi decision)
        /// prefers a different legal, affordable card still in hand.
        /// End-turn plans never block UseCard (that could stall the
        /// phase); they only trace.
        /// </summary>
        private static bool CardPrefix(AIHelper __instance,
                                       ref BattleCard card)
        {
            try
            {
                if (!MatchAiOptions.CardsOn) return true;
                if (__instance == null || card == null) return true;
                BattleTeam team = MatchAiAdapters.Safe(() => __instance.BattleTeam);
                if (team == null || team.C_Agent == null ||
                    !team.C_Agent.IsAI) return true;
                Battle battle = MatchAiAdapters.Safe(() => team.Battle);
                if (battle == null) return true;

                List<CardCandidate> candidates =
                    MatchAiAdapters.CardCandidates(team);
                if (candidates.Count == 0) return true;
                ApplyMapBias(team, candidates);
                CardContext ctx = MatchAiAdapters.CardContextFor(team, battle);
                CardPlan plan = CardAi.Plan(
                    candidates, ctx, AiProfiles.Ordinary.Cards);
                if (plan == null || plan.EndTurn || plan.Cards.Count == 0)
                {
                    Trace("card team=" + team.BattleTeamIndexSelf +
                          " plan=end-turn; vanilla card kept");
                    return true;
                }

                CardCandidate preferred = plan.Cards[0];
                string vanillaId = CardInstanceId(card);
                if (preferred.CardId == vanillaId) return true;

                BattleCard replacement = FindHandCard(team, preferred.CardId);
                if (replacement == null) return true;
                int cost = MatchAiAdapters.SafeInt(
                    () => replacement.EnergyCost, int.MaxValue);
                if (cost > ctx.Energy) return true;

                Trace("card team=" + team.BattleTeamIndexSelf +
                      " vanilla=" + vanillaId +
                      " -> ours=" + preferred.CardId +
                      " planScore=" + plan.Score.ToString("0.0") +
                      " planCards=" + plan.Cards.Count);
                card = replacement;
                return true; // vanilla UseCard executes our card
            }
            catch (Exception ex)
            {
                Trace("card substitution failed, vanilla: " + ex.Message);
                return true;
            }
        }

        private static void ApplyMapBias(
            BattleTeam team, List<CardCandidate> candidates)
        {
            if (!MatchAiOptions.MapOn) return;
            MapDecision bias;
            if (!MapBias.TryGetValue(team.BattleTeamIndexSelf, out bias) ||
                bias == null || bias.Choice == null) return;
            foreach (CardCandidate c in candidates)
            {
                switch (bias.Choice.Kind)
                {
                    case MapActionKind.Objective:
                    case MapActionKind.Push:
                        if (c.ComboTags.Contains("move"))
                            c.ObjectiveValue += 30.0;
                        if (c.ComboTags.Contains("fight"))
                            c.ObjectiveValue += 15.0;
                        break;
                    case MapActionKind.Fight:
                        if (c.ComboTags.Contains("fight"))
                            c.ExpectedDamage += 40.0;
                        break;
                    case MapActionKind.Retreat:
                        if (c.ComboTags.Contains("support"))
                            c.ExpectedHeal += 60.0;
                        if (c.ComboTags.Contains("move"))
                            c.SetupValue += 8.0;
                        break;
                    case MapActionKind.Recon:
                        if (c.IsDerived) c.SetupValue += 10.0;
                        break;
                    case MapActionKind.Poke:
                        if (c.ComboTags.Contains("poke"))
                            c.ExpectedDamage += 25.0;
                        break;
                }
            }
        }

        private static string CardInstanceId(BattleCard card)
        {
            string key = MatchAiAdapters.Safe(() => card.Setting.Key) ?? "unknown";
            return key + "#" + MatchAiAdapters.Safe(() => card.Id.ToString());
        }

        private static BattleCard FindHandCard(BattleTeam team, string cardId)
        {
            try
            {
                foreach (BattleCard c in team.C_Cards.HandCards.GetCards())
                    if (c != null && CardInstanceId(c) == cardId) return c;
            }
            catch (Exception) { }
            return null;
        }
    }
}

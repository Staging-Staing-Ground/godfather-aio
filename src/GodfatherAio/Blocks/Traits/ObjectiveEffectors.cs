using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.BattleSystem.CardAI;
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
    /// Phase 5C objective battle hooks: Baron Power, dragon souls, and
    /// the Evelynn recon lamp, driving the Heroes ObjectiveMatchState
    /// model (Baron 15 map rounds, soul unlock at 2 dragon wins, recon
    /// every 15 map rounds / reveal 8 / cost 1).
    ///
    /// Observation: battle behaviour ops (OnKillMonster / OnBossDie /
    /// OnMiniBossDie / OnPioneerSpawn / turn starts) are attached to
    /// every carrier effector we own — role traits, personalities,
    /// settlement/objective statuses, and a hidden tracker status that
    /// TraitsBlock.OnBattleStart applies to every hero. Handlers dedupe
    /// by battle + event signature, so multiple carriers observing the
    /// same event apply it once. Winning team is resolved from event
    /// params when possible and otherwise from deltas of the teams'
    /// StatisticWinFightCountMiniBoss/Boss counters, because the exact
    /// parameter layout of objective ops is undocumented.
    ///
    /// Buffs are unit statuses applied to the winning team's alive
    /// heroes and re-applied on turn start while active (respawns /
    /// heroes dead at unlock). Status lifetime units are assumed to be
    /// map rounds/turns, consistent with Equipment's assumption; the
    /// tracker also removes Baron Power after 15 counted map rounds.
    /// </summary>
    internal static class ObjectiveEffectors
    {
        public const string TrackerKey = "STATUS_AIO_OBJECTIVE_TRACKER";
        public const string BaronPowerKey = "STATUS_AIO_BARON_POWER";
        public const string ReconRevealedKey = "STATUS_AIO_RECON_REVEALED";
        public const string FireStackKey = "STATUS_AIO_SOUL_FIRE_STACK";
        public const string ReconLampCardKey = "CARD_AIO_RECON_LAMP";

        public static string SoulKey(DragonSoulKind kind)
        {
            return "STATUS_AIO_DRAGON_SOUL_" + kind.ToString().ToUpperInvariant();
        }

        private sealed class TeamState
        {
            public ObjectiveMatchState Model;
            public int LastMiniBossWins = -1;
            public int LastBossWins = -1;
            public bool SoulApplied;
        }

        private sealed class BattleState
        {
            public DragonSoulKind SoulKind;
            public int MapRound;
            public readonly Dictionary<Guid, TeamState> Teams =
                new Dictionary<Guid, TeamState>();
            public readonly HashSet<string> Seen = new HashSet<string>();
            public readonly HashSet<int> ReconGrantedRounds = new HashSet<int>();
        }

        private static readonly Dictionary<Guid, BattleState> Battles =
            new Dictionary<Guid, BattleState>();

        // ---- registration ----

        public static void RegisterStatuses(SettingObjectLoadedContext context)
        {
            TraitsCommon.RegisterStatus(context, TrackerKey, "目标追踪",
                StatusTypes.Mechanism, 400, UnitStatusSetting.ShowTypes.Hide,
                fx => Attach(fx));
            TraitsCommon.RegisterStatus(context, BaronPowerKey, "男爵之力",
                StatusTypes.Positive, 401, UnitStatusSetting.ShowTypes.All, fx =>
                {
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.Attack_ExtraAdded, BaronPowerKey, 15f, 1);
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, BaronPowerKey, 10f, 1);
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.MaxHp_ExtraAdded, BaronPowerKey, 150f, 1);
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded, BaronPowerKey, 3f, 1);
                    Attach(fx);
                });
            TraitsCommon.RegisterStatus(context, ReconRevealedKey, "显形",
                StatusTypes.Negative, 402, UnitStatusSetting.ShowTypes.All, fx =>
                {
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityPhysical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(0.10f)));
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.DefenceVulnerabilityMagical_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(0.10f)));
                    fx.AddPropertyAction(
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded,
                        ctx => ctx.AddValue(Value.New(-5f)));
                    Attach(fx);
                });
            TraitsCommon.RegisterStatus(context, FireStackKey, "火龙魂计数",
                StatusTypes.Mechanism, 403, UnitStatusSetting.ShowTypes.Hide, null);

            for (int i = 0; i < Objectives.Souls.Length; i++)
            {
                DragonSoulEntry soul = Objectives.Souls[i];
                string key = SoulKey(soul.Kind);
                DragonSoulKind kind = soul.Kind;
                TraitsCommon.RegisterStatus(context, key, soul.NameZh,
                    StatusTypes.Positive, 410 + i,
                    UnitStatusSetting.ShowTypes.All,
                    fx => WireSoul(fx, key, kind));
            }
        }

        private static void WireSoul(EffectorSettingObject fx, string key, DragonSoulKind kind)
        {
            switch (kind)
            {
                case DragonSoulKind.Chemtech:
                    fx.AddPropertyAction(LogicEntity_Unit.PropertyOpIds.CureMultiplier,
                        ctx =>
                        {
                            LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                            float pct = 1f;
                            try { pct = unit.GetProperty_HpPercentage(); } catch (Exception) { }
                            if (pct < 0.40f) ctx.AddValue(Value.New(0.25f));
                        });
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.Armor_ExtraAdded, key, 10f, 1);
                    break;
                case DragonSoulKind.Earth:
                    PhaseMission(fx, unit =>
                        TraitsCommon.Shield(unit, unit, 60f));
                    break;
                case DragonSoulKind.Fire:
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                        ctx => FireProc(ctx));
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                        ctx => FireProc(ctx));
                    break;
                case DragonSoulKind.Ice:
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnBattleDealDamageAfter,
                        ctx => IceProc(ctx));
                    fx.AddBehaviourMission(
                        LogicEntity_Unit.BehaviourOpIds.OnFightUnitDealDamage,
                        ctx => IceProc(ctx));
                    break;
                case DragonSoulKind.Wind:
                    TraitsCommon.LayerProperty(fx,
                        LogicEntity_Unit.PropertyOpIds.FightSpeed_ExtraAdded, key, 5f, 1);
                    PhaseMission(fx, unit =>
                        EquipmentSystems.ChargeTick(unit, unit.Id, 0, 0, 2));
                    break;
                case DragonSoulKind.Water:
                    PhaseMission(fx, unit => TraitsCommon.Seq(
                        TraitsCommon.Heal(unit, unit, 40f),
                        EquipmentSystems.ChargeTick(unit, unit.Id, 2, 0, 0)));
                    break;
            }
            Attach(fx);
        }

        private static void PhaseMission(EffectorSettingObject fx,
            Func<LogicEntity_Unit, Mission> handler)
        {
            fx.AddBehaviourMission(LogicEntity_Unit.BehaviourOpIds.OnBattleUnitPhaseStart,
                ctx =>
                {
                    LogicEntity_Unit unit = EquipmentSystems.InvokerUnit(ctx);
                    if (unit == null) return TraitsCommon.Empty();
                    try { return handler(unit) ?? TraitsCommon.Empty(); }
                    catch (Exception) { return TraitsCommon.Empty(); }
                });
        }

        private static Mission FireProc(BehaviourOpInvokeContext ctx)
        {
            LogicEntity_Unit hero = TraitsCommon.ResolveHero(ctx);
            if (hero == null) return TraitsCommon.Empty();
            TraitsCommon.DamageInfo dmg = TraitsCommon.ParseDamage(ctx, hero);
            if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                return TraitsCommon.Empty();
            int stacks = EquipmentSystems.StatusLayer(hero, FireStackKey) + 1;
            bool proc = stacks >= 3;
            Mission count = EquipmentSystems.AddStatus(
                hero, FireStackKey, proc ? -2 : 1, 0f, hero.Id);
            if (!proc) return count;
            var missions = new List<Mission>
            {
                count,
                TraitsCommon.Damage(hero, dmg.Other, 0f, 60f),
            };
            foreach (LogicEntity_Unit enemy in EquipmentSystems.NearbyEnemyHeroes(dmg.Other, 1))
                if (enemy.Id != dmg.Other.Id)
                    missions.Add(TraitsCommon.Damage(hero, enemy, 0f, 30f));
            return TraitsCommon.Seq(missions.ToArray());
        }

        private static Mission IceProc(BehaviourOpInvokeContext ctx)
        {
            LogicEntity_Unit hero = TraitsCommon.ResolveHero(ctx);
            if (hero == null) return TraitsCommon.Empty();
            TraitsCommon.DamageInfo dmg = TraitsCommon.ParseDamage(ctx, hero);
            if (dmg.Other == null || dmg.Total <= 0f || dmg.IsIndirect)
                return TraitsCommon.Empty();
            Mission slow = TraitsCommon.Slow(dmg.Other, hero.Id, 1, 2f);
            // Freeze approximation at full slow stacks: vulnerability.
            if (EquipmentSystems.StatusLayer(dmg.Other, EquipmentSystems.SlowKey) >= 2)
                return TraitsCommon.Seq(slow,
                    TraitsCommon.Vulnerability(dmg.Other, hero.Id, 1));
            return slow;
        }

        /// <summary>Recon lamp derived card (cost 1, design §5).</summary>
        public static void RegisterReconCard(SettingObjectLoadedContext context)
        {
            try
            {
                var obj = new BattleCardSettingObject
                {
                    Id = Guid.Parse("a10a0005-7c3d-4e21-9b5a-000000005500"),
                    cardName = "破魅明灯",
                    cardCoverUrl = "Texture/cards/recon_lamp.png",
                    battleCardType = BattleCardTypes.Strategy,
                    battleCardTargetSelectType = BattleCardTargetSelectTypes.Normal,
                    battleCardAIType = CardAICardTypes.Special,
                    cardRangeColorType = BattleCardRangeColorTypes.Blue,
                };
                obj.name = ReconLampCardKey;
                obj.ShowName = ReconLampCardKey;
                obj.excelTable.Add(LogicEntity_BattleCard.PropertyOpIds.Cost,
                    Value.New(Objectives.ReconLampCardCost));
                obj.effector.AddBehaviourMission(
                    LogicEntity_BattleCard.BehaviourOpIds.OnConfirmEffect,
                    ctx => PlayReconLamp(ctx));
                context.AddObject(obj);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Recon lamp card " +
                                 "registration failed: " + ex.Message);
            }
        }

        private static Mission PlayReconLamp(BehaviourOpInvokeContext ctx)
        {
            try
            {
                var card = ctx?.InvokerEntity as LogicEntity_BattleCard;
                LogicEntity_Unit hero = card?.GetProperty_CardHero();
                if (hero == null) return TraitsCommon.Empty();
                LogicEntity_Unit evelynn = FindEvelynn(hero);
                if (evelynn == null)
                {
                    TraitsOptions.TraceLog("Recon lamp played; Evelynn not found.");
                    return TraitsCommon.Empty();
                }
                BattleState state = StateFor(hero.GetProperty_Battle());
                TeamState team = TeamFor(state, SafeTeam(evelynn));
                if (team != null) team.Model.OnReconLampHit();
                Mission clear = EquipmentSystems.RemoveStatus(evelynn, ReconRevealedKey);
                Mission reveal = EquipmentSystems.AddStatus(evelynn, ReconRevealedKey,
                    1, Objectives.ReconLampRevealRounds, hero.Id);
                return TraitsCommon.Seq(clear, reveal,
                    TraitsCommon.Slow(evelynn, hero.Id, 1, 2f));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Recon lamp play failed: " +
                                 ex.Message);
                return TraitsCommon.Empty();
            }
        }

        // ---- battle lifecycle (parent wiring) ----

        /// <summary>Called from TraitsBlock.OnBattleStart. Applies the
        /// hidden tracker status to every hero so objective ops are
        /// observed even if no athlete has a role trait/personality.</summary>
        public static void OnBattleStart(Battle battle)
        {
            if (battle == null || !TraitsOptions.ObjectivesOn) return;
            try
            {
                var battleEntity = battle.Entity as LogicEntity_Battle;
                BattleState state = StateFor(battleEntity);
                TraitsOptions.TraceLog("Objectives: soul=" + state.SoulKind + ".");
                UnitStatusSetting tracker =
                    SettingCenter.GetSetting<UnitStatusSetting>(TrackerKey);
                if (tracker == null || battle.BattleTeams == null) return;
                for (int t = 0; t < Math.Min(2, battle.BattleTeams.Length); t++)
                {
                    BattleTeam team = battle.BattleTeams[t];
                    if (team == null) continue;
                    foreach (Unit unit in team.Heroes)
                    {
                        var hero = unit?.Entity as LogicEntity_Unit;
                        if (hero == null) continue;
                        try
                        {
                            if (EquipmentSystems.StatusLayer(hero, TrackerKey) <= 0)
                                hero.GetBehaviour_DoStatusAddImmediately(tracker, 0f, 1,
                                    Value.Null, Value.Null, Value.Null, Value.Null, hero.Id);
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Objective battle start " +
                                 "failed: " + ex.Message);
            }
        }

        public static void OnBattleExited(Battle battle)
        {
            try
            {
                var battleEntity = battle?.Entity as LogicEntity_Battle;
                if (battleEntity != null) Battles.Remove(battleEntity.Id);
            }
            catch (Exception) { }
        }

        // ---- observation ----

        /// <summary>Attach objective observation missions to a carrier
        /// effector. Safe to attach to many carriers; dedupe inside.</summary>
        public static void Attach(EffectorSettingObject fx)
        {
            if (fx == null) return;
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBattleStart,
                ctx => Observe("start", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnKillMonster,
                ctx => Observe("killmonster", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnMiniBossDie,
                ctx => Observe("miniboss", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBossDie,
                ctx => Observe("boss", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnPioneerSpawn,
                ctx => Observe("pioneer", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBattleTurnStartOne,
                ctx => Observe("turn", ctx));
            fx.AddBehaviourMission(LogicEntity_Battle.BehaviourOpIds.OnBattleEnd,
                ctx => Observe("end", ctx));
        }

        private static Mission Observe(string kind, BehaviourOpInvokeContext ctx)
        {
            try
            {
                if (!TraitsOptions.ObjectivesOn) return TraitsCommon.Empty();
                LogicEntity_Battle battle = ResolveBattle(ctx);
                if (battle == null) return TraitsCommon.Empty();
                BattleState state = StateFor(battle);
                List<LogicEntity_BattleTeam> teams = TeamsOf(battle);
                if (teams.Count == 0) return TraitsCommon.Empty();
                foreach (LogicEntity_BattleTeam team in teams) TeamFor(state, team);

                string signature = kind + ":" + state.MapRound + ":" + ParamSignature(ctx);
                if (kind != "turn" && kind != "start" && state.Seen.Contains(signature))
                    return TraitsCommon.Empty();
                state.Seen.Add(signature);
                if (state.Seen.Count > 1024) state.Seen.Clear();

                switch (kind)
                {
                    case "start":
                        Baseline(state, teams);
                        return TraitsCommon.Empty();
                    case "end":
                        Battles.Remove(battle.Id);
                        return TraitsCommon.Empty();
                    case "turn":
                        return OnTurnStart(battle, state, teams, ctx);
                    case "pioneer":
                        TraitsOptions.TraceLog("Objectives: pioneer spawned.");
                        Baseline(state, teams);
                        return TraitsCommon.Empty();
                    default:
                        return OnObjectiveEvent(kind, battle, state, teams, ctx);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] Objective observe " +
                                 kind + " failed: " + ex.Message);
                return TraitsCommon.Empty();
            }
        }

        private static Mission OnObjectiveEvent(string kind, LogicEntity_Battle battle,
            BattleState state, List<LogicEntity_BattleTeam> teams,
            BehaviourOpInvokeContext ctx)
        {
            var missions = new List<Mission>();
            bool dragon = kind == "miniboss";
            bool baron = kind == "boss";
            if (kind == "killmonster")
            {
                // Classify by the dead unit's type when readable; the
                // win-count deltas below are the fallback either way.
                LogicEntity_Unit dead = TraitsCommon.OtherUnit(ctx, null);
                UnitTypes type = UnitTypes.None;
                try { if (dead != null) type = dead.GetProperty_UnitType(); }
                catch (Exception) { }
                dragon = (type & UnitTypes.Dragon) != 0;
                baron = (type & UnitTypes.Colossus) != 0;
                if (!dragon && !baron)
                {
                    // Unknown monster: only count deltas can tell.
                    dragon = true;
                    baron = true;
                }
            }

            foreach (LogicEntity_BattleTeam team in teams)
            {
                TeamState ts = TeamFor(state, team);
                int mini = SafeCount(() => team.GetProperty_StatisticWinFightCountMiniBoss());
                int boss = SafeCount(() => team.GetProperty_StatisticWinFightCountBoss());
                bool dragonWin = dragon && ts.LastMiniBossWins >= 0 && mini > ts.LastMiniBossWins;
                bool baronWin = baron && ts.LastBossWins >= 0 && boss > ts.LastBossWins;
                // Param-resolved winner when counters have not moved yet
                // (event may fire before statistics update).
                if (!dragonWin && !baronWin && kind != "killmonster")
                {
                    LogicEntity_BattleTeam paramTeam = ParamTeam(ctx, teams);
                    if (paramTeam != null && paramTeam.Id == team.Id)
                    {
                        dragonWin = dragon;
                        baronWin = baron;
                    }
                }
                if (mini >= 0) ts.LastMiniBossWins = mini;
                if (boss >= 0) ts.LastBossWins = boss;

                if (dragonWin && TraitsOptions.DragonSoulsOn)
                {
                    ts.Model.OnDragonWin();
                    TraitsOptions.TraceLog("Objectives: dragon win, team=" + team.Id +
                                           " wins=" + ts.Model.DragonWins + ".");
                    if (ts.Model.SoulUnlocked && !ts.SoulApplied)
                    {
                        ts.SoulApplied = true;
                        missions.Add(ApplyToTeam(battle, team, SoulKey(state.SoulKind), 0f));
                    }
                }
                if (baronWin && TraitsOptions.BaronOn)
                {
                    ts.Model.OnBaronWin();
                    TraitsOptions.TraceLog("Objectives: Baron Power granted, team=" + team.Id + ".");
                    missions.Add(ApplyToTeam(battle, team, BaronPowerKey,
                        Objectives.BaronPowerMapRounds, refresh: true));
                }
            }
            return TraitsCommon.Seq(missions.ToArray());
        }

        private static Mission OnTurnStart(LogicEntity_Battle battle, BattleState state,
            List<LogicEntity_BattleTeam> teams, BehaviourOpInvokeContext ctx)
        {
            // Dedupe multiple carriers within the same map round: the
            // battle round counter is the clock when readable.
            int rounds = -1;
            try { rounds = battle.GetProperty_Rounds(); } catch (Exception) { }
            string turnKey = "turn:" + (rounds >= 0 ? rounds.ToString() : ParamSignature(ctx));
            if (state.Seen.Contains(turnKey)) return TraitsCommon.Empty();
            state.Seen.Add(turnKey);
            state.MapRound = rounds >= 0 ? rounds : state.MapRound + 1;

            var missions = new List<Mission>();
            LogicEntity_Unit evelynn = null;
            foreach (LogicEntity_BattleTeam team in teams)
            {
                TeamState ts = TeamFor(state, team);
                bool lampDue = ts.Model.TickMapRound();
                // Keep model round in sync with the battle clock.
                while (ts.Model.MapRound < state.MapRound) lampDue = ts.Model.TickMapRound() || lampDue;

                if (ts.Model.BaronPowerActive && TraitsOptions.BaronOn)
                    missions.Add(ApplyToTeam(battle, team, BaronPowerKey,
                        ts.Model.BaronPowerRoundsLeft));
                else
                    missions.Add(RemoveFromTeam(battle, team, BaronPowerKey));

                if (ts.SoulApplied && TraitsOptions.DragonSoulsOn)
                    missions.Add(ApplyToTeam(battle, team, SoulKey(state.SoulKind), 0f));
            }

            if (TraitsOptions.ReconLampOn &&
                state.MapRound > 0 &&
                state.MapRound % Objectives.ReconLampEveryMapRounds == 0 &&
                !state.ReconGrantedRounds.Contains(state.MapRound))
            {
                evelynn = FindEvelynnInBattle(battle);
                if (evelynn != null)
                {
                    state.ReconGrantedRounds.Add(state.MapRound);
                    LogicEntity_BattleTeam evelynnTeam = SafeTeam(evelynn);
                    foreach (LogicEntity_BattleTeam team in teams)
                    {
                        if (evelynnTeam != null && team.Id == evelynnTeam.Id) continue;
                        LogicEntity_Unit recipient = FirstAliveHero(battle, team);
                        if (recipient != null)
                            missions.Add(GrantReconLamp(recipient));
                    }
                    TraitsOptions.TraceLog("Objectives: recon lamp granted at round " +
                                           state.MapRound + ".");
                }
            }
            return TraitsCommon.Seq(missions.ToArray());
        }

        private static Mission GrantReconLamp(LogicEntity_Unit recipient)
        {
            try
            {
                LogicEntity_BattleTeam team = recipient.GetProperty_Team();
                BattleCardSetting setting =
                    SettingCenter.GetSetting<BattleCardSetting>(ReconLampCardKey);
                if (team == null || setting == null) return TraitsCommon.Empty();
                return team.GetBehaviour_DoAddNewCardSetHero(setting, recipient,
                    BattleCardStates.Hand, CardLocationTypes.Random,
                    1, false, 0, default(Value), default(Value)) ?? TraitsCommon.Empty();
            }
            catch (Exception) { return TraitsCommon.Empty(); }
        }

        // ---- state / resolution helpers ----

        private static BattleState StateFor(LogicEntity_Battle battle)
        {
            Guid id = battle != null ? battle.Id : Guid.Empty;
            BattleState state;
            if (!Battles.TryGetValue(id, out state))
            {
                // Deterministic per-battle soul selection (seeded model).
                int seed = id.GetHashCode();
                var model = new ObjectiveMatchState(seed);
                state = new BattleState { SoulKind = model.SoulKind };
                Battles[id] = state;
            }
            return state;
        }

        private static TeamState TeamFor(BattleState state, LogicEntity_BattleTeam team)
        {
            if (state == null || team == null) return null;
            TeamState ts;
            if (!state.Teams.TryGetValue(team.Id, out ts))
            {
                ts = new TeamState
                {
                    Model = new ObjectiveMatchState(state.SoulKind.GetHashCode()),
                };
                state.Teams[team.Id] = ts;
            }
            return ts;
        }

        private static void Baseline(BattleState state, List<LogicEntity_BattleTeam> teams)
        {
            foreach (LogicEntity_BattleTeam team in teams)
            {
                TeamState ts = TeamFor(state, team);
                int mini = SafeCount(() => team.GetProperty_StatisticWinFightCountMiniBoss());
                int boss = SafeCount(() => team.GetProperty_StatisticWinFightCountBoss());
                if (ts.LastMiniBossWins < 0 && mini >= 0) ts.LastMiniBossWins = mini;
                if (ts.LastBossWins < 0 && boss >= 0) ts.LastBossWins = boss;
            }
        }

        private static int SafeCount(Func<int> read)
        {
            try { return read(); } catch (Exception) { return -1; }
        }

        private static LogicEntity_Battle ResolveBattle(OpInvokeContext ctx)
        {
            try
            {
                var battle = ctx?.InvokerEntity as LogicEntity_Battle;
                if (battle != null) return battle;
                LogicEntity_Unit hero = TraitsCommon.ResolveHero(ctx);
                if (hero != null) return hero.GetProperty_Battle();
                if (ctx?.ParamList != null)
                {
                    foreach (Value v in ctx.ParamList)
                    {
                        var b = v.AsObj<LogicEntity_Battle>();
                        if (b != null) return b;
                        var team = v.AsObj<LogicEntity_BattleTeam>();
                        if (team != null) return team.GetProperty_Battle();
                        var unit = v.AsObj<LogicEntity_Unit>();
                        if (unit != null) return unit.GetProperty_Battle();
                    }
                }
            }
            catch (Exception) { }
            return null;
        }

        private static List<LogicEntity_BattleTeam> TeamsOf(LogicEntity_Battle battle)
        {
            var result = new List<LogicEntity_BattleTeam>();
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    LogicEntity_BattleTeam team = battle.GetProperty_Team(i);
                    if (team != null) result.Add(team);
                }
            }
            catch (Exception) { }
            return result;
        }

        private static LogicEntity_BattleTeam ParamTeam(OpInvokeContext ctx,
            List<LogicEntity_BattleTeam> teams)
        {
            try
            {
                if (ctx?.ParamList == null) return null;
                foreach (Value v in ctx.ParamList)
                {
                    var team = v.AsObj<LogicEntity_BattleTeam>();
                    if (team != null) return team;
                    var unit = v.AsObj<LogicEntity_Unit>();
                    if (unit != null && TraitsCommon.IsHero(unit))
                        return unit.GetProperty_Team();
                }
            }
            catch (Exception) { }
            return null;
        }

        private static string ParamSignature(OpInvokeContext ctx)
        {
            try
            {
                if (ctx?.ParamList == null) return "";
                var parts = new List<string>();
                foreach (Value v in ctx.ParamList)
                {
                    var unit = v.AsObj<LogicEntity_Unit>();
                    if (unit != null) { parts.Add("u" + unit.Id); continue; }
                    var team = v.AsObj<LogicEntity_BattleTeam>();
                    if (team != null) { parts.Add("t" + team.Id); continue; }
                    if (v.IsNumber) parts.Add("n" + v.AsFloat());
                }
                return string.Join(",", parts.ToArray());
            }
            catch (Exception) { return ""; }
        }

        private static LogicEntity_BattleTeam SafeTeam(LogicEntity_Unit unit)
        {
            try { return unit?.GetProperty_Team(); } catch (Exception) { return null; }
        }

        private static List<LogicEntity_Unit> AliveHeroes(LogicEntity_Battle battle,
            LogicEntity_BattleTeam team)
        {
            var result = new List<LogicEntity_Unit>();
            try
            {
                var values = new List<Value>();
                battle.GetProperty_UnitHeroAliveAll(values);
                foreach (Value v in values)
                {
                    var unit = v.AsObj<LogicEntity_Unit>();
                    if (unit == null) continue;
                    LogicEntity_BattleTeam unitTeam = SafeTeam(unit);
                    if (team == null || (unitTeam != null && unitTeam.Id == team.Id))
                        result.Add(unit);
                }
            }
            catch (Exception) { }
            return result;
        }

        private static LogicEntity_Unit FirstAliveHero(LogicEntity_Battle battle,
            LogicEntity_BattleTeam team)
        {
            List<LogicEntity_Unit> heroes = AliveHeroes(battle, team);
            return heroes.Count > 0 ? heroes[0] : null;
        }

        private static Mission ApplyToTeam(LogicEntity_Battle battle,
            LogicEntity_BattleTeam team, string statusKey, float lifetime,
            bool refresh = false)
        {
            var missions = new List<Mission>();
            foreach (LogicEntity_Unit hero in AliveHeroes(battle, team))
            {
                if (EquipmentSystems.StatusLayer(hero, statusKey) > 0)
                {
                    if (!refresh) continue;
                    missions.Add(EquipmentSystems.RemoveStatus(hero, statusKey));
                }
                missions.Add(EquipmentSystems.AddStatus(hero, statusKey, 1, lifetime, hero.Id));
            }
            return TraitsCommon.Seq(missions.ToArray());
        }

        private static Mission RemoveFromTeam(LogicEntity_Battle battle,
            LogicEntity_BattleTeam team, string statusKey)
        {
            var missions = new List<Mission>();
            foreach (LogicEntity_Unit hero in AliveHeroes(battle, team))
                if (EquipmentSystems.StatusLayer(hero, statusKey) > 0)
                    missions.Add(EquipmentSystems.RemoveStatus(hero, statusKey));
            return TraitsCommon.Seq(missions.ToArray());
        }

        private static bool IsEvelynn(LogicEntity_Unit unit)
        {
            try
            {
                if (unit == null || !TraitsCommon.IsHero(unit)) return false;
                UnitSetting setting = unit.GetProperty_UnitSetting();
                UnitSetting evelynn =
                    SettingCenter.GetSetting<UnitSetting>("AIO_HERO_EVELYNN");
                if (setting != null && evelynn != null &&
                    ReferenceEquals(setting, evelynn)) return true;
                string text = setting != null ? setting.ToString() : "";
                return text.IndexOf("Evelynn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.IndexOf("伊芙琳", StringComparison.Ordinal) >= 0;
            }
            catch (Exception) { return false; }
        }

        private static LogicEntity_Unit FindEvelynn(LogicEntity_Unit fromHero)
        {
            try { return FindEvelynnInBattle(fromHero.GetProperty_Battle()); }
            catch (Exception) { return null; }
        }

        private static LogicEntity_Unit FindEvelynnInBattle(LogicEntity_Battle battle)
        {
            if (battle == null) return null;
            foreach (LogicEntity_BattleTeam team in TeamsOf(battle))
                foreach (LogicEntity_Unit hero in AliveHeroes(battle, team))
                    if (IsEvelynn(hero)) return hero;
            return null;
        }
    }
}

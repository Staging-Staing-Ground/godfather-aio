using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using UnityEngine;
using Utility.MissionSystem;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// Phase 7B agent-swap EXPERIMENT — default OFF
    /// (Content.MatchAI.AgentSwapExperiment). See
    /// docs/matchai-traits-objectives.md §2.3 for the API evidence and
    /// risks. Parent wiring: MatchAiBlock.OnBattleEntered/OnBattleExited
    /// forward here; nothing happens unless Li enables the toggle.
    ///
    /// What it does when enabled: in OnBattleEntered, for each AI team
    /// whose agent script is exactly the vanilla
    /// BattleTeamAgentScriptAI, spawn our subclass
    /// (BattleTeamAgentScript.Spawn&lt;T&gt;()) and install it via the
    /// public BattleTeam.AgentComponent.SetScript. The subclass is
    /// OBSERVE-ONLY: it logs the adapters' model decisions at phase
    /// start/action, then delegates to base (vanilla AIHelper planning
    /// and card play are unchanged). This validates the risky seams —
    /// swap timing vs BP/phase state, pooling/despawn, TurnActionIsEnd,
    /// recorder type checks — without changing any decision.
    ///
    /// Safe-disable rules:
    ///  - Toggle OFF (default): Install is a no-op, zero behaviour change.
    ///  - Player teams and non-vanilla scripts are never touched.
    ///  - Any exception during install rolls back teams already swapped
    ///    in this battle and disables the experiment for the battle.
    ///  - Observe logging is fully guarded; it can never throw into the
    ///    phase coroutine (base call is outside the guard).
    ///  - OnBattleExited restores the original script before despawn so
    ///    AgentComponent.OnDespawn despawns the vanilla script as usual;
    ///    our subclass instance is then despawned explicitly. If restore
    ///    fails, we log and leave the subclass installed (it delegates
    ///    to vanilla behaviour anyway).
    /// Known residual risks for Li's in-game test: original script is
    /// neither despawned nor pooled while swapped out (possible pool
    /// leak if restore is skipped), AIHelper state starts fresh on the
    /// subclass instance, and UI touch-card behaviour runs inside base.
    /// </summary>
    internal sealed class AioAgentScriptAI : BattleTeamAgentScriptAI
    {
        private int _phaseActions;

        public override IEnumerator<YieldCmd> Co_OnTeamPhaseStart()
        {
            Observe("phase-start");
            return base.Co_OnTeamPhaseStart();
        }

        public override IEnumerator<YieldCmd> Co_OnTeamPhaseAction()
        {
            _phaseActions++;
            Observe("phase-action #" + _phaseActions);
            return base.Co_OnTeamPhaseAction();
        }

        public override IEnumerator<YieldCmd> Co_OnTeamPhaseEnd()
        {
            Observe("phase-end");
            return base.Co_OnTeamPhaseEnd();
        }

        private void Observe(string when)
        {
            try
            {
                if (!MatchAiOptions.TraceOn) return;
                BattleTeam team = BattleTeam;
                Battle battle = Battle;
                Debug.Log("[GodfatherAIO][MatchAI][AgentSwap] " + when +
                          " team=" + (team != null
                              ? team.BattleTeamIndexSelf.ToString() : "?") +
                          " turnActionIsEnd=" + SafeTurnActionIsEnd() +
                          " | " + MatchAiAdapters.SummarizeDecisions(battle, team));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] " +
                                 "observe failed (ignored): " + ex.Message);
            }
        }

        private string SafeTurnActionIsEnd()
        {
            try { return TurnActionIsEnd.ToString(); }
            catch (Exception) { return "throws"; }
        }
    }

    internal static class AgentSwapExperiment
    {
        private sealed class SwapRecord
        {
            public BattleTeam Team;
            public BattleTeamAgentScript Original;
            public AioAgentScriptAI Ours;
        }

        private static readonly List<SwapRecord> Swaps =
            new List<SwapRecord>();
        private static Battle _battle;
        private static bool _disabledForBattle;

        public static int ActiveSwaps { get { return Swaps.Count; } }

        /// <summary>Install observe-only subclass on AI teams. No-op
        /// unless the default-OFF toggle is explicitly enabled.</summary>
        public static void OnBattleEntered(Battle battle)
        {
            if (!MatchAiOptions.AgentSwapOn)
            {
                if (MatchAiOptions.TraceOn)
                    Debug.Log("[GodfatherAIO][MatchAI][AgentSwap] toggle OFF; " +
                              "vanilla agent scripts untouched.");
                return;
            }
            if (battle == null) return;
            _battle = battle;
            _disabledForBattle = false;
            try
            {
                foreach (BattleTeam team in battle.BattleTeams)
                {
                    if (team == null || _disabledForBattle) continue;
                    TrySwapTeam(team);
                }
                Debug.Log("[GodfatherAIO][MatchAI][AgentSwap] installed on " +
                          Swaps.Count + " AI team(s); observe-only, " +
                          "decisions remain vanilla.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] install " +
                                 "failed, rolling back: " + ex.Message);
                _disabledForBattle = true;
                RestoreAll("install-failure");
            }
        }

        public static void OnBattleExited(Battle battle)
        {
            if (Swaps.Count == 0) return;
            RestoreAll("battle-exit");
            _battle = null;
            _disabledForBattle = false;
        }

        private static void TrySwapTeam(BattleTeam team)
        {
            try
            {
                BattleTeam.AgentComponent agent = team.C_Agent;
                if (agent == null || !agent.IsAI)
                {
                    Log("team " + team.BattleTeamIndexSelf +
                        ": not AI, skipped.");
                    return;
                }
                BattleTeamAgentScript current = agent.AgentScript;
                if (current == null)
                {
                    Log("team " + team.BattleTeamIndexSelf +
                        ": no agent script yet, skipped (timing?).");
                    return;
                }
                if (current is AioAgentScriptAI)
                {
                    Log("team " + team.BattleTeamIndexSelf +
                        ": already swapped, skipped.");
                    return;
                }
                if (current.GetType() != typeof(BattleTeamAgentScriptAI))
                {
                    Log("team " + team.BattleTeamIndexSelf + ": script is " +
                        current.GetType().Name + ", not vanilla AI; skipped.");
                    return;
                }

                AioAgentScriptAI ours =
                    BattleTeamAgentScript.Spawn<AioAgentScriptAI>();
                if (ours == null)
                {
                    Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] " +
                                     "Spawn returned null; team untouched.");
                    return;
                }
                agent.SetScript(ours);
                if (agent.AgentScript != ours)
                {
                    Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] " +
                                     "SetScript did not take; despawning ours.");
                    SafeDespawn(ours);
                    return;
                }
                Swaps.Add(new SwapRecord
                {
                    Team = team, Original = current, Ours = ours,
                });
                Log("team " + team.BattleTeamIndexSelf +
                    ": swapped vanilla AI -> AioAgentScriptAI (observe-only).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] team " +
                                 "swap failed, experiment disabled for this " +
                                 "battle: " + ex.Message);
                _disabledForBattle = true;
                RestoreAll("team-swap-failure");
            }
        }

        private static void RestoreAll(string why)
        {
            foreach (SwapRecord swap in Swaps)
            {
                try
                {
                    BattleTeam.AgentComponent agent =
                        swap.Team != null ? swap.Team.C_Agent : null;
                    if (agent != null && agent.AgentScript == swap.Ours &&
                        swap.Original != null)
                    {
                        agent.SetScript(swap.Original);
                        Log("restored vanilla agent (" + why + ").");
                    }
                    SafeDespawn(swap.Ours);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] " +
                                     "restore failed (" + why + "), leaving " +
                                     "observe-only subclass installed: " +
                                     ex.Message);
                }
            }
            Swaps.Clear();
        }

        private static void SafeDespawn(BattleTeamAgentScript script)
        {
            try { if (script != null) script.Despawn(); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI][AgentSwap] " +
                                 "despawn failed (ignored): " + ex.Message);
            }
        }

        private static void Log(string message)
        {
            if (MatchAiOptions.TraceOn)
                Debug.Log("[GodfatherAIO][MatchAI][AgentSwap] " + message);
        }
    }
}

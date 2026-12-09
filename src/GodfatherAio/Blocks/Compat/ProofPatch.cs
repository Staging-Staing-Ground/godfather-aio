using System.Reflection;
using GameMain.BattleSystem.Preparation.BanPick;
using HarmonyLib;
using UnityEngine;

namespace GodfatherAio.Blocks.Compat
{
    /// <summary>
    /// Proof patch (PATCHES.md #1): logging-only postfix on the
    /// draft AI entry point. Validates end-to-end that Harmony
    /// loads, patches, and fires in this game, on the exact seam
    /// future MatchAI draft substitution will use — with zero
    /// behaviour change. Co_Action is an iterator method, so the
    /// postfix runs when the coroutine is created, not per yield.
    /// Logging is throttled (first 5, then every 50th).
    /// </summary>
    internal static class ProofPatch
    {
        private static int _count;

        public static void Apply(Harmony harmony)
        {
            MethodInfo target = AccessTools.Method(
                typeof(AgentAI), "Co_Action",
                new[] { typeof(DataAction) });
            if (target == null)
                throw new System.MissingMethodException(
                    "AgentAI.Co_Action(DataAction) not found");
            harmony.Patch(
                target,
                postfix: new HarmonyMethod(
                    typeof(ProofPatch), nameof(Postfix)));
        }

        private static void Postfix()
        {
            try
            {
                _count++;
                if (_count <= 5 || _count % 50 == 0)
                    Debug.Log("[GodfatherAIO][Compat][Proof] " +
                              "AgentAI.Co_Action entered (#" +
                              _count + "); Harmony patching works.");
            }
            catch
            {
                // Logging must never break the draft.
            }
        }
    }
}

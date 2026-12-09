using System;
using System.Collections.Generic;
using GodfatherAio.Blocks.Compat.HeroHooks;
using GodfatherAio.Blocks.MatchAI;
using HarmonyLib;
using Mod;
using UnityEngine;

namespace GodfatherAio.Blocks.Compat
{
    /// <summary>
    /// Harmony compat layer (Li approved including Harmony,
    /// 2026-12-10). This is the ONLY place in the mod that patches
    /// game methods; every patch is registered here, individually
    /// toggleable under Content.Compat.* (default ON), documented in
    /// PATCHES.md, and fail-soft: a patch that fails to apply (game
    /// update changed the target, Harmony load issue, ...) disables
    /// only itself and logs — it never crashes the mod or the game,
    /// and the official-API behaviour remains as fallback.
    ///
    /// No transpilers by default; prefix/postfix only. A transpiler
    /// requires a justification entry in PATCHES.md first.
    ///
    /// Harmony binary: official pardeike/Harmony v2.4.3 release,
    /// net472 fat build (MonoMod/Cecil merged), MIT licensed.
    /// Provenance + hashes: third-party/harmony/PROVENANCE.md.
    /// The Harmony DLL bundled in any reference mod is never used.
    /// </summary>
    internal static class CompatBlock
    {
        public const string HarmonyId = "li.godfather-aio.compat";
        public const string ProofPatchLoggingKey =
            "Content.Compat.ProofPatchLogging";

        private static Harmony _harmony;
        private static bool _initialised;
        private static readonly List<string> Applied = new List<string>();
        private static readonly List<string> Failed = new List<string>();
        private static readonly List<string> Skipped = new List<string>();

        internal sealed class PatchDef
        {
            public string Id;
            public string ToggleKey;
            public string Target;
            public Action<Harmony> Apply;
            /// <summary>True only for toggles owned by CompatBlock.
            /// MatchAI and HeroHooks entries reuse keys registered by
            /// their own options classes; re-registering them here
            /// would duplicate the option (interface mismatch resolved
            /// in the Phase 9 merge).</summary>
            public bool RegisterToggle;
        }

        /// <summary>Every Harmony patch in the mod. Adding a patch =
        /// one entry here + one PATCHES.md section + one toggle.</summary>
        private static readonly PatchDef[] Patches = BuildPatches();

        private static PatchDef[] BuildPatches()
        {
            var list = new List<PatchDef>
            {
                new PatchDef
                {
                    Id = "compat.proof.draft-ai-logging",
                    ToggleKey = ProofPatchLoggingKey,
                    Target = "AgentAI.Co_Action(DataAction) postfix (logging only)",
                    Apply = ProofPatch.Apply,
                    RegisterToggle = true,
                },
            };
            // MatchAI choice substitution (PATCHES.md #2-6): toggles
            // are the existing Content.MatchAI.* keys, already
            // registered by MatchAiOptions; patch bodies also check
            // their submodule toggles.
            foreach (MatchAiPatchRegistration.Entry e in
                     MatchAiPatchRegistration.All)
            {
                list.Add(new PatchDef
                {
                    Id = e.Id,
                    ToggleKey = e.ToggleKey,
                    Target = e.Target,
                    Apply = e.Apply,
                    RegisterToggle = false,
                });
            }
            // HeroHooks (PATCHES-hero.md): one registry entry gated
            // by its master toggle; RegisterAll applies each of the
            // five hook groups under its own sub-toggle, fail-soft.
            // Its six keys are registered by HeroHooksBlock.OnModInit.
            list.Add(new PatchDef
            {
                Id = "compat.hero-hooks",
                ToggleKey = HeroHooksOptions.Enabled,
                Target = "BattleCard.GetCost / Unit.DataComponent." +
                         "SetHpTakeDamage / SetCoord / HeroEquipment." +
                         "Co_EnableEquipment / BattleCard.SetUsingCost",
                Apply = HeroHooksBlock.RegisterAll,
                RegisterToggle = false,
            });
            return list.ToArray();
        }

        /// <summary>
        /// Parent wiring: call AFTER MatchAiBlock.OnModInit (which
        /// registers the Content.Compat group + existing toggles);
        /// this registers the per-patch toggles and applies patches.
        /// Safe to call once; repeat calls are no-ops.
        /// </summary>
        public static void OnModInit(ModInitContext context)
        {
            if (_initialised) return;
            _initialised = true;
            try
            {
                if (context != null)
                {
                    // Group Content.Compat already added by
                    // MatchAiOptions.Register; only add our keys.
                    foreach (PatchDef p in Patches)
                        if (p.RegisterToggle)
                            context.AddBoolOption(p.ToggleKey, true);
                    // HeroHooks registers its own six
                    // Content.Compat.HeroHooks.* keys (default ON).
                    HeroHooksBlock.OnModInit(context);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Compat] option " +
                                 "registration failed: " + ex.Message);
            }

            if (!MatchAiOptions.CompatOn(MatchAiOptions.CompatEnabled))
            {
                Debug.Log("[GodfatherAIO][Compat] master toggle off; " +
                          "no Harmony patches applied.");
                return;
            }

            try
            {
                _harmony = new Harmony(HarmonyId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Compat] Harmony init " +
                                 "failed, compat patches disabled: " +
                                 ex.Message);
                return;
            }

            foreach (PatchDef p in Patches)
            {
                if (!MatchAiOptions.CompatOn(p.ToggleKey))
                {
                    Skipped.Add(p.Id);
                    Debug.Log("[GodfatherAIO][Compat] patch skipped " +
                              "(toggle off): " + p.Id);
                    continue;
                }
                try
                {
                    p.Apply(_harmony);
                    Applied.Add(p.Id);
                    Debug.Log("[GodfatherAIO][Compat] patch applied: " +
                              p.Id + " -> " + p.Target);
                }
                catch (Exception ex)
                {
                    Failed.Add(p.Id);
                    Debug.LogWarning("[GodfatherAIO][Compat] patch " +
                                     "FAILED (disabled, fallback " +
                                     "behaviour kept): " + p.Id + " — " +
                                     ex.Message);
                }
            }

            Debug.Log("[GodfatherAIO][Compat] Harmony " + HarmonyId +
                      ": " + Applied.Count + " applied, " +
                      Skipped.Count + " skipped, " + Failed.Count +
                      " failed.");
        }

        /// <summary>Remove all our patches (e.g. mod disable).</summary>
        public static void UnpatchAll()
        {
            try
            {
                if (_harmony != null) _harmony.UnpatchAll(HarmonyId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Compat] UnpatchAll " +
                                 "failed: " + ex.Message);
            }
            Applied.Clear();
        }

        public static bool IsApplied(string patchId)
        {
            return Applied.Contains(patchId);
        }
    }
}

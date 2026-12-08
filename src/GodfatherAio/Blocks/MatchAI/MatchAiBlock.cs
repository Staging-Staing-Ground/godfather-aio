using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.Procedure;
using Mod;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// Phase 4D facade — Match AI decision models + compat separation.
    /// Standalone: parent wiring is two calls (OnModInit +
    /// OnSettingObjectLoaded); no script/options/build changes here.
    ///
    /// What runs on the official API today:
    /// - Options/toggles for Draft/Items/Cards/Map/Trace (default ON).
    /// - Draft profile applied as *multipliers* on the game's own
    ///   BanPickAISettingObject weights (data retune, no agent swap).
    /// - Pure decision models (DraftAi/ItemAi/CardAi/MapAi) + self-tests,
    ///   ready for a future Compat hook to call.
    /// What does NOT run: substituting AgentAI / BattleTeamAgentScriptAI
    /// decisions. The official mod surface (ModScrptBase callbacks +
    /// SettingObjectLoadedContext Add/Get/RemoveObject + effector
    /// missions) has no AI-agent registration point; that boundary is
    /// documented in docs/matchai-traits-objectives.md. No Harmony,
    /// network, process, reflection, or P/Invoke anywhere in this block.
    /// </summary>
    internal static class MatchAiBlock
    {
        private static readonly HashSet<Guid> AppliedDraftSettings =
            new HashSet<Guid>();

        public static void OnModInit(ModInitContext context)
        {
            MatchAiOptions.Register(context);
            List<string> errors = ValidateAll();
            if (errors.Count == 0)
            {
                Debug.Log("[GodfatherAIO][MatchAI] Phase 4D profiles valid: " +
                          AiProfiles.All.Length + " profile sets, " +
                          CompatFixes.All.Length + " compat fixes. Self-tests: " +
                          (MatchAiSelfTests.Run() ? "pass" : "FAIL") + ".");
            }
            else
            {
                foreach (string error in errors)
                    Debug.LogWarning("[GodfatherAIO][MatchAI] Registry error: " + error);
            }
        }

        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (context == null) return;
            try
            {
                if (MatchAiOptions.DraftOn)
                    ApplyDraftProfile(context, AiProfiles.Ordinary.Draft);
                // Items/Cards/Map have no official decision hook to apply
                // to yet; their models are exercised by self-tests and
                // consumed via data (equip weights / card AI types) by
                // the content blocks. See README.md.
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI] Registration failed: " +
                                 ex.Message);
            }
        }

        /// <summary>Phase 7B: agent-swap experiment install. No-op unless
        /// Content.MatchAI.AgentSwapExperiment (default OFF) is enabled.
        /// Parent wiring: call from GodfatherAioScript.OnBattleEntered.</summary>
        public static void OnBattleEntered(Battle battle)
        {
            try { AgentSwapExperiment.OnBattleEntered(battle); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI] AgentSwap enter " +
                                 "failed (ignored): " + ex.Message);
            }
        }

        /// <summary>Phase 7B: restore vanilla agent scripts.
        /// Parent wiring: call from GodfatherAioScript.OnBattleExited.</summary>
        public static void OnBattleExited(Battle battle)
        {
            try { AgentSwapExperiment.OnBattleExited(battle); }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI] AgentSwap exit " +
                                 "failed (ignored): " + ex.Message);
            }
        }

        public static List<string> ValidateAll()
        {
            var errors = new List<string>();
            errors.AddRange(AiProfiles.Validate());
            errors.AddRange(CompatFixes.Validate());
            return errors;
        }

        /// <summary>
        /// Retune vanilla draft AI by scaling its existing weights toward
        /// our profile, rather than overwriting tuned magnitudes with
        /// ours. Ordinary profile = factor 1.0 (no change); Hell-leaning
        /// factors come from the profile ratios. Idempotent per setting
        /// object so a double OnSettingObjectLoaded cannot compound.
        /// Returns how many setting objects were retuned.
        /// </summary>
        public static int ApplyDraftProfile(SettingObjectLoadedContext context,
                                            DraftProfile profile)
        {
            if (context == null || profile == null) return 0;
            DraftProfile baseProfile = AiProfiles.Ordinary.Draft;
            float banMastery = Ratio(profile.BanMasteryWeight,
                                     baseProfile.BanMasteryWeight);
            float banCounter = Ratio(profile.BanCounterWeight,
                                     baseProfile.BanCounterWeight);
            float pickMastery = Ratio(profile.PickMasteryWeight,
                                      baseProfile.PickMasteryWeight);
            float pickCounter = Ratio(profile.PickCounterWeight,
                                      baseProfile.PickCounterWeight);
            float core = Ratio(profile.CoreHeroWeight,
                               baseProfile.CoreHeroWeight);

            int count = 0;
            foreach (BanPickAISettingObject s in
                     context.GetObjects<BanPickAISettingObject>())
            {
                if (s == null || !AppliedDraftSettings.Add(s.Id)) continue;
                s.banMaxMasteryLevelWeight *= banMastery;
                s.banSecondLevelWeight *= banMastery;
                s.pickMaxMasteryLevelWeight *= pickMastery;
                s.pickSecondLevelWeight *= pickMastery;
                s.coreHeroFactor *= core;
                // Relationship dictionaries: scale restraint (counter)
                // entries only; synergy/rejection keep vanilla tuning.
                ScaleRelation(s.banHeroRelationshipFac, banCounter);
                ScaleRelation(s.pickHeroRelationshipFac, pickCounter);
                ScaleRelation(s.pickEnemySelectedHeroRelationshipFac, pickCounter);
                count++;
            }
            if (MatchAiOptions.TraceOn)
                Debug.Log("[GodfatherAIO][MatchAI] Draft profile '" + profile.Id +
                          "' applied to " + count + " BanPickAI setting(s).");
            return count;
        }

        private static float Ratio(double value, double baseValue)
        {
            if (baseValue == 0) return 1f;
            double r = value / baseValue;
            if (r < 0.25) r = 0.25;
            if (r > 4.0) r = 4.0;
            return (float)r;
        }

        private static void ScaleRelation(
            Utility.Serializable.SerializableDictionary<
                GameMain.UnitSystem.HeroBPRelationTypes, float> dict,
            float factor)
        {
            if (dict == null || Math.Abs(factor - 1f) < 1e-6f) return;
            var keys = new List<GameMain.UnitSystem.HeroBPRelationTypes>(dict.Keys);
            foreach (GameMain.UnitSystem.HeroBPRelationTypes k in keys)
            {
                string name = k.ToString();
                if (name.StartsWith("Restraint", StringComparison.Ordinal))
                    dict[k] = dict[k] * factor;
            }
        }
    }
}

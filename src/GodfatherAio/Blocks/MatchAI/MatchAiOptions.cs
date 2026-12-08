using Mod;
using UnityEngine;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// Phase 4D option keys. Standalone like HeroesOptions: parent wiring
    /// only calls MatchAiBlock.OnModInit / OnSettingObjectLoaded.
    /// Every toggle defaults ON (user rule) EXCEPT
    /// AgentSwapExperiment (Phase 7B): it swaps the AI agent script
    /// subclass in live battles, so it defaults OFF and must be opted
    /// into explicitly for in-game testing. Submodule toggles are
    /// independent; compatibility fixes are deliberately NOT under
    /// Content.MatchAI (design-merged-content.md §6): turning Match AI
    /// off must never turn damage-classification etc. off.
    /// </summary>
    internal static class MatchAiOptions
    {
        public const string Enabled = "Content.MatchAI.Enabled";
        public const string Draft = "Content.MatchAI.Draft";
        public const string Items = "Content.MatchAI.Items";
        public const string Cards = "Content.MatchAI.Cards";
        public const string Map = "Content.MatchAI.Map";
        public const string Trace = "Content.MatchAI.Trace";
        /// <summary>Phase 7B experiment, default OFF (see class remarks).</summary>
        public const string AgentSwapExperiment =
            "Content.MatchAI.AgentSwapExperiment";

        // Separate tree on purpose (compat separation).
        public const string CompatEnabled = "Content.Compat.Enabled";
        public const string CompatDamageClassification =
            "Content.Compat.DamageClassification";
        public const string CompatDraftPoolFilter =
            "Content.Compat.DraftPoolFilter";
        public const string CompatCardCostPipeline =
            "Content.Compat.CardCostPipeline";

        private static ModInitContext _context;

        public static void Register(ModInitContext context)
        {
            _context = context;
            if (context == null)
            {
                Debug.LogWarning("[GodfatherAIO][MatchAI] ModInitContext is null; " +
                                 "options not registered, defaults will be used " +
                                 "(all ON except AgentSwapExperiment OFF).");
                return;
            }

            context.AddGroup("Content.MatchAI");
            context.AddBoolOption(Enabled, true);
            context.AddBoolOption(Draft, true);
            context.AddBoolOption(Items, true);
            context.AddBoolOption(Cards, true);
            context.AddBoolOption(Map, true);
            context.AddBoolOption(Trace, true);
            context.AddBoolOption(AgentSwapExperiment, false);

            context.AddGroup("Content.Compat");
            context.AddBoolOption(CompatEnabled, true);
            context.AddBoolOption(CompatDamageClassification, true);
            context.AddBoolOption(CompatDraftPoolFilter, true);
            context.AddBoolOption(CompatCardCostPipeline, true);
        }

        /// <summary>Bool option read; falls back to ON before registration.</summary>
        public static bool Get(string key)
        {
            return _context == null || _context.GetBoolOption(key);
        }

        /// <summary>Bool option read with explicit pre-registration
        /// default. AgentSwapExperiment must use this: Get() would
        /// wrongly fall back to ON for it.</summary>
        public static bool Get(string key, bool defaultValue)
        {
            return _context == null ? defaultValue
                                    : _context.GetBoolOption(key);
        }

        /// <summary>Agent-swap experiment: OFF unless explicitly enabled
        /// (and Match AI master toggle on).</summary>
        public static bool AgentSwapOn
        {
            get { return Get(Enabled) && Get(AgentSwapExperiment, false); }
        }

        public static bool DraftOn { get { return Get(Enabled) && Get(Draft); } }
        public static bool ItemsOn { get { return Get(Enabled) && Get(Items); } }
        public static bool CardsOn { get { return Get(Enabled) && Get(Cards); } }
        public static bool MapOn { get { return Get(Enabled) && Get(Map); } }
        public static bool TraceOn { get { return Get(Enabled) && Get(Trace); } }

        /// <summary>Compat is independent of the MatchAI master toggle.</summary>
        public static bool CompatOn(string key)
        {
            return Get(CompatEnabled) && Get(key);
        }
    }
}

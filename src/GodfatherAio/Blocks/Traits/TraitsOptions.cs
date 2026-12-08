using GodfatherAio.Blocks.Heroes;
using Mod;
using UnityEngine;

namespace GodfatherAio.Blocks.Traits
{
    /// <summary>
    /// Phase 5C option keys. The master/per-role/per-objective toggles are
    /// already registered by HeroesOptions (Content.RoleTraits.*,
    /// Content.CareerPersonalities.Enabled, Content.Objectives.*) and are
    /// reused here — re-registering the same keys would be a duplicate.
    /// This class only adds the effector-layer switches, all default ON
    /// (user rule). Effective state = Heroes toggle AND effector toggle,
    /// so turning either layer off on a new run disables the content.
    /// Parent wiring: HeroesBlock.OnModInit first, then
    /// TraitsBlock.OnModInit.
    /// </summary>
    internal static class TraitsOptions
    {
        public const string Enabled = "Content.TraitsEffectors.Enabled";
        public const string RoleTraits = "Content.TraitsEffectors.RoleTraits";
        public const string Personalities = "Content.TraitsEffectors.Personalities";
        public const string Objectives = "Content.TraitsEffectors.Objectives";
        public const string ReconLamp = "Content.TraitsEffectors.ReconLamp";
        public const string Trace = "Content.TraitsEffectors.Trace";

        private static ModInitContext _context;

        public static void Register(ModInitContext context)
        {
            _context = context;
            if (context == null)
            {
                Debug.LogWarning("[GodfatherAIO][Traits] ModInitContext is null; " +
                                 "options not registered, defaults (all ON) will be used.");
                return;
            }

            context.AddGroup("Content.TraitsEffectors");
            context.AddBoolOption(Enabled, true);
            context.AddBoolOption(RoleTraits, true);
            context.AddBoolOption(Personalities, true);
            context.AddBoolOption(Objectives, true);
            context.AddBoolOption(ReconLamp, true);
            context.AddBoolOption(Trace, true);
        }

        /// <summary>Bool option read; falls back to ON before registration.</summary>
        public static bool Get(string key)
        {
            return _context == null || _context.GetBoolOption(key);
        }

        public static bool RoleTraitsOn(string roleSlug)
        {
            return Get(Enabled) && Get(RoleTraits) &&
                   HeroesOptions.Get(HeroesOptions.RoleTraitsEnabled) &&
                   HeroesOptions.Get(HeroesOptions.RoleTraitToggle(roleSlug));
        }

        public static bool PersonalitiesOn
        {
            get
            {
                return Get(Enabled) && Get(Personalities) &&
                       HeroesOptions.Get(HeroesOptions.PersonalitiesEnabled);
            }
        }

        public static bool ObjectivesOn
        {
            get
            {
                return Get(Enabled) && Get(Objectives) &&
                       HeroesOptions.Get(HeroesOptions.ObjectivesEnabled);
            }
        }

        public static bool BaronOn
        {
            get { return ObjectivesOn && HeroesOptions.Get(HeroesOptions.BaronEnabled); }
        }

        public static bool DragonSoulsOn
        {
            get { return ObjectivesOn && HeroesOptions.Get(HeroesOptions.DragonSoulsEnabled); }
        }

        public static bool ReconLampOn
        {
            get { return ObjectivesOn && Get(ReconLamp); }
        }

        public static bool TraceOn
        {
            get { return Get(Enabled) && Get(Trace); }
        }

        public static void TraceLog(string message)
        {
            if (TraceOn) Debug.Log("[GodfatherAIO][Traits] " + message);
        }
    }
}

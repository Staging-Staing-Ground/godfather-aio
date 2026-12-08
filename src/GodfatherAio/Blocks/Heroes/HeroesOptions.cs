using Mod;
using UnityEngine;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Phase 3B option keys. Standalone on purpose: the parent wiring only
    /// has to call <see cref="HeroesBlock.OnModInit"/> once; nothing in
    /// AioOptions.cs needs to change. Every toggle defaults ON (user rule).
    /// Content toggles apply on a new run / restart (registration time).
    /// </summary>
    internal static class HeroesOptions
    {
        public const string HeroesEnabled = "Content.Heroes.Enabled";
        public const string RoleTraitsEnabled = "Content.RoleTraits.Enabled";
        public const string PersonalitiesEnabled = "Content.CareerPersonalities.Enabled";
        public const string ObjectivesEnabled = "Content.Objectives.Enabled";
        public const string BaronEnabled = "Content.Objectives.Baron";
        public const string DragonSoulsEnabled = "Content.Objectives.DragonSouls";

        public static string HeroToggle(string slug)
        {
            return "Content.Heroes." + slug;
        }

        public static string RoleTraitToggle(string roleSlug)
        {
            return "Content.RoleTraits." + roleSlug;
        }

        private static ModInitContext _context;

        public static void Register(ModInitContext context)
        {
            _context = context;
            if (context == null)
            {
                Debug.LogWarning("[GodfatherAIO][Heroes] ModInitContext is null; " +
                                 "options not registered, defaults (all ON) will be used.");
                return;
            }

            context.AddGroup("Content.Heroes");
            context.AddBoolOption(HeroesEnabled, true);
            foreach (HeroEntry hero in HeroRegistry.All)
            {
                context.AddBoolOption(HeroToggle(hero.Slug), true);
            }

            context.AddGroup("Content.RoleTraits");
            context.AddBoolOption(RoleTraitsEnabled, true);
            foreach (string role in RoleTraitRegistry.RoleSlugs)
            {
                context.AddBoolOption(RoleTraitToggle(role), true);
            }

            context.AddGroup("Content.CareerPersonalities");
            context.AddBoolOption(PersonalitiesEnabled, true);

            context.AddGroup("Content.Objectives");
            context.AddBoolOption(ObjectivesEnabled, true);
            context.AddBoolOption(BaronEnabled, true);
            context.AddBoolOption(DragonSoulsEnabled, true);
        }

        /// <summary>Bool option read; falls back to ON before registration.</summary>
        public static bool Get(string key)
        {
            return _context == null || _context.GetBoolOption(key);
        }

        public static bool HeroOn(string slug)
        {
            return Get(HeroesEnabled) && Get(HeroToggle(slug));
        }
    }
}

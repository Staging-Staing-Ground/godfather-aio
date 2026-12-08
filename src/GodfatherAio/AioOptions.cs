using Mod;
using UnityEngine;

namespace GodfatherAio
{
    /// <summary>
    /// Option keys + registration. Every toggle defaults ON.
    /// Keys are namespaced ("Block.Feature") to avoid colliding with
    /// other mods' bare keys. Localization lives in
    /// Localization/{Chinese,English}/ModOptions.json under the mod name.
    /// </summary>
    internal static class AioOptions
    {
        // Medal limit block
        public const string MedalLimitEnabled = "MedalLimit.Enabled";
        public const string MedalUnlimitedSlots = "MedalLimit.UnlimitedSlots";
        public const string MedalAutoEquipAll = "MedalLimit.AutoEquipAll";

        // Hell custom team block
        public const string HellCustomTeamEnabled = "HellCustomTeam.Enabled";

        // Team forever block
        public const string TeamForeverEnabled = "TeamForever.Enabled";
        public const string TeamForeverLongage = "TeamForever.Longage";
        public const string TeamForeverHeroAdaption = "TeamForever.HeroAdaption";
        public const string TeamForeverPrimeSetLimit = "TeamForever.PrimeSetLimit";
        public const string TeamForeverPotentialRank = "TeamForever.PotentialRank";
        public const string TeamForeverHeroPool = "TeamForever.HeroPool";

        // Anti-AI cheat block
        public const string AntiAiCheatEnabled = "AntiAiCheat.Enabled";

        // Equipment block (merged LoL item set)
        public const string EquipmentEnabled = "Equipment.Enabled";
        public const string EquipmentAddImmediately = "Equipment.AddImmediately";
        public const string EquipmentAllowAIUse = "Equipment.AllowAIUse";
        public const string EquipmentGrievousWounds = "Equipment.GrievousWounds";
        public const string EquipmentPenetration = "Equipment.Penetration";
        public const string EquipmentExecute = "Equipment.Execute";
        public const string EquipmentRevive = "Equipment.Revive";
        public const string EquipmentMana = "Equipment.Mana";
        public const string EquipmentAbilityHaste = "Equipment.AbilityHaste";
        public const string EquipmentMoveSpeed = "Equipment.MoveSpeed";
        public const string EquipmentStacking = "Equipment.Stacking";
        public const string EquipmentSupportActive = "Equipment.SupportActive";

        // Live Reactions block (现场弹幕). All booleans default ON,
        // including RivalFans. Density/opacity/volumes are integer range
        // (slider) options: ModInitContext.AddRangeOption is int-only, so
        // opacity/volumes are stored as percents.
        public const string LiveEnabled = "LiveReactions.Enabled";
        public const string LiveDanmaku = "LiveReactions.Danmaku";
        public const string LiveRivalFans = "LiveReactions.RivalFans";
        public const string LiveHeadlines = "LiveReactions.Headlines";
        public const string LivePostmatchChat = "LiveReactions.PostmatchChat";
        public const string LiveCommentary = "LiveReactions.Commentary";
        public const string LiveInterviews = "LiveReactions.Interviews";
        public const string LiveEventEffects = "LiveReactions.EventEffects";
        public const string LiveKillFx = "LiveReactions.KillFx";
        public const string LiveBountyAura = "LiveReactions.BountyAura";
        public const string LiveCrowdAudio = "LiveReactions.CrowdAudio";
        public const string LiveMatchMusic = "LiveReactions.MatchMusic";
        public const string LiveDensity = "LiveReactions.Density";               // 2..8, default 4 (snapped 2/4/8)
        public const string LiveOpacityPercent = "LiveReactions.OpacityPercent"; // 20..100, default 100
        public const string LiveCrowdVolumePercent = "LiveReactions.CrowdVolumePercent"; // 0..100
        public const string LiveMusicVolumePercent = "LiveReactions.MusicVolumePercent"; // 0..100

        private static ModInitContext _context;

        /// <summary>
        /// Absolute path of this mod's folder (ModCenter.Mod.Dir), captured
        /// at registration. Null if context/mod was unavailable; the Live
        /// block then safe-disables instead of guessing a path.
        /// </summary>
        public static string ModFolderPath { get; private set; }

        public static void Register(ModInitContext context)
        {
            _context = context;
            try
            {
                ModFolderPath = context?.Mod?.Dir?.FullName;
            }
            catch (System.Exception)
            {
                ModFolderPath = null;
            }
            if (context == null)
            {
                Debug.LogWarning("[GodfatherAIO] ModInitContext is null; options not registered, defaults (all ON) will be used.");
                return;
            }

            context.AddGroup("MedalLimit");
            context.AddBoolOption(MedalLimitEnabled, true);
            context.AddBoolOption(MedalUnlimitedSlots, true);
            context.AddBoolOption(MedalAutoEquipAll, true);

            context.AddGroup("HellCustomTeam");
            context.AddBoolOption(HellCustomTeamEnabled, true);

            context.AddGroup("TeamForever");
            context.AddBoolOption(TeamForeverEnabled, true);
            context.AddBoolOption(TeamForeverLongage, true);
            context.AddBoolOption(TeamForeverHeroAdaption, true);
            context.AddBoolOption(TeamForeverPrimeSetLimit, true);
            context.AddBoolOption(TeamForeverPotentialRank, true);
            context.AddBoolOption(TeamForeverHeroPool, true);

            context.AddGroup("AntiAiCheat");
            context.AddBoolOption(AntiAiCheatEnabled, true);

            context.AddGroup("Equipment");
            context.AddBoolOption(EquipmentEnabled, true);
            context.AddBoolOption(EquipmentAddImmediately, true);
            context.AddBoolOption(EquipmentAllowAIUse, true);
            context.AddBoolOption(EquipmentGrievousWounds, true);
            context.AddBoolOption(EquipmentPenetration, true);
            context.AddBoolOption(EquipmentExecute, true);
            context.AddBoolOption(EquipmentRevive, true);
            context.AddBoolOption(EquipmentMana, true);
            context.AddBoolOption(EquipmentAbilityHaste, true);
            context.AddBoolOption(EquipmentMoveSpeed, true);
            context.AddBoolOption(EquipmentStacking, true);
            context.AddBoolOption(EquipmentSupportActive, true);

            context.AddGroup("LiveReactions");
            context.AddBoolOption(LiveEnabled, true);
            context.AddBoolOption(LiveDanmaku, true);
            context.AddBoolOption(LiveRivalFans, true);
            context.AddBoolOption(LiveHeadlines, true);
            context.AddBoolOption(LivePostmatchChat, true);
            context.AddRangeOption(LiveDensity, 2, 8, 4);
            context.AddRangeOption(LiveOpacityPercent, 20, 100, 100);

            context.AddGroup("LiveReactionsContent");
            context.AddBoolOption(LiveCommentary, true);
            context.AddBoolOption(LiveInterviews, true);

            context.AddGroup("LiveReactionsEffects");
            context.AddBoolOption(LiveEventEffects, true);
            context.AddBoolOption(LiveKillFx, true);
            context.AddBoolOption(LiveBountyAura, true);
            context.AddBoolOption(LiveCrowdAudio, true);
            context.AddBoolOption(LiveMatchMusic, true);
            context.AddRangeOption(LiveCrowdVolumePercent, 0, 100, 100);
            context.AddRangeOption(LiveMusicVolumePercent, 0, 100, 100);
        }

        /// <summary>
        /// Reads a bool option. If options were never registered (unexpected
        /// hook order), falls back to the default: ON.
        /// </summary>
        public static bool Get(string key)
        {
            if (_context == null)
            {
                return true;
            }
            return _context.GetBoolOption(key);
        }

        /// <summary>
        /// Reads an integer range (slider) option, falling back to
        /// <paramref name="defaultValue"/> when options were never
        /// registered. Note GetRangeProperty is the API's spelling.
        /// </summary>
        public static int GetRange(string key, int defaultValue)
        {
            if (_context == null)
            {
                return defaultValue;
            }
            try
            {
                return _context.GetRangeProperty(key);
            }
            catch (System.Exception)
            {
                return defaultValue;
            }
        }
    }
}

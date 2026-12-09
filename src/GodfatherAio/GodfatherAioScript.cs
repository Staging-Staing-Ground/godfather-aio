using GameMain;
using GameMain.BattleSystem;
using GodfatherAio.Blocks;
using GodfatherAio.Blocks.Compat;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.HeroAbilities;
using GodfatherAio.Blocks.HeroCards;
using GodfatherAio.Blocks.Heroes;
using GodfatherAio.Blocks.Live;
using GodfatherAio.Blocks.MatchAI;
using GodfatherAio.Blocks.Traits;
using Mod;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio
{
    /// <summary>
    /// Godfather AIO — Phase 1 entry point.
    /// One plugin, one toggleable block per replaced mod. All toggles
    /// default ON; toggle changes take effect on a new run (medal config
    /// also applies on the next battle entered).
    /// No network or process APIs are used anywhere in this plugin,
    /// except the single allowlisted file:// OGG loader in LiveAudio.
    /// Harmony patching (Li approved 2026-12-10) is quarantined to
    /// Blocks/Compat; every patch is toggleable, documented in
    /// Blocks/Compat/PATCHES.md, and fail-soft. Diagnostics are
    /// Unity Debug logs.
    /// </summary>
    public class GodfatherAioScript : ModScrptBase
    {
        public override void OnModInit(ModInitContext context)
        {
            AioOptions.Register(context);
            // Mod folder from the game API (ModCenter.Mod.Dir); Live uses it
            // for SafeModFile-relative content loading. LiveBlock never
            // throws: failures safe-disable Live only.
            string modFolder = AioOptions.ModFolderPath;
            try { modFolder = Mod?.Dir?.FullName ?? modFolder; }
            catch (System.Exception) { /* keep AioOptions capture */ }
            LiveBlock.Init(modFolder);
            HeroesBlock.OnModInit(context);
            HeroAbilitiesBlock.OnModInit(context);
            TraitsBlock.OnModInit(context);
            MatchAiBlock.OnModInit(context);
            // Compat last: registers Harmony patches into the
            // Content.Compat group MatchAI created; fail-soft.
            CompatBlock.OnModInit(context);
            Debug.Log("[GodfatherAIO] Phase 1-9 loaded (MedalLimit, HellCustomTeam, TeamForever, AntiAiCheat, Equipment+Exclusives, Heroes, HeroAbilities, HeroCards, Traits, LiveReactions, MatchAI, Compat/Harmony).");
        }

        public override void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            HellCustomTeamBlock.OnSettingObjectLoaded(context);
            EquipmentBlock.OnSettingObjectLoaded(context);
            HeroesBlock.OnSettingObjectLoaded(context);
            HeroAbilitiesBlock.OnSettingObjectLoaded(context);
            HeroCardsBlock.OnSettingObjectLoaded(context);
            TraitsBlock.OnSettingObjectLoaded(context);
            MatchAiBlock.OnSettingObjectLoaded(context);
            AntiAiCheatBlock.OnSettingObjectLoaded(context);
        }

        public override void OnGameEntered(Game game)
        {
            TeamForeverBlock.OnGameEntered(game);
        }

        public override void OnBattleEntered(Battle battle)
        {
            MedalLimitBlock.OnBattleEntered(battle);
            MatchAiBlock.OnBattleEntered(battle);
            LiveBlock.OnBattleEntered(battle);
        }

        public override void OnBattleStart(Battle battle)
        {
            LiveBlock.OnBattleStart(battle);
            TraitsBlock.OnBattleStart(battle);
        }

        public override void OnBattleExited(Battle battle)
        {
            TraitsBlock.OnBattleExited(battle);
            MatchAiBlock.OnBattleExited(battle);
            LiveBlock.OnBattleExited(battle);
        }
    }
}

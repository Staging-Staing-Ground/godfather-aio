using System;
using System.Collections.Generic;
using GameMain.BattleSystem;
using GameMain.ClubSystem;
using UnityEngine;

namespace GodfatherAio.Blocks
{
    /// <summary>
    /// Block 1 — No medal limit.
    /// Raises the medal configuration slot cap to (owned configurable medals + 3)
    /// and auto-configures every owned, non-fixed, non-hidden medal when a
    /// player battle is entered. The player can still manually deselect medals
    /// in the pre-match config UI; the next battle re-fills them.
    /// Note: the raised ConfigLimit is stored in the save and persists even if
    /// this block is later disabled (accepted, new-save scope).
    /// </summary>
    internal static class MedalLimitBlock
    {
        private const int SlotHeadroom = 3;

        public static void OnBattleEntered(Battle battle)
        {
            if (!AioOptions.Get(AioOptions.MedalLimitEnabled))
            {
                return;
            }
            try
            {
                Club club = battle?.Context?.PlayerClub;
                if (club == null || !club.IsPlayer)
                {
                    return;
                }
                Apply(club);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][MedalLimit] Failed to apply: " + ex.Message);
            }
        }

        private static void Apply(Club club)
        {
            Club.MedalComponent medal = club.C_Medal;
            if (medal == null || medal.StoreMedals == null)
            {
                return;
            }

            // Snapshot: AddConfig mutates ConfigMedals, not StoreMedals, but a
            // snapshot keeps iteration safe regardless of game internals.
            // StoreMedals value is an "isNew" flag, not ownership — every key
            // in the dictionary is an owned medal.
            var configurable = new List<ClubMedalSetting>();
            foreach (ClubMedalSetting setting in medal.StoreMedals.Keys)
            {
                if (setting == null || setting.FixedMedal || setting.IsHidden)
                {
                    continue;
                }
                configurable.Add(setting);
            }

            if (AioOptions.Get(AioOptions.MedalUnlimitedSlots))
            {
                int needed = configurable.Count + SlotHeadroom;
                if (medal.ConfigLimit < needed)
                {
                    medal.ConfigLimit = needed;
                }
            }

            if (!AioOptions.Get(AioOptions.MedalAutoEquipAll))
            {
                return;
            }

            int added = 0;
            foreach (ClubMedalSetting setting in configurable)
            {
                if (medal.ConfigMedals.Contains(setting))
                {
                    continue;
                }
                // AddConfig internally checks CanConfig (slot limit, fixed,
                // already configured), so this is safe even with a finite cap.
                medal.AddConfig(setting);
                if (medal.ConfigMedals.Contains(setting))
                {
                    added++;
                }
            }
            if (added > 0)
            {
                Debug.Log("[GodfatherAIO][MedalLimit] Auto-configured " + added +
                          " medal(s); limit=" + medal.ConfigLimit + ".");
            }
        }
    }
}

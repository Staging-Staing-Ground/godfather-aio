using System;
using GameMain;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks
{
    /// <summary>
    /// Block 5 — Hell difficulty custom team.
    /// The builtin Hell preset ships with GameCustom.ClubCreate = false
    /// (custom club creation disabled). At setting-load time we flip that one
    /// preset value to true, leaving every other Hell value untouched, so a
    /// new Hell run can build a custom team while staying on Hell rules.
    /// Takes effect for new runs only, which matches the toggle policy.
    /// </summary>
    internal static class HellCustomTeamBlock
    {
        public static void OnSettingObjectLoaded(SettingObjectLoadedContext context)
        {
            if (!AioOptions.Get(AioOptions.HellCustomTeamEnabled))
            {
                return;
            }
            if (context == null)
            {
                return;
            }
            try
            {
                var preset = context.GetObject(BuiltinGameCustomPresetSettings.Hell)
                    as GameCustomPresetSettingObject;
                if (preset == null)
                {
                    Debug.LogWarning("[GodfatherAIO][HellCustomTeam] Hell preset not found; skipping.");
                    return;
                }

                string key = GameCustom.ClubCreate.ToString();

                // Remove -> mutate -> re-add so the setting system re-initialises
                // the preset from the mutated values.
                context.RemoveObject(preset);
                preset.presetValues[key] = true;
                context.AddObject(preset);

                Debug.Log("[GodfatherAIO][HellCustomTeam] Hell preset ClubCreate enabled.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][HellCustomTeam] Failed: " + ex.Message);
            }
        }
    }
}

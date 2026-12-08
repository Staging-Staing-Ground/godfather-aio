using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Loads data/live/content.zh-en.json (shipped in the mod folder at
    /// Data/Live/content.zh-en.json) into a <see cref="ContentBank"/>.
    ///
    /// Safety: the file is read only through <see cref="SafeModFile"/>
    /// (mod-folder-relative, extension allowlist, escape rejection).
    /// No network, no UnityWebRequest. Every template's placeholders are
    /// validated against TemplateEngine's allowlist plus its own slot
    /// names; invalid records are skipped and counted, never fatal.
    /// Unknown JSON fields are ignored (forward-compatible).
    /// </summary>
    internal static class LiveContentLoader
    {
        public const string RelativePath = "Data/Live/content.zh-en.json";

        /// <summary>
        /// Returns a populated bank, or null when the file is missing /
        /// unparseable / contains no usable templates. Caller safe-disables
        /// the Live block on null; other blocks are unaffected.
        /// </summary>
        public static ContentBank Load(string modFolder)
        {
            if (string.IsNullOrEmpty(modFolder))
            {
                Debug.LogWarning("[GodfatherAIO][Live] Mod folder unknown; content not loaded, Live disabled.");
                return null;
            }
            try
            {
                var files = new SafeModFile(modFolder);
                string text = files.ReadText(RelativePath);
                if (string.IsNullOrEmpty(text))
                {
                    Debug.LogWarning("[GodfatherAIO][Live] Content file missing/unreadable at " +
                                     RelativePath + "; Live disabled.");
                    return null;
                }

                JObject root = JObject.Parse(text);
                var bank = new ContentBank();
                int skipped = 0;

                LoadPools(root["categories"] as JObject, bank.Categories, ref skipped);
                LoadPools(root["headlines"] as JObject, bank.Headlines, ref skipped);

                JObject reactions = root["reactions"] as JObject;
                if (reactions != null)
                {
                    foreach (JProperty mood in reactions.Properties())
                    {
                        JObject byKind = mood.Value as JObject;
                        if (byKind == null) continue;
                        var kinds = new Dictionary<string, List<LineTemplate>>();
                        LoadPools(byKind, kinds, ref skipped);
                        if (kinds.Count > 0)
                            bank.Reactions[mood.Name] = kinds;
                    }
                }

                JObject fallbacks = root["fallbacks"] as JObject;
                if (fallbacks != null)
                {
                    ReadFallback(fallbacks, "unknownPlayer",
                        v => bank.UnknownPlayerZh = v, v => bank.UnknownPlayerEn = v);
                    ReadFallback(fallbacks, "unknownHero",
                        v => bank.UnknownHeroZh = v, v => bank.UnknownHeroEn = v);
                    ReadFallback(fallbacks, "unknownTeam",
                        v => bank.UnknownTeamZh = v, v => bank.UnknownTeamEn = v);
                }

                if (bank.TotalTemplates == 0)
                {
                    Debug.LogWarning("[GodfatherAIO][Live] Content file had no usable templates; Live disabled.");
                    return null;
                }
                Debug.Log("[GodfatherAIO][Live] Content loaded: " + bank.TotalTemplates +
                          " templates, " + bank.Categories.Count + " categories, " +
                          bank.Headlines.Count + " headline pools, " +
                          bank.Reactions.Count + " reaction moods" +
                          (skipped > 0 ? " (" + skipped + " invalid record(s) skipped)" : "") + ".");
                return bank;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Content load failed, Live disabled: " + ex.Message);
                return null;
            }
        }

        private static void LoadPools(JObject pools,
                                      Dictionary<string, List<LineTemplate>> target,
                                      ref int skipped)
        {
            if (pools == null) return;
            foreach (JProperty pool in pools.Properties())
            {
                JArray records = pool.Value as JArray;
                if (records == null) continue;
                var list = new List<LineTemplate>();
                foreach (JToken token in records)
                {
                    LineTemplate template = ParseTemplate(token as JObject);
                    if (template == null) { skipped++; continue; }
                    list.Add(template);
                }
                if (list.Count > 0)
                    target[pool.Name] = list;
            }
        }

        private static LineTemplate ParseTemplate(JObject record)
        {
            if (record == null) return null;
            string zh = GetString(record, "zh");
            string en = GetString(record, "en");
            if (string.IsNullOrEmpty(zh) && string.IsNullOrEmpty(en)) return null;

            var template = new LineTemplate
            {
                Id = GetString(record, "id"),
                Family = GetString(record, "family"),
                Zh = zh,
                En = en,
            };
            JToken weight = record["weight"];
            if (weight != null && (weight.Type == JTokenType.Float || weight.Type == JTokenType.Integer))
                template.Weight = (float)weight;
            if (string.IsNullOrEmpty(template.Family))
                template.Family = template.Id;

            JArray tags = record["tags"] as JArray;
            if (tags != null)
                foreach (JToken tag in tags)
                    if (tag.Type == JTokenType.String) template.Tags.Add((string)tag);

            JObject slots = record["slots"] as JObject;
            if (slots != null)
            {
                foreach (JProperty slot in slots.Properties())
                {
                    JObject pool = slot.Value as JObject;
                    if (pool == null) continue;
                    var slotPool = new SlotPool();
                    ReadStringArray(pool["zh"] as JArray, slotPool.Zh);
                    ReadStringArray(pool["en"] as JArray, slotPool.En);
                    if (slotPool.Zh.Count > 0 || slotPool.En.Count > 0)
                        template.Slots[slot.Name] = slotPool;
                }
            }

            if (!PlaceholdersValid(template, zh) || !PlaceholdersValid(template, en))
                return null;
            return template;
        }

        /// <summary>Every {key} must be an allowlisted placeholder or a slot of this template.</summary>
        private static bool PlaceholdersValid(LineTemplate template, string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('{', i);
                if (open < 0) return true;
                int close = text.IndexOf('}', open + 1);
                if (close < 0) return false; // unbalanced brace
                string key = text.Substring(open + 1, close - open - 1);
                if (!TemplateEngine.IsAllowedPlaceholder(key) && !template.Slots.ContainsKey(key))
                    return false;
                i = close + 1;
            }
            return true;
        }

        private static string GetString(JObject obj, string key)
        {
            JToken token = obj[key];
            return token != null && token.Type == JTokenType.String ? (string)token : null;
        }

        private static void ReadStringArray(JArray array, List<string> target)
        {
            if (array == null) return;
            foreach (JToken token in array)
                if (token.Type == JTokenType.String && !string.IsNullOrEmpty((string)token))
                    target.Add((string)token);
        }

        private static void ReadFallback(JObject fallbacks, string key,
                                         Action<string> setZh, Action<string> setEn)
        {
            JObject entry = fallbacks[key] as JObject;
            if (entry == null) return;
            string zh = GetString(entry, "zh");
            string en = GetString(entry, "en");
            if (!string.IsNullOrEmpty(zh)) setZh(zh);
            if (!string.IsNullOrEmpty(en)) setEn(en);
        }
    }
}

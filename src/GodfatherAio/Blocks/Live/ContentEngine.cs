using System;
using System.Collections.Generic;
using System.Text;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// One authored line: a template carrying both languages (ZH primary),
    /// optional slot vocabularies, a family for anti-repeat grouping, and a
    /// selection weight. Mirrors data/live/content.zh-en.json records.
    /// All lines shipped with AIO are original (clean-room).
    /// </summary>
    public sealed class LineTemplate
    {
        public string Id;
        public string Family;
        public string Zh;
        public string En;
        public float Weight = 1.0f;
        public readonly List<string> Tags = new List<string>();

        /// <summary>slot name -> (zh options, en options). Options pair by index
        /// when counts match; otherwise each language picks independently.</summary>
        public readonly Dictionary<string, SlotPool> Slots =
            new Dictionary<string, SlotPool>();

        public string TextFor(string language)
        {
            if (language == "en")
                return !string.IsNullOrEmpty(En) ? En : Zh;
            return !string.IsNullOrEmpty(Zh) ? Zh : En;
        }
    }

    public sealed class SlotPool
    {
        public readonly List<string> Zh = new List<string>();
        public readonly List<string> En = new List<string>();

        public List<string> For(string language)
        {
            if (language == "en")
                return En.Count > 0 ? En : Zh;
            return Zh.Count > 0 ? Zh : En;
        }
    }

    /// <summary>
    /// In-memory content bank: danmaku categories, mood reaction pools
    /// (base/chant/reply), headline pools, and fallback labels.
    /// Populated by the JSON loader at integration time (loader must validate
    /// placeholders against <see cref="TemplateEngine.IsAllowedPlaceholder"/>
    /// plus the template's own slot names, and reject unknown ones).
    /// </summary>
    public sealed class ContentBank
    {
        public readonly Dictionary<string, List<LineTemplate>> Categories =
            new Dictionary<string, List<LineTemplate>>();
        /// <summary>mood -> pool kind ("base"|"chant"|"reply") -> templates</summary>
        public readonly Dictionary<string, Dictionary<string, List<LineTemplate>>> Reactions =
            new Dictionary<string, Dictionary<string, List<LineTemplate>>>();
        public readonly Dictionary<string, List<LineTemplate>> Headlines =
            new Dictionary<string, List<LineTemplate>>();

        public string UnknownPlayerZh = "这位选手";
        public string UnknownPlayerEn = "this player";
        public string UnknownHeroZh = "这个英雄";
        public string UnknownHeroEn = "this hero";
        public string UnknownTeamZh = "这边";
        public string UnknownTeamEn = "this side";

        public List<LineTemplate> Category(string category)
        {
            List<LineTemplate> list;
            if (category != null && Categories.TryGetValue(category, out list) && list.Count > 0)
                return list;
            return null;
        }

        public List<LineTemplate> ReactionPool(string mood, string poolKind)
        {
            Dictionary<string, List<LineTemplate>> byKind;
            List<LineTemplate> list;
            if (mood != null && poolKind != null
                && Reactions.TryGetValue(mood, out byKind)
                && byKind.TryGetValue(poolKind, out list) && list.Count > 0)
                return list;
            return null;
        }

        public List<LineTemplate> HeadlinePool(string key)
        {
            List<LineTemplate> list;
            if (key != null && Headlines.TryGetValue(key, out list) && list.Count > 0)
                return list;
            return null;
        }

        public int TotalTemplates
        {
            get
            {
                int n = 0;
                foreach (KeyValuePair<string, List<LineTemplate>> kv in Categories) n += kv.Value.Count;
                foreach (KeyValuePair<string, List<LineTemplate>> kv in Headlines) n += kv.Value.Count;
                foreach (KeyValuePair<string, Dictionary<string, List<LineTemplate>>> kv in Reactions)
                    foreach (KeyValuePair<string, List<LineTemplate>> inner in kv.Value) n += inner.Value.Count;
                return n;
            }
        }
    }

    /// <summary>
    /// Anti-repeat history (design §11.2): recent families and exact rendered
    /// strings are down-weighted, not hard-banned, so small categories never
    /// starve. Ring buffers; Phase 7D adds capped persistence via
    /// LiveHistoryStore. Rendered lines are stored only as FNV-1a hashes,
    /// so persisted history never contains player/team names.
    /// </summary>
    public sealed class AntiRepeatHistory
    {
        private readonly Queue<string> _families = new Queue<string>();
        private readonly Queue<string> _rendered = new Queue<string>();
        private readonly Dictionary<string, int> _familyCounts = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _renderedCounts = new Dictionary<string, int>();

        public int FamilyCapacity = 48;
        public int RenderedCapacity = 96;

        /// <summary>Weight multiplier for a family seen k times recently:
        /// 1 / (1 + 2k). First repeat is already down to 1/3.</summary>
        public float FamilyFactor(string family)
        {
            if (string.IsNullOrEmpty(family)) return 1f;
            int k;
            if (!_familyCounts.TryGetValue(family, out k) || k <= 0) return 1f;
            return 1f / (1f + 2f * k);
        }

        public float RenderedFactor(string rendered)
        {
            if (string.IsNullOrEmpty(rendered)) return 1f;
            int k;
            if (!_renderedCounts.TryGetValue(HashRendered(rendered), out k) || k <= 0)
                return 1f;
            return 1f / (1f + 4f * k);
        }

        public void Record(string family, string rendered)
        {
            Push(_families, _familyCounts, family, FamilyCapacity);
            if (!string.IsNullOrEmpty(rendered))
                Push(_rendered, _renderedCounts, HashRendered(rendered),
                     RenderedCapacity);
        }

        /// <summary>Stable FNV-1a 64-bit hash of a rendered line, hex.
        /// Hashing keeps exact-repeat detection without retaining (or
        /// persisting) the line text itself.</summary>
        public static string HashRendered(string rendered)
        {
            if (string.IsNullOrEmpty(rendered)) return string.Empty;
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < rendered.Length; i++)
            {
                hash ^= rendered[i];
                hash *= 1099511628211UL;
            }
            return hash.ToString("x16");
        }

        public int FamilyCount { get { return _families.Count; } }
        public int RenderedCount { get { return _rendered.Count; } }

        /// <summary>Oldest-to-newest family ids, for persistence.</summary>
        public List<string> ExportFamilies()
        {
            return new List<string>(_families);
        }

        /// <summary>Oldest-to-newest rendered-line hashes, for persistence.</summary>
        public List<string> ExportRenderedHashes()
        {
            return new List<string>(_rendered);
        }

        /// <summary>
        /// Replaces history with persisted entries (oldest first), applying
        /// the same capacity caps. Null/invalid entries are skipped; entry
        /// length is capped so a corrupt file cannot bloat memory.
        /// </summary>
        public void Restore(IList<string> families, IList<string> renderedHashes)
        {
            Clear();
            if (families != null)
                for (int i = 0; i < families.Count; i++)
                    if (!string.IsNullOrEmpty(families[i]) && families[i].Length <= 128)
                        Push(_families, _familyCounts, families[i], FamilyCapacity);
            if (renderedHashes != null)
                for (int i = 0; i < renderedHashes.Count; i++)
                    if (!string.IsNullOrEmpty(renderedHashes[i])
                        && renderedHashes[i].Length <= 32)
                        Push(_rendered, _renderedCounts, renderedHashes[i],
                             RenderedCapacity);
        }

        public void Clear()
        {
            _families.Clear();
            _rendered.Clear();
            _familyCounts.Clear();
            _renderedCounts.Clear();
        }

        private static void Push(Queue<string> queue, Dictionary<string, int> counts,
                                 string value, int capacity)
        {
            if (string.IsNullOrEmpty(value) || capacity <= 0) return;
            queue.Enqueue(value);
            int k;
            counts.TryGetValue(value, out k);
            counts[value] = k + 1;
            while (queue.Count > capacity)
            {
                string old = queue.Dequeue();
                int c;
                if (counts.TryGetValue(old, out c))
                {
                    if (c <= 1) counts.Remove(old);
                    else counts[old] = c - 1;
                }
            }
        }
    }

    /// <summary>
    /// Template rendering + weighted selection with anti-repeat.
    /// Placeholders are allowlisted; unknown placeholders render as empty
    /// (the loader rejects them earlier — this is belt and braces so raw
    /// "{foo}" never reaches the screen).
    /// </summary>
    public sealed class TemplateEngine
    {
        // NOTE: kept private + array-backed so this assembly does not need a
        // System.dll reference beyond Phase 1's reference set (HashSet<T>
        // would pull in ISet<T> from System).
        private static readonly string[] AllowedPlaceholderList =
        {
            // live context
            "team", "name", "hero", "count", "share", "kills",
            // post-match context
            "kda", "kp", "score", "winner", "loser", "gold", "taken", "damage", "series",
            // dialogue context
            "athlete", "athlete2", "club", "club1", "club2", "coach", "league",
            "roundLimit", "threshold", "location",
        };

        public static bool IsAllowedPlaceholder(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < AllowedPlaceholderList.Length; i++)
                if (AllowedPlaceholderList[i] == key) return true;
            return false;
        }

        private readonly Random _rng;
        private readonly ContentBank _bank;
        private readonly AntiRepeatHistory _history;

        public TemplateEngine(ContentBank bank, AntiRepeatHistory history, int seed)
        {
            _bank = bank ?? new ContentBank();
            _history = history ?? new AntiRepeatHistory();
            _rng = seed != 0 ? new Random(seed) : new Random();
        }

        public ContentBank Bank { get { return _bank; } }
        public AntiRepeatHistory History { get { return _history; } }
        public Random Rng { get { return _rng; } }

        /// <summary>
        /// Picks and renders one line from a pool. Returns null when the pool
        /// is empty or every template lacks text in both languages.
        /// <paramref name="vars"/> supplies placeholder values; missing
        /// name/hero/team fall back to the bank's localised labels.
        /// </summary>
        public string PickAndRender(List<LineTemplate> pool, string language,
                                    IDictionary<string, string> vars)
        {
            LineTemplate picked = Pick(pool);
            if (picked == null) return null;
            string rendered = Render(picked, language, vars);
            if (string.IsNullOrEmpty(rendered)) return null;
            _history.Record(picked.Family, rendered);
            return rendered;
        }

        /// <summary>Weighted pick with family anti-repeat down-weighting.</summary>
        public LineTemplate Pick(List<LineTemplate> pool)
        {
            if (pool == null || pool.Count == 0) return null;
            float total = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                LineTemplate t = pool[i];
                if (t == null) continue;
                total += EffectiveWeight(t);
            }
            if (total <= 0f) return null;

            double roll = _rng.NextDouble() * total;
            for (int i = 0; i < pool.Count; i++)
            {
                LineTemplate t = pool[i];
                if (t == null) continue;
                roll -= EffectiveWeight(t);
                if (roll <= 0.0) return t;
            }
            return pool[pool.Count - 1];
        }

        private float EffectiveWeight(LineTemplate t)
        {
            float w = t.Weight;
            if (float.IsNaN(w) || w <= 0f) w = 1f;
            return w * _history.FamilyFactor(t.Family);
        }

        /// <summary>Renders one template in the given language.</summary>
        public string Render(LineTemplate template, string language,
                             IDictionary<string, string> vars)
        {
            if (template == null) return null;
            string text = template.TextFor(language);
            if (string.IsNullOrEmpty(text)) return null;

            StringBuilder sb = new StringBuilder(text.Length + 16);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '{')
                {
                    int close = text.IndexOf('}', i + 1);
                    if (close > i + 1)
                    {
                        string key = text.Substring(i + 1, close - i - 1);
                        sb.Append(ResolveKey(template, key, language, vars));
                        i = close + 1;
                        continue;
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private string ResolveKey(LineTemplate template, string key, string language,
                                  IDictionary<string, string> vars)
        {
            // Slot vocabularies first: they are template-local.
            SlotPool slot;
            if (template.Slots.TryGetValue(key, out slot))
            {
                List<string> options = slot.For(language);
                if (options.Count == 0) return string.Empty;
                return options[_rng.Next(options.Count)];
            }

            if (!IsAllowedPlaceholder(key))
                return string.Empty; // never leak raw placeholders

            string value;
            if (vars != null && vars.TryGetValue(key, out value) && !string.IsNullOrEmpty(value))
                return value;

            // Localised fallbacks for the three identity placeholders.
            bool en = language == "en";
            if (key == "name" || key == "athlete" || key == "athlete2")
                return en ? _bank.UnknownPlayerEn : _bank.UnknownPlayerZh;
            if (key == "hero")
                return en ? _bank.UnknownHeroEn : _bank.UnknownHeroZh;
            if (key == "team" || key == "club" || key == "club1" || key == "club2"
                || key == "winner" || key == "loser")
                return en ? _bank.UnknownTeamEn : _bank.UnknownTeamZh;
            return string.Empty;
        }

        /// <summary>
        /// Builds the placeholder variable set for a live event, formatting
        /// share as a percentage and omitting unknown numbers so templates
        /// relying on them degrade to empty rather than "-1".
        /// </summary>
        public static Dictionary<string, string> VarsForEvent(LiveEvent ev)
        {
            Dictionary<string, string> vars = new Dictionary<string, string>();
            if (ev == null) return vars;
            if (!string.IsNullOrEmpty(ev.Team)) vars["team"] = ev.Team;
            if (!string.IsNullOrEmpty(ev.Name)) vars["name"] = ev.Name;
            if (!string.IsNullOrEmpty(ev.Hero)) vars["hero"] = ev.Hero;
            if (ev.Count > 0) vars["count"] = ev.Count.ToString();
            if (ev.Kills >= 0) vars["kills"] = ev.Kills.ToString();
            if (ev.Share >= 0f)
                vars["share"] = Math.Round(ev.Share * 100f).ToString("0") + "%";
            return vars;
        }
    }
}

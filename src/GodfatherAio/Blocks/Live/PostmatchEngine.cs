using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>Original commentator persona (clean-room; names/voices are ours).</summary>
    public sealed class LivePersona
    {
        public string Id;
        public string NameZh;
        public string NameEn;
        public string StyleZh;
        public string StyleEn;

        public string NameFor(string language)
        {
            return language == "en"
                ? (!string.IsNullOrEmpty(NameEn) ? NameEn : NameZh)
                : (!string.IsNullOrEmpty(NameZh) ? NameZh : NameEn);
        }
    }

    /// <summary>
    /// One original dialogue record. Kind: commentary | mvp | interview_q |
    /// interview_a | thread | reaction. Condition is a small structured code
    /// evaluated against MatchSummary by PostmatchDirector (never free text
    /// from disk, never code). Thread records share ThreadId + Slot 0..3.
    /// </summary>
    public sealed class DialogueRecord
    {
        public string Id;
        public string Kind;
        public string PersonaId;   // null = audience / system
        public string Topic;       // thread topic, else null
        public string ThreadId;    // thread grouping, else null
        public int Slot;           // 0..3 inside a thread
        public string Condition;   // see PostmatchDirector.ConditionScore
        public LiveSide Side = LiveSide.Neutral;
        public string Zh;
        public string En;
        public float Weight = 1f;

        public string TextFor(string language)
        {
            return language == "en"
                ? (!string.IsNullOrEmpty(En) ? En : Zh)
                : (!string.IsNullOrEmpty(Zh) ? Zh : En);
        }
    }

    /// <summary>One rendered post-match panel line.</summary>
    public sealed class PostmatchLine
    {
        public string Speaker;     // may be null (audience/system)
        public string Text;
        public string Kind;        // commentary|mvp|interview|thread|reaction|header
        public LiveSide Side = LiveSide.Neutral;
        public float RevealDelaySeconds;
    }

    /// <summary>
    /// Post-match director (design §12): turns a MatchSummary into an ordered
    /// panel script — header, commentator takes, MVP comment, interview Q/A,
    /// topic threads (4-message mini conversations), ambient reactions.
    /// Pure logic over MatchSummary + dialogue records; rendering lives in
    /// PostmatchPanel. Selection prefers the most specific matching
    /// condition, then weighted-random among ties, with per-build anti-repeat
    /// by record id. All content is original (LiveContentExpansion).
    /// </summary>
    public sealed class PostmatchDirector
    {
        private readonly List<LivePersona> _personas;
        private readonly List<DialogueRecord> _records;
        private readonly Random _rng;
        private readonly HashSet<string> _used = new HashSet<string>();

        public PostmatchDirector(List<LivePersona> personas,
                                 List<DialogueRecord> records, int seed)
        {
            _personas = personas ?? new List<LivePersona>();
            _records = records ?? new List<DialogueRecord>();
            _rng = seed != 0 ? new Random(seed) : new Random();
        }

        public int PersonaCount { get { return _personas.Count; } }
        public int RecordCount { get { return _records.Count; } }

        /// <summary>
        /// Builds the panel script. Honours Commentary/Interviews/
        /// PostmatchChat toggles independently; density caps thread count.
        /// Never throws on missing stats (unknowns simply fail conditions).
        /// </summary>
        public List<PostmatchLine> BuildPanel(MatchSummary summary,
                                              LiveSettings settings,
                                              string language)
        {
            var lines = new List<PostmatchLine>();
            if (summary == null || settings == null || !settings.Enabled)
                return lines;
            _used.Clear();
            Dictionary<string, string> vars = VarsFor(summary, language);
            float delay = 0f;

            Add(lines, null, HeaderText(summary, language), "header",
                summary.Winner, ref delay, 0f);

            if (settings.CommentaryActive)
            {
                // Two distinct commentator voices where possible.
                var seenPersonas = new HashSet<string>();
                for (int i = 0; i < 2; i++)
                {
                    DialogueRecord rec = Pick("commentary", summary, seenPersonas);
                    if (rec == null) break;
                    if (rec.PersonaId != null) seenPersonas.Add(rec.PersonaId);
                    Add(lines, SpeakerName(rec, language),
                        Render(rec.TextFor(language), vars), "commentary",
                        rec.Side, ref delay, 0.9f);
                }
            }

            if (settings.InterviewsActive)
            {
                DialogueRecord mvp = Pick("mvp", summary, null);
                if (mvp != null)
                    Add(lines, SpeakerName(mvp, language),
                        Render(mvp.TextFor(language), vars), "mvp",
                        summary.Winner, ref delay, 1.1f);

                DialogueRecord q = Pick("interview_q", summary, null);
                if (q != null)
                {
                    Add(lines, SpeakerName(q, language),
                        Render(q.TextFor(language), vars), "interview",
                        LiveSide.Neutral, ref delay, 1.2f);
                    DialogueRecord a = PickPairedAnswer(q, summary);
                    if (a != null)
                        Add(lines, summary.MvpName,
                            Render(a.TextFor(language), vars), "interview",
                            summary.Winner, ref delay, 1.4f);
                }
            }

            if (settings.PostmatchChatActive)
            {
                int maxThreads = settings.Density <= 2 ? 2
                               : settings.Density >= 8 ? 5 : 3;
                List<string> topics = ActiveTopics(summary);
                int added = 0;
                foreach (string topic in topics)
                {
                    if (added >= maxThreads) break;
                    List<DialogueRecord> thread = PickThread(topic, summary);
                    if (thread == null) continue;
                    added++;
                    foreach (DialogueRecord rec in thread)
                        Add(lines, null, Render(rec.TextFor(language), vars),
                            "thread", rec.Side, ref delay, 0.55f);
                }

                int reactions = settings.Density <= 2 ? 2
                              : settings.Density >= 8 ? 6 : 4;
                for (int i = 0; i < reactions; i++)
                {
                    DialogueRecord rec = Pick("reaction", summary, null);
                    if (rec == null) break;
                    Add(lines, null, Render(rec.TextFor(language), vars),
                        "reaction", rec.Side, ref delay, 0.45f);
                }
            }
            return lines;
        }

        private static void Add(List<PostmatchLine> lines, string speaker,
                                string text, string kind, LiveSide side,
                                ref float delay, float step)
        {
            if (string.IsNullOrEmpty(text)) return;
            lines.Add(new PostmatchLine
            {
                Speaker = speaker,
                Text = text,
                Kind = kind,
                Side = side,
                RevealDelaySeconds = delay,
            });
            delay += step;
        }

        private string SpeakerName(DialogueRecord rec, string language)
        {
            if (rec == null || string.IsNullOrEmpty(rec.PersonaId)) return null;
            foreach (LivePersona p in _personas)
                if (p.Id == rec.PersonaId) return p.NameFor(language);
            return null;
        }

        private DialogueRecord PickPairedAnswer(DialogueRecord question,
                                                MatchSummary summary)
        {
            // Interview answers pair by shared stem: "...q07" -> "...a07".
            // Fall back to any matching answer when no pair exists.
            if (question != null && !string.IsNullOrEmpty(question.Id))
            {
                string wanted = question.Id.Replace(".q", ".a");
                foreach (DialogueRecord rec in _records)
                {
                    if (rec.Kind == "interview_a" && rec.Id == wanted
                        && !_used.Contains(rec.Id)
                        && ConditionScore(rec.Condition, summary) >= 0)
                    {
                        _used.Add(rec.Id);
                        return rec;
                    }
                }
            }
            return Pick("interview_a", summary, null);
        }

        private DialogueRecord Pick(string kind, MatchSummary summary,
                                    HashSet<string> excludePersonas)
        {
            DialogueRecord best = null;
            int bestScore = -1;
            float total = 0f;
            // Two passes: find best specificity, then weighted pick among ties.
            foreach (DialogueRecord rec in _records)
            {
                if (rec.Kind != kind || _used.Contains(rec.Id)) continue;
                if (excludePersonas != null && rec.PersonaId != null
                    && excludePersonas.Contains(rec.PersonaId)) continue;
                int score = ConditionScore(rec.Condition, summary);
                if (score > bestScore) bestScore = score;
            }
            if (bestScore < 0) return null;
            foreach (DialogueRecord rec in _records)
            {
                if (rec.Kind != kind || _used.Contains(rec.Id)) continue;
                if (excludePersonas != null && rec.PersonaId != null
                    && excludePersonas.Contains(rec.PersonaId)) continue;
                if (ConditionScore(rec.Condition, summary) != bestScore) continue;
                total += WeightOf(rec);
            }
            double roll = _rng.NextDouble() * total;
            foreach (DialogueRecord rec in _records)
            {
                if (rec.Kind != kind || _used.Contains(rec.Id)) continue;
                if (excludePersonas != null && rec.PersonaId != null
                    && excludePersonas.Contains(rec.PersonaId)) continue;
                if (ConditionScore(rec.Condition, summary) != bestScore) continue;
                best = rec;
                roll -= WeightOf(rec);
                if (roll <= 0) break;
            }
            if (best != null) _used.Add(best.Id);
            return best;
        }

        private List<DialogueRecord> PickThread(string topic, MatchSummary summary)
        {
            var byThread = new Dictionary<string, List<DialogueRecord>>();
            foreach (DialogueRecord rec in _records)
            {
                if (rec.Kind != "thread" || rec.Topic != topic
                    || string.IsNullOrEmpty(rec.ThreadId)) continue;
                if (ConditionScore(rec.Condition, summary) < 0) continue;
                List<DialogueRecord> list;
                if (!byThread.TryGetValue(rec.ThreadId, out list))
                {
                    list = new List<DialogueRecord>();
                    byThread[rec.ThreadId] = list;
                }
                list.Add(rec);
            }
            var complete = new List<List<DialogueRecord>>();
            foreach (KeyValuePair<string, List<DialogueRecord>> kv in byThread)
            {
                if (kv.Value.Count < 4) continue;
                bool anyUsed = false;
                foreach (DialogueRecord r in kv.Value)
                    if (_used.Contains(r.Id)) anyUsed = true;
                if (!anyUsed) complete.Add(kv.Value);
            }
            if (complete.Count == 0) return null;
            List<DialogueRecord> chosen = complete[_rng.Next(complete.Count)];
            chosen.Sort(delegate (DialogueRecord a, DialogueRecord b)
            {
                return a.Slot.CompareTo(b.Slot);
            });
            foreach (DialogueRecord r in chosen) _used.Add(r.Id);
            return chosen;
        }

        /// <summary>Topics activated by the summary, most salient first.</summary>
        public static List<string> ActiveTopics(MatchSummary s)
        {
            var topics = new List<string>();
            if (s == null) return topics;
            topics.Add(s.Winner == LiveSide.Player ? "win" : "lose");
            if (!string.IsNullOrEmpty(s.MvpName)) topics.Add("mvp");
            AthleteSnapshot star = BestByShare(s);
            if (star != null && star.DamageShare >= 0.35f) topics.Add("damage");
            if (Math.Abs(s.PlayerKills - s.EnemyKills) <= 3) topics.Add("close");
            if (Math.Abs(s.PlayerKills - s.EnemyKills) >= 12) topics.Add("stomp");
            if (AnyDeathless(s)) topics.Add("deathless");
            if (AnyHighAssists(s)) topics.Add("support");
            topics.Add("draft");
            topics.Add("next");
            return topics;
        }

        /// <summary>
        /// Condition specificity: -1 = does not apply, 0 = generic,
        /// higher = more specific (preferred). Codes are a closed set;
        /// unknown codes never match (fail-safe for future data).
        /// </summary>
        public static int ConditionScore(string condition, MatchSummary s)
        {
            if (s == null) return -1;
            if (string.IsNullOrEmpty(condition) || condition == "any") return 0;
            AthleteSnapshot mvp = FindMvp(s);
            AthleteSnapshot star = BestByShare(s);
            switch (condition)
            {
                case "win": return s.Winner == LiveSide.Player ? 2 : -1;
                case "lose": return s.Winner == LiveSide.Enemy ? 2 : -1;
                case "close":
                    return Math.Abs(s.PlayerKills - s.EnemyKills) <= 3 ? 3 : -1;
                case "stomp":
                    return Math.Abs(s.PlayerKills - s.EnemyKills) >= 12 ? 3 : -1;
                case "mvp": return mvp != null ? 2 : -1;
                case "mvp_carry":
                    return mvp != null && mvp.DamageShare >= 0.35f ? 5 : -1;
                case "mvp_deathless":
                    return mvp != null && mvp.Deaths == 0 && mvp.Kills >= 3 ? 5 : -1;
                case "mvp_playmaker":
                    return mvp != null && mvp.Assists >= 8 ? 5 : -1;
                case "damage40":
                    return star != null && star.DamageShare >= 0.40f ? 4 : -1;
                case "damage30":
                    return star != null && star.DamageShare >= 0.30f ? 3 : -1;
                case "deathless": return AnyDeathless(s) ? 3 : -1;
                case "support": return AnyHighAssists(s) ? 3 : -1;
                case "bloody":
                    return s.PlayerKills + s.EnemyKills >= 35 ? 3 : -1;
                case "quiet":
                    return s.PlayerKills + s.EnemyKills <= 14 ? 3 : -1;
                case "bounty":
                    return AnyBounty(s, 200) ? 3 : -1;
                default: return -1;
            }
        }

        public static AthleteSnapshot FindMvp(MatchSummary s)
        {
            if (s == null) return null;
            AthleteSnapshot best = null;
            foreach (AthleteSnapshot a in s.Athletes)
            {
                if (a == null) continue;
                if (!string.IsNullOrEmpty(s.MvpName) && a.Name == s.MvpName)
                    return a;
                if (best == null || a.Kills > best.Kills
                    || (a.Kills == best.Kills && a.DamageShare > best.DamageShare))
                    best = a;
            }
            return best;
        }

        private static AthleteSnapshot BestByShare(MatchSummary s)
        {
            AthleteSnapshot best = null;
            foreach (AthleteSnapshot a in s.Athletes)
            {
                if (a == null || a.DamageShare < 0f) continue;
                if (best == null || a.DamageShare > best.DamageShare) best = a;
            }
            return best;
        }

        private static bool AnyDeathless(MatchSummary s)
        {
            foreach (AthleteSnapshot a in s.Athletes)
                if (a != null && a.Deaths == 0 && a.Kills + a.Assists >= 5)
                    return true;
            return false;
        }

        private static bool AnyHighAssists(MatchSummary s)
        {
            foreach (AthleteSnapshot a in s.Athletes)
                if (a != null && a.Assists >= 10) return true;
            return false;
        }

        private static bool AnyBounty(MatchSummary s, int threshold)
        {
            foreach (AthleteSnapshot a in s.Athletes)
                if (a != null && a.Bounty >= threshold) return true;
            return false;
        }

        private static float WeightOf(DialogueRecord rec)
        {
            float w = rec.Weight;
            return float.IsNaN(w) || w <= 0f ? 1f : w;
        }

        private static string HeaderText(MatchSummary s, string language)
        {
            string winner = s.Winner == LiveSide.Player ? s.PlayerTeamName
                          : s.Winner == LiveSide.Enemy ? s.EnemyTeamName : null;
            if (language == "en")
            {
                return string.IsNullOrEmpty(winner)
                    ? "Full time " + s.PlayerKills + " - " + s.EnemyKills
                    : winner + " take it " + s.PlayerKills + " - " + s.EnemyKills;
            }
            return string.IsNullOrEmpty(winner)
                ? "比赛结束 " + s.PlayerKills + " - " + s.EnemyKills
                : winner + " 获胜 " + s.PlayerKills + " - " + s.EnemyKills;
        }

        /// <summary>Placeholder variables for dialogue rendering.</summary>
        public static Dictionary<string, string> VarsFor(MatchSummary s,
                                                         string language)
        {
            var vars = new Dictionary<string, string>();
            if (s == null) return vars;
            string winner = s.Winner == LiveSide.Player ? s.PlayerTeamName
                          : s.Winner == LiveSide.Enemy ? s.EnemyTeamName : null;
            string loser = s.Winner == LiveSide.Player ? s.EnemyTeamName
                         : s.Winner == LiveSide.Enemy ? s.PlayerTeamName : null;
            if (!string.IsNullOrEmpty(winner)) vars["winner"] = winner;
            if (!string.IsNullOrEmpty(loser)) vars["loser"] = loser;
            if (!string.IsNullOrEmpty(s.PlayerTeamName)) vars["club1"] = s.PlayerTeamName;
            if (!string.IsNullOrEmpty(s.EnemyTeamName)) vars["club2"] = s.EnemyTeamName;
            vars["score"] = s.PlayerKills + "-" + s.EnemyKills;
            vars["kills"] = (s.PlayerKills + s.EnemyKills).ToString();
            AthleteSnapshot mvp = FindMvp(s);
            if (mvp != null)
            {
                if (!string.IsNullOrEmpty(mvp.Name))
                {
                    vars["name"] = mvp.Name;
                    vars["athlete"] = mvp.Name;
                }
                if (!string.IsNullOrEmpty(mvp.Hero)) vars["hero"] = mvp.Hero;
                vars["kda"] = mvp.Kills + "/" + mvp.Deaths + "/" + mvp.Assists;
                int teamKills = mvp.Side == LiveSide.Player ? s.PlayerKills
                              : mvp.Side == LiveSide.Enemy ? s.EnemyKills : 0;
                if (teamKills > 0)
                {
                    float kp = (float)(mvp.Kills + mvp.Assists) / teamKills;
                    vars["kp"] = Math.Round(Math.Min(1f, kp) * 100f).ToString("0") + "%";
                }
                if (mvp.DamageShare >= 0f)
                    vars["share"] = Math.Round(mvp.DamageShare * 100f).ToString("0") + "%";
            }
            return vars;
        }

        /// <summary>
        /// Minimal placeholder renderer with the same allowlist discipline as
        /// TemplateEngine: unknown keys render empty, never raw braces.
        /// </summary>
        public static string Render(string text, IDictionary<string, string> vars)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int open = text.IndexOf('{');
            if (open < 0) return text;
            var sb = new System.Text.StringBuilder(text.Length + 16);
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] == '{')
                {
                    int close = text.IndexOf('}', i + 1);
                    if (close > i + 1)
                    {
                        string key = text.Substring(i + 1, close - i - 1);
                        string value;
                        if (TemplateEngine.IsAllowedPlaceholder(key)
                            && vars != null && vars.TryGetValue(key, out value)
                            && value != null)
                            sb.Append(value);
                        i = close + 1;
                        continue;
                    }
                }
                sb.Append(text[i]);
                i++;
            }
            return sb.ToString();
        }
    }
}

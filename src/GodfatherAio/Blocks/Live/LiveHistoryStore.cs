using System;
using System.Collections.Generic;
using System.Text;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Anti-repeat history persistence (Phase 7D).
    ///
    /// Stored at Data/Live/history.json inside the mod folder, read/written
    /// only through SafeModFile (containment + extension allowlist +
    /// atomic capped write). Content is family ids plus FNV hashes of
    /// rendered lines — never line text, player names, or team names — so
    /// the file is safe to inspect/share in a bug report.
    ///
    /// Format is a tiny hand-written JSON subset (no serializer dependency,
    /// unit-testable anywhere):
    ///   {"version":1,"families":["..."],"rendered":["&lt;hex&gt;",...]}
    /// Parsing is tolerant: anything malformed, oversized, or from a newer
    /// version is ignored and history simply starts empty. Persistence is
    /// best-effort throughout; failure never disables Live.
    /// </summary>
    internal static class LiveHistoryStore
    {
        public const string RelativePath = "Data/Live/history.json";
        private const int FormatVersion = 1;
        private const int MaxFileChars = 128 * 1024;
        private const int MaxEntries = 256;

        /// <summary>Serialises history to the on-disk JSON subset.</summary>
        public static string Serialize(AntiRepeatHistory history)
        {
            var sb = new StringBuilder();
            sb.Append("{\"version\":").Append(FormatVersion).Append(",\"families\":[");
            AppendArray(sb, history != null ? history.ExportFamilies() : null);
            sb.Append("],\"rendered\":[");
            AppendArray(sb, history != null ? history.ExportRenderedHashes() : null);
            sb.Append("]}");
            return sb.ToString();
        }

        private static void AppendArray(StringBuilder sb, List<string> values)
        {
            if (values == null) return;
            int n = Math.Min(values.Count, MaxEntries);
            for (int i = 0; i < n; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(Escape(values[i] ?? string.Empty)).Append('"');
            }
        }

        private static string Escape(string value)
        {
            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Parses the JSON subset into history. Returns false (history
        /// untouched) on null/oversized/corrupt/newer-version input.
        /// </summary>
        public static bool TryDeserialize(string json, AntiRepeatHistory history)
        {
            if (history == null || string.IsNullOrEmpty(json)
                || json.Length > MaxFileChars)
                return false;
            try
            {
                int version = ReadIntField(json, "\"version\"");
                if (version != FormatVersion) return false;
                List<string> families = ReadStringArray(json, "\"families\"");
                List<string> rendered = ReadStringArray(json, "\"rendered\"");
                if (families == null || rendered == null) return false;
                history.Restore(families, rendered);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int ReadIntField(string json, string key)
        {
            int at = json.IndexOf(key, StringComparison.Ordinal);
            if (at < 0) return -1;
            int i = at + key.Length;
            while (i < json.Length && (json[i] == ' ' || json[i] == ':')) i++;
            int start = i;
            if (i < json.Length && json[i] == '-') i++;
            while (i < json.Length && json[i] >= '0' && json[i] <= '9') i++;
            int value;
            if (i == start
                || !int.TryParse(json.Substring(start, i - start), out value))
                return -1;
            return value;
        }

        /// <summary>Reads one "key":["a","b"] array; null if malformed.</summary>
        private static List<string> ReadStringArray(string json, string key)
        {
            int at = json.IndexOf(key, StringComparison.Ordinal);
            if (at < 0) return null;
            int i = json.IndexOf('[', at + key.Length);
            if (i < 0) return null;
            i++;
            var result = new List<string>();
            while (true)
            {
                SkipWhitespace(json, ref i);
                if (i >= json.Length) return null;
                if (json[i] == ']') return result;
                if (result.Count > 0)
                {
                    if (json[i] != ',') return null;
                    i++;
                    SkipWhitespace(json, ref i);
                    if (i >= json.Length) return null;
                }
                if (json[i] != '"') return null;
                string value = ReadString(json, ref i);
                if (value == null) return null;
                if (result.Count < MaxEntries) result.Add(value);
            }
        }

        private static void SkipWhitespace(string json, ref int i)
        {
            while (i < json.Length
                   && (json[i] == ' ' || json[i] == '\t'
                       || json[i] == '\n' || json[i] == '\r'))
                i++;
        }

        /// <summary>Reads a JSON string starting at the opening quote;
        /// advances i past the closing quote. Null if malformed.</summary>
        private static string ReadString(string json, ref int i)
        {
            i++; // opening quote
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }
                if (i >= json.Length) return null;
                char esc = json[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 > json.Length) return null;
                        int code;
                        if (!int.TryParse(json.Substring(i, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture,
                                out code))
                            return null;
                        sb.Append((char)code);
                        i += 4;
                        break;
                    default: return null;
                }
                if (sb.Length > 512) return null; // entry length cap
            }
            return null;
        }

        /// <summary>Loads persisted history (best-effort). True if applied.</summary>
        public static bool Load(string modFolder, AntiRepeatHistory history)
        {
            try
            {
                if (string.IsNullOrEmpty(modFolder) || history == null)
                    return false;
                string json = new SafeModFile(modFolder).ReadText(RelativePath);
                return TryDeserialize(json, history);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Saves history (best-effort, atomic via SafeModFile).</summary>
        public static bool Save(string modFolder, AntiRepeatHistory history)
        {
            try
            {
                if (string.IsNullOrEmpty(modFolder) || history == null)
                    return false;
                return new SafeModFile(modFolder)
                    .WriteTextAtomic(RelativePath, Serialize(history));
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}

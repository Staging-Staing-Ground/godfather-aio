using System;
using System.Collections.Generic;
using System.IO;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// The only door through which the Live block touches the filesystem
    /// (design §9). Resolves a relative path under the mod folder and
    /// rejects anything that escapes it: absolute paths, drive/UNC roots,
    /// ".." segments, and extensions outside the allowlist.
    ///
    /// No network: callers read bytes/text from the validated local path
    /// (WAV decode, JSON, PNG frames). The single approved exception
    /// (Li, 2026-12-09) is OGG music via UnityWebRequestMultimedia, which
    /// must take its file:// URI from <see cref="TryGetFileUri"/> and
    /// nowhere else; that builder only ever emits file:// URIs for .ogg
    /// files contained in the mod folder.
    /// </summary>
    public sealed class SafeModFile
    {
        // Array-backed (not HashSet) to avoid pulling System.dll/ISet<T>
        // into the Phase 1 reference set.
        private static readonly string[] AllowedExtensions =
        {
            ".json", ".png", ".jpg", ".wav", ".ogg", ".txt",
        };

        private static bool IsAllowedExtension(string ext)
        {
            for (int i = 0; i < AllowedExtensions.Length; i++)
                if (string.Equals(AllowedExtensions[i], ext, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private readonly string _root; // full path, no trailing separator

        public SafeModFile(string modFolder)
        {
            if (string.IsNullOrEmpty(modFolder))
                throw new ArgumentException("modFolder is required", "modFolder");
            _root = Path.GetFullPath(modFolder)
                        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        public string Root { get { return _root; } }

        /// <summary>
        /// Validates <paramref name="relativePath"/> and returns the full
        /// local path, or null when rejected. Does not check existence.
        /// </summary>
        public string Resolve(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            // Normalise separators, then reject rooted/absolute forms outright.
            string rel = relativePath.Replace('\\', '/').Trim();
            if (rel.Length == 0) return null;
            if (rel[0] == '/' || rel[0] == '~') return null;
            if (rel.Length >= 2 && rel[1] == ':') return null;      // C:\, C:/
            if (rel.StartsWith("//", StringComparison.Ordinal)) return null; // UNC
            if (rel.IndexOf("://", StringComparison.Ordinal) >= 0) return null; // URI

            string[] segments = rel.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string seg = segments[i];
                if (seg == "..") return null;
                if (seg.Length == 0 || seg == ".") continue;
                // No alternate data streams / device names smuggling.
                if (seg.IndexOf(':') >= 0) return null;
            }

            string ext = Path.GetExtension(rel);
            if (string.IsNullOrEmpty(ext) || !IsAllowedExtension(ext))
                return null;

            string full;
            try
            {
                full = Path.GetFullPath(Path.Combine(_root, rel.Replace('/', Path.DirectorySeparatorChar)));
            }
            catch (Exception)
            {
                return null;
            }

            // Final containment check on the canonicalised path (catches any
            // symlink/.. trickery the segment scan missed). Case-insensitive
            // on Windows paths; harmless on case-sensitive filesystems here
            // because both sides come from the same root string.
            string prefix = _root + Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return null;
            return full;
        }

        public bool Exists(string relativePath)
        {
            string full = Resolve(relativePath);
            return full != null && File.Exists(full);
        }

        /// <summary>Reads a text file under the mod folder, or null.</summary>
        public string ReadText(string relativePath)
        {
            string full = Resolve(relativePath);
            if (full == null || !File.Exists(full)) return null;
            try { return File.ReadAllText(full); }
            catch (Exception) { return null; }
        }

        /// <summary>Reads a binary file under the mod folder, or null.</summary>
        public byte[] ReadBytes(string relativePath)
        {
            string full = Resolve(relativePath);
            if (full == null || !File.Exists(full)) return null;
            try { return File.ReadAllBytes(full); }
            catch (Exception) { return null; }
        }

        /// <summary>Hard cap for any single write through this door.</summary>
        public const int MaxWriteBytes = 256 * 1024;

        /// <summary>
        /// Writes text to a contained .json/.txt path (Phase 7D, anti-repeat
        /// history). Same containment/allowlist as reads, plus: writes are
        /// restricted to .json/.txt, size-capped, parent directories are
        /// created only under the mod root, and the write is atomic-ish
        /// (temp sibling + replace) so a crash mid-write cannot leave a
        /// torn history file. Returns false on any rejection/failure;
        /// callers treat persistence as best-effort. This is the ONLY write
        /// path in the Live block.
        /// </summary>
        public bool WriteTextAtomic(string relativePath, string text)
        {
            if (text == null) return false;
            string ext = Path.GetExtension(relativePath ?? string.Empty);
            if (!string.Equals(ext, ".json", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase))
                return false;
            string full = Resolve(relativePath);
            if (full == null) return false;
            byte[] bytes;
            try { bytes = System.Text.Encoding.UTF8.GetBytes(text); }
            catch (Exception) { return false; }
            if (bytes.Length > MaxWriteBytes) return false;

            string temp = full + ".tmp";
            try
            {
                string dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllBytes(temp, bytes);
                if (File.Exists(full))
                    File.Replace(temp, full, null);
                else
                    File.Move(temp, full);
                return true;
            }
            catch (Exception)
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (Exception) { /* best-effort cleanup */ }
                return false;
            }
        }

        /// <summary>
        /// The single sanctioned way to obtain a file:// URI, approved by
        /// Li (2026-12-09) for OGG music phases ONLY. Returns null unless
        /// the path resolves inside the mod folder AND ends in .ogg, so
        /// the emitted URI can never point outside the mod folder, never
        /// use http/https (or any scheme but file), and never address a
        /// non-OGG file. Absolute paths, "..", drive/UNC/URI inputs are
        /// rejected by Resolve before this point.
        /// </summary>
        public string TryGetFileUri(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            if (!relativePath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                return null;
            string full = Resolve(relativePath);
            if (full == null) return null;
            // Hand-built file:// URI (System.Uri would need a System.dll
            // reference). full is canonical + contained. Percent-encode
            // everything outside the unreserved set (keeping '/' and the
            // drive ':'), including '%' itself so a literal "%2e%2e" in a
            // filename can never be reinterpreted as traversal by the
            // URI decoder, and non-ASCII as UTF-8 bytes.
            string path = full.Replace('\\', '/');
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            byte[] utf8 = System.Text.Encoding.UTF8.GetBytes(path);
            for (int i = 0; i < utf8.Length; i++)
            {
                byte b = utf8[i];
                char c = (char)b;
                bool safe = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')
                         || (c >= '0' && c <= '9')
                         || c == '/' || c == ':' || c == '-' || c == '.'
                         || c == '_' || c == '~';
                if (safe && b < 128) sb.Append(c);
                else sb.Append('%').Append(b.ToString("X2"));
            }
            string escaped = sb.ToString();
            return escaped.StartsWith("/", StringComparison.Ordinal)
                ? "file://" + escaped
                : "file:///" + escaped;
        }
    }
}

using System;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>Decoded PCM audio, interleaved float samples in [-1,1].</summary>
    public sealed class DecodedAudio
    {
        public int Channels;
        public int SampleRate;
        public float[] Samples; // interleaved by channel
        public int Frames { get { return Channels > 0 ? Samples.Length / Channels : 0; } }
        public float DurationSeconds
        {
            get { return SampleRate > 0 ? (float)Frames / SampleRate : 0f; }
        }
    }

    /// <summary>
    /// Minimal clean-room WAV (RIFF) decoder — the reason Live audio needs
    /// no native codec for crowd audio (design §9; OGG music uses the allowlisted file:// loader in LiveAudio). Supports PCM
    /// 8/16/24/32-bit integer and 32-bit IEEE float, mono/stereo (any
    /// channel count passes through interleaved), fmt/data chunk walking
    /// with odd-size padding, and WAVE_FORMAT_EXTENSIBLE sub-format GUIDs
    /// for PCM/float. Anything else returns null (caller safe-disables
    /// that cue). No file IO here: bytes come from SafeModFile only.
    ///
    /// OGG/Vorbis is deliberately NOT decoded: a correct Vorbis decoder is
    /// far too much unaudited code for this block. Music therefore ships /
    /// is converted to .wav at packaging time (see ASSETS-PROVENANCE.md);
    /// .ogg files found at runtime are logged once and skipped.
    /// </summary>
    public static class WavDecoder
    {
        // Sanity caps: crowd cues are seconds long; music a few minutes.
        // 64M samples stereo float = 256MB would already be absurd; cap
        // well below that so a corrupt header cannot force a huge alloc.
        public const int MaxSamples = 48 * 1024 * 1024;
        public const int MaxSampleRate = 192000;

        public static DecodedAudio Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 44) return null;
            if (!TagEquals(bytes, 0, "RIFF") || !TagEquals(bytes, 8, "WAVE"))
                return null;

            int audioFormat = -1;
            int channels = 0;
            int sampleRate = 0;
            int bitsPerSample = 0;
            int dataOffset = -1;
            int dataLength = 0;

            int pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                string tag = Tag(bytes, pos);
                long chunkSize = ReadU32(bytes, pos + 4);
                int body = pos + 8;
                if (chunkSize < 0 || body + chunkSize > bytes.Length)
                {
                    // Truncated final chunk: only usable if it is data.
                    if (tag == "data" && audioFormat > 0)
                    {
                        dataOffset = body;
                        dataLength = bytes.Length - body;
                    }
                    break;
                }
                if (tag == "fmt " && chunkSize >= 16)
                {
                    audioFormat = ReadU16(bytes, body);
                    channels = ReadU16(bytes, body + 2);
                    sampleRate = (int)ReadU32(bytes, body + 4);
                    bitsPerSample = ReadU16(bytes, body + 14);
                    if (audioFormat == 0xFFFE && chunkSize >= 40)
                    {
                        // WAVE_FORMAT_EXTENSIBLE: first 2 bytes of the
                        // SubFormat GUID carry the real format tag.
                        audioFormat = ReadU16(bytes, body + 24);
                    }
                }
                else if (tag == "data")
                {
                    dataOffset = body;
                    dataLength = (int)chunkSize;
                    break; // data is last for our purposes
                }
                long next = body + chunkSize + (chunkSize & 1); // word-aligned
                if (next <= pos || next > bytes.Length) break;
                pos = (int)next;
            }

            if (dataOffset < 0 || channels < 1 || channels > 8
                || sampleRate < 4000 || sampleRate > MaxSampleRate)
                return null;
            bool isPcm = audioFormat == 1;
            bool isFloat = audioFormat == 3;
            if (!isPcm && !isFloat) return null;
            if (isPcm && bitsPerSample != 8 && bitsPerSample != 16
                && bitsPerSample != 24 && bitsPerSample != 32)
                return null;
            if (isFloat && bitsPerSample != 32) return null;

            int bytesPerSample = bitsPerSample / 8;
            int frameSize = bytesPerSample * channels;
            if (frameSize <= 0) return null;
            int frames = dataLength / frameSize;
            long totalSamples = (long)frames * channels;
            if (frames <= 0 || totalSamples > MaxSamples) return null;

            var samples = new float[totalSamples];
            int src = dataOffset;
            for (long i = 0; i < totalSamples; i++)
            {
                samples[i] = ReadSample(bytes, src, bitsPerSample, isFloat);
                src += bytesPerSample;
            }
            return new DecodedAudio
            {
                Channels = channels,
                SampleRate = sampleRate,
                Samples = samples,
            };
        }

        private static float ReadSample(byte[] b, int offset, int bits, bool isFloat)
        {
            if (isFloat)
            {
                // Little-endian IEEE 754 single, assembled without BitConverter
                // endianness assumptions.
                int bits32 = b[offset] | (b[offset + 1] << 8)
                           | (b[offset + 2] << 16) | (b[offset + 3] << 24);
                float v = Int32BitsToSingle(bits32);
                if (float.IsNaN(v) || float.IsInfinity(v)) return 0f;
                return v < -1f ? -1f : v > 1f ? 1f : v;
            }
            switch (bits)
            {
                case 8: // unsigned
                    return (b[offset] - 128) / 128f;
                case 16:
                    {
                        int v = (short)(b[offset] | (b[offset + 1] << 8));
                        return v / 32768f;
                    }
                case 24:
                    {
                        int v = b[offset] | (b[offset + 1] << 8)
                              | (b[offset + 2] << 16);
                        if ((v & 0x800000) != 0) v |= unchecked((int)0xFF000000);
                        return v / 8388608f;
                    }
                default: // 32
                    {
                        int v = b[offset] | (b[offset + 1] << 8)
                              | (b[offset + 2] << 16) | (b[offset + 3] << 24);
                        return v / 2147483648f;
                    }
            }
        }

        private static float Int32BitsToSingle(int bits)
        {
            // Avoid BitConverter (System.dll surface); reinterpret via a
            // tiny explicit union using arrays is also heavy. Use the
            // arithmetic route: sign/exponent/mantissa.
            if (bits == 0) return 0f;
            int sign = bits < 0 ? -1 : 1;
            int exponent = ((bits >> 23) & 0xFF) - 127;
            int mantissa = bits & 0x7FFFFF;
            if (exponent == 128) return sign > 0 ? float.PositiveInfinity
                                                 : float.NegativeInfinity;
            double value;
            if (exponent == -127)
                value = mantissa / 8388608.0 * Math.Pow(2, -126); // subnormal
            else
                value = (1.0 + mantissa / 8388608.0) * Math.Pow(2, exponent);
            return (float)(sign * value);
        }

        private static bool TagEquals(byte[] b, int offset, string tag)
        {
            if (offset + 4 > b.Length) return false;
            for (int i = 0; i < 4; i++)
                if (b[offset + i] != (byte)tag[i]) return false;
            return true;
        }

        private static string Tag(byte[] b, int offset)
        {
            return new string(new[]
            {
                (char)b[offset], (char)b[offset + 1],
                (char)b[offset + 2], (char)b[offset + 3],
            });
        }

        private static int ReadU16(byte[] b, int offset)
        {
            return b[offset] | (b[offset + 1] << 8);
        }

        private static long ReadU32(byte[] b, int offset)
        {
            return (long)((uint)b[offset] | ((uint)b[offset + 1] << 8)
                        | ((uint)b[offset + 2] << 16) | ((uint)b[offset + 3] << 24));
        }
    }

    /// <summary>
    /// Bounty signal workaround (pure part). The game's public
    /// Unit.C_Data.GoldDropBeingKilledGetValue() is the gold a killer
    /// receives — base kill gold plus any bounty growth. The first value
    /// observed for an athlete in a battle is treated as their baseline
    /// (battle start, before feeding), and bounty = growth above baseline.
    /// This needs no reflection and no private fields. Caveat: if the
    /// first poll happens after an athlete already grew, their baseline is
    /// inflated and the aura fires late/never for them — safe direction.
    /// </summary>
    public sealed class BountyTracker
    {
        private readonly System.Collections.Generic.Dictionary<string, int>
            _baseline = new System.Collections.Generic.Dictionary<string, int>();

        public void Reset() { _baseline.Clear(); }

        /// <summary>Returns bounty-above-baseline for this athlete (>= 0).</summary>
        public int Observe(string athleteId, int goldDrop)
        {
            if (string.IsNullOrEmpty(athleteId) || goldDrop < 0) return 0;
            int baseline;
            if (!_baseline.TryGetValue(athleteId, out baseline))
            {
                _baseline[athleteId] = goldDrop;
                return 0;
            }
            // Baseline only ever moves down (e.g. first poll caught a
            // temporary buff): keeps bounty honest, never negative.
            if (goldDrop < baseline)
            {
                _baseline[athleteId] = goldDrop;
                return 0;
            }
            return goldDrop - baseline;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Crowd audio + four-phase match music (design §9–§10).
    ///
    /// Decoding: crowd WAV via our own WavDecoder over SafeModFile bytes
    /// into AudioClip.Create/SetData (unchanged). Music phases ship as
    /// original .ogg and load through the SINGLE allowlisted
    /// UnityWebRequestMultimedia call site in this file (approved by Li,
    /// 2026-12-09): the URI comes only from SafeModFile.TryGetFileUri,
    /// which emits file:// URIs for .ogg files contained in the mod
    /// folder and rejects http/https, absolute paths and ".." escapes.
    /// If the OGG load fails, we fall back to a packaged .wav of the
    /// same phase; if neither works the phase is inert and logged.
    ///
    /// Native BGM: we do not touch the game's Wwise/custom-BGM state
    /// (no verified public pause/restore API yet), so there is nothing to
    /// restore; our music is additive at MusicVolume. If playtest shows
    /// double-music, the fix is native integration, tracked in README.
    /// Volumes are settings multipliers only (native SFX/BGM volume reads
    /// are an open API question).
    ///
    /// Asset layout (personal-use package, see provenance doc):
    ///   Assets/Live/Audio/{murmur,applause,gasp,sigh}.wav
    ///   Assets/Live/Audio/{cheer_big,cheer_soft}_{0,1,2}.wav
    ///   Assets/Live/Music/{BP,Player,Enemy,Inner}.ogg  (.wav = fallback)
    /// </summary>
    internal sealed class LiveAudio : ILiveAudio
    {
        private const int MaxVoices = 6;
        private const float CrossfadeSeconds = 1.25f;

        private readonly SafeModFile _files;
        private readonly LiveSettings _settings;
        private readonly Dictionary<string, AudioClip> _clipCache =
            new Dictionary<string, AudioClip>();
        private readonly HashSet<string> _loggedMissing = new HashSet<string>();
        private readonly Dictionary<string, float> _cueCooldownUntil =
            new Dictionary<string, float>();
        private readonly System.Random _rng = new System.Random();

        private GameObject _host;
        private AudioSource[] _voices;
        private AudioSource _murmur;
        private AudioSource _musicA;
        private AudioSource _musicB;
        private bool _musicOnA = true;
        private MusicPhase _phase = MusicPhase.None;
        private float _fadeElapsed = -1f; // <0 = not fading
        private float _clock;
        private bool _healthy;
        // Pending async OGG music load (single allowlisted call site).
        private UnityWebRequest _oggRequest;
        private MusicPhase _oggPhase = MusicPhase.None;
        private string _oggName;
        private MusicPhase _desiredPhase = MusicPhase.None;

        public LiveAudio(string modFolder, LiveSettings settings)
        {
            _files = new SafeModFile(modFolder);
            _settings = settings ?? LiveSettings.Defaults();
        }

        public bool Healthy { get { return _healthy; } }
        public MusicPhase Phase { get { return _phase; } }

        public bool Attach()
        {
            if (_host != null) return _healthy;
            try
            {
                _host = new GameObject("GodfatherAIO.LiveAudio");
                _host.hideFlags = HideFlags.HideAndDontSave;
                _voices = new AudioSource[MaxVoices];
                for (int i = 0; i < MaxVoices; i++)
                {
                    _voices[i] = _host.AddComponent<AudioSource>();
                    _voices[i].playOnAwake = false;
                    _voices[i].loop = false;
                }
                _murmur = _host.AddComponent<AudioSource>();
                _murmur.playOnAwake = false;
                _murmur.loop = true;
                _musicA = _host.AddComponent<AudioSource>();
                _musicB = _host.AddComponent<AudioSource>();
                _musicA.playOnAwake = false;
                _musicB.playOnAwake = false;
                _musicA.loop = true;
                _musicB.loop = true;
                _healthy = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Audio attach failed: "
                                 + ex.Message);
                _healthy = false;
                return false;
            }
        }

        // ---- Crowd ----

        public void PlayCrowdCue(string cue, float intensity)
        {
            try
            {
                if (!_healthy || !_settings.CrowdAudioActive
                    || string.IsNullOrEmpty(cue))
                    return;
                float until;
                if (_cueCooldownUntil.TryGetValue(cue, out until)
                    && _clock < until)
                    return;
                AudioClip clip = LoadCue(cue);
                if (clip == null) return;
                AudioSource voice = FreeVoice();
                if (voice == null) return; // voice cap: drop, audio is lossy
                float vol = _settings.EffectiveCrowdVolume
                          * Mathf.Clamp(0.35f + 0.65f * intensity, 0f, 1f);
                voice.clip = clip;
                voice.volume = vol;
                voice.pitch = 0.97f + (float)_rng.NextDouble() * 0.06f;
                voice.Play();
                _cueCooldownUntil[cue] = _clock + CooldownFor(cue);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Crowd cue failed: "
                                 + ex.Message);
            }
        }

        public void OnEvent(LiveEvent ev, float momentumAbs)
        {
            string cue = FxManifest.CrowdCueForEvent(ev);
            if (cue != null)
                PlayCrowdCue(cue, 0.4f + 0.6f * Mathf.Clamp01(momentumAbs));
        }

        /// <summary>Murmur loop level 0..1 (momentum-scaled by caller).</summary>
        public void SetMurmurLevel(float level)
        {
            try
            {
                if (!_healthy || _murmur == null) return;
                if (!_settings.CrowdAudioActive || _settings.AudioMuted || level <= 0.01f)
                {
                    if (_murmur.isPlaying) _murmur.Stop();
                    return;
                }
                if (_murmur.clip == null)
                    _murmur.clip = LoadClip("Assets/Live/Audio/murmur.wav");
                if (_murmur.clip == null) return;
                _murmur.volume = _settings.EffectiveCrowdVolume
                               * Mathf.Clamp01(level) * 0.5f;
                if (!_murmur.isPlaying) _murmur.Play();
            }
            catch (Exception)
            {
                // Murmur is ambience; never break the battle for it.
            }
        }

        private static float CooldownFor(string cue)
        {
            switch (cue)
            {
                case "cheer_big": return 4f;
                case "applause": return 5f;
                case "gasp": return 3f;
                case "sigh": return 5f;
                default: return 1.6f; // cheer_soft etc.
            }
        }

        private AudioSource FreeVoice()
        {
            if (_voices == null) return null;
            foreach (AudioSource voice in _voices)
                if (!voice.isPlaying) return voice;
            return null;
        }

        private AudioClip LoadCue(string cue)
        {
            // Variant cues ship as cue_0..2.wav; single cues as cue.wav.
            if (cue == "cheer_big" || cue == "cheer_soft")
            {
                int start = _rng.Next(3);
                for (int i = 0; i < 3; i++)
                {
                    AudioClip clip = LoadClip("Assets/Live/Audio/" + cue
                                              + "_" + ((start + i) % 3) + ".wav");
                    if (clip != null) return clip;
                }
                LogMissing(cue);
                return null;
            }
            AudioClip single = LoadClip("Assets/Live/Audio/" + cue + ".wav");
            if (single == null) LogMissing(cue);
            return single;
        }

        // ---- Music ----

        public void SetMusicPhase(string phase)
        {
            MusicPhase parsed;
            switch (phase)
            {
                case "BP": parsed = MusicPhase.Bp; break;
                case "Player": parsed = MusicPhase.Player; break;
                case "Enemy": parsed = MusicPhase.Enemy; break;
                case "Inner": parsed = MusicPhase.Inner; break;
                default: parsed = MusicPhase.None; break;
            }
            SetPhase(parsed);
        }

        public void SetPhase(MusicPhase phase)
        {
            try
            {
                if (!_healthy) return;
                if (!_settings.MatchMusicActive || phase == MusicPhase.None)
                {
                    _desiredPhase = MusicPhase.None;
                    _phase = MusicPhase.None;
                    CancelOggLoad("music off/none");
                    StopMusic();
                    return;
                }
                if (phase == _phase || phase == _desiredPhase) return;
                _desiredPhase = phase;
                string name = MusicPhaseResolver.TrackFileName(phase);
                string cacheKey = "music:" + name;
                AudioClip cached;
                if (_clipCache.TryGetValue(cacheKey, out cached) && cached != null)
                {
                    Debug.Log("[GodfatherAIO][Live] Music phase " + name
                              + " from cache.");
                    StartMusicClip(cached, phase);
                    return;
                }
                string oggRel = "Assets/Live/Music/" + name + ".ogg";
                if (_files.Exists(oggRel))
                {
                    StartOggLoad(phase, name, oggRel);
                    return; // previous phase keeps playing until loaded
                }
                Debug.Log("[GodfatherAIO][Live] Music phase " + name
                          + ": no .ogg packaged, trying .wav fallback.");
                if (!TryStartWavFallback(phase, name))
                    LogMissing("music:" + name);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Music phase failed: "
                                 + ex.Message);
            }
        }

        private void StartMusicClip(AudioClip clip, MusicPhase phase)
        {
            _phase = phase;
            AudioSource incoming = _musicOnA ? _musicB : _musicA;
            incoming.clip = clip;
            incoming.volume = 0f;
            incoming.Play();
            _musicOnA = !_musicOnA;
            _fadeElapsed = 0f;
        }

        private bool TryStartWavFallback(MusicPhase phase, string name)
        {
            AudioClip clip = LoadClip("Assets/Live/Music/" + name + ".wav");
            if (clip == null) return false;
            _clipCache["music:" + name] = clip;
            Debug.Log("[GodfatherAIO][Live] Music phase " + name
                      + " playing from .wav fallback.");
            StartMusicClip(clip, phase);
            return true;
        }

        /// <summary>
        /// THE single allowlisted UnityWebRequest call site in the whole
        /// mod (approved by Li, 2026-12-09). Audit invariants:
        ///  - uri comes only from SafeModFile.TryGetFileUri(relative .ogg
        ///    path), which enforces mod-folder containment and .ogg-only;
        ///  - we re-verify the file:// scheme here before the call;
        ///  - no caller-supplied URL ever reaches this method: phase/name
        ///    come from the fixed MusicPhaseResolver table.
        /// </summary>
        private void StartOggLoad(MusicPhase phase, string name, string oggRel)
        {
            CancelOggLoad("superseded by " + name);
            string uri = _files.TryGetFileUri(oggRel);
            if (uri == null
                || !uri.StartsWith("file://", StringComparison.Ordinal)
                || uri.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("[GodfatherAIO][Live] OGG URI rejected for "
                                 + oggRel + "; trying .wav fallback.");
                if (!TryStartWavFallback(phase, name))
                    LogMissing("music:" + name);
                return;
            }
            Debug.Log("[GodfatherAIO][Live] Loading music phase " + name
                      + " from contained file:// OGG (" + oggRel + ").");
            _oggRequest = UnityWebRequestMultimedia.GetAudioClip(
                uri, AudioType.OGGVORBIS);
            _oggPhase = phase;
            _oggName = name;
            _oggRequest.SendWebRequest();
        }

        private void CancelOggLoad(string reason)
        {
            if (_oggRequest == null) return;
            Debug.Log("[GodfatherAIO][Live] Cancelling pending OGG load ("
                      + _oggName + "): " + reason + ".");
            try { _oggRequest.Abort(); } catch (Exception) { }
            try { _oggRequest.Dispose(); } catch (Exception) { }
            _oggRequest = null;
            _oggPhase = MusicPhase.None;
            _oggName = null;
        }

        /// <summary>Polled from Tick; completes/fails the pending OGG load.</summary>
        private void PollOggLoad()
        {
            if (_oggRequest == null || !_oggRequest.isDone) return;
            UnityWebRequest req = _oggRequest;
            MusicPhase phase = _oggPhase;
            string name = _oggName;
            _oggRequest = null;
            _oggPhase = MusicPhase.None;
            _oggName = null;
            try
            {
                AudioClip clip = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    DownloadHandlerAudioClip handler =
                        req.downloadHandler as DownloadHandlerAudioClip;
                    if (handler != null) clip = handler.audioClip;
                }
                if (clip != null)
                {
                    Debug.Log("[GodfatherAIO][Live] OGG music phase " + name
                              + " loaded (" + clip.length.ToString("0.0")
                              + "s, " + clip.frequency + "Hz, "
                              + clip.channels + "ch).");
                    _clipCache["music:" + name] = clip;
                    if (_settings.MatchMusicActive && _desiredPhase == phase)
                        StartMusicClip(clip, phase);
                    else
                        Debug.Log("[GodfatherAIO][Live] OGG phase " + name
                                  + " loaded but no longer desired; cached only.");
                    return;
                }
                Debug.LogWarning("[GodfatherAIO][Live] OGG load failed for "
                                 + name + " (result=" + req.result
                                 + ", error=" + (req.error ?? "none")
                                 + "); trying .wav fallback.");
                if (_settings.MatchMusicActive && _desiredPhase == phase
                    && !TryStartWavFallback(phase, name))
                    LogMissing("music:" + name);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] OGG completion failed for "
                                 + name + ": " + ex.Message
                                 + "; trying .wav fallback.");
                if (_settings.MatchMusicActive && _desiredPhase == phase)
                    TryStartWavFallback(phase, name);
            }
            finally
            {
                try { req.Dispose(); } catch (Exception) { }
            }
        }

        private void StopMusic()
        {
            if (_musicA != null) _musicA.Stop();
            if (_musicB != null) _musicB.Stop();
            _fadeElapsed = -1f;
        }

        public void Tick(float dtSeconds)
        {
            if (!_healthy || dtSeconds <= 0f) return;
            _clock += dtSeconds;
            PollOggLoad();
            if (_fadeElapsed < 0f)
            {
                // Steady state: keep the playing source at the current
                // (mute-aware) volume so toolbar mute/unmute and slider
                // changes apply immediately, not only during a crossfade.
                AudioSource steady = _musicOnA ? _musicA : _musicB;
                if (steady != null && steady.isPlaying)
                    steady.volume = _settings.EffectiveMusicVolume * 0.8f;
                if (_settings.AudioMuted && _murmur != null && _murmur.isPlaying)
                    _murmur.Stop();
                return;
            }
            _fadeElapsed += dtSeconds;
            float t = _fadeElapsed / CrossfadeSeconds;
            float fadeOut, fadeIn;
            MusicPhaseResolver.CrossfadeGains(t, out fadeOut, out fadeIn);
            AudioSource current = _musicOnA ? _musicA : _musicB;
            AudioSource previous = _musicOnA ? _musicB : _musicA;
            float baseVol = _settings.EffectiveMusicVolume * 0.8f;
            if (current != null) current.volume = baseVol * fadeIn;
            if (previous != null) previous.volume = baseVol * fadeOut;
            if (t >= 1f)
            {
                if (previous != null) previous.Stop();
                _fadeElapsed = -1f;
            }
        }

        /// <summary>
        /// Stops everything and releases clips/host. Native BGM was never
        /// modified, so there is nothing to restore (see class summary).
        /// </summary>
        public void StopAllAndRestoreNative()
        {
            try
            {
                CancelOggLoad("audio teardown");
                _desiredPhase = MusicPhase.None;
                StopMusic();
                if (_murmur != null) _murmur.Stop();
                if (_voices != null)
                    foreach (AudioSource voice in _voices)
                        if (voice != null) voice.Stop();
                foreach (KeyValuePair<string, AudioClip> kv in _clipCache)
                    if (kv.Value != null)
                        UnityEngine.Object.Destroy(kv.Value);
                _clipCache.Clear();
                if (_host != null)
                    UnityEngine.Object.Destroy(_host);
            }
            catch (Exception)
            {
                // Teardown must not throw into battle exit.
            }
            _host = null;
            _voices = null;
            _murmur = null;
            _musicA = null;
            _musicB = null;
            _phase = MusicPhase.None;
            _healthy = false;
        }

        private AudioClip LoadClip(string relativePath)
        {
            AudioClip cached;
            if (_clipCache.TryGetValue(relativePath, out cached))
                return cached;
            byte[] bytes = _files.ReadBytes(relativePath);
            if (bytes == null) return null;
            DecodedAudio decoded = WavDecoder.Decode(bytes);
            if (decoded == null)
            {
                if (_loggedMissing.Add("decode:" + relativePath))
                    Debug.LogWarning("[GodfatherAIO][Live] Could not decode WAV "
                                     + relativePath + "; cue inert.");
                return null;
            }
            try
            {
                AudioClip clip = AudioClip.Create(
                    relativePath, decoded.Frames, decoded.Channels,
                    decoded.SampleRate, false);
                clip.SetData(decoded.Samples, 0);
                _clipCache[relativePath] = clip;
                return clip;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] AudioClip create failed for "
                                 + relativePath + ": " + ex.Message);
                return null;
            }
        }

        private void LogMissing(string key)
        {
            if (_loggedMissing.Add(key))
                Debug.Log("[GodfatherAIO][Live] Audio asset missing for '"
                          + key + "' under Assets/Live; inert.");
        }
    }
}

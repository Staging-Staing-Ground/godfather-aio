using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Frame-sequence FX player (design §8). Manifest-driven via
    /// FxManifest; frames are PNGs read through SafeModFile only and
    /// decoded with Texture2D.LoadImage (ImageConversion module — parent
    /// build must reference UnityEngine.ImageConversionModule.dll).
    /// Rendering is pooled FairyGUI GImages on a click-through root above
    /// the danmaku layer. At most 2 concurrent one-shot clips; a headline
    /// pre-empts the oldest minor clip. Bounty auras loop on side-rail
    /// slots (portrait bounds are not public API — see README unknowns),
    /// enemy side tinted red from the single blue master sequence.
    /// Every failure disables only the affected clip (logged once).
    /// </summary>
    internal sealed class FxPlayer
    {
        private sealed class LoadedClip
        {
            public FxClipDef Def;
            public Texture2D[] Frames;   // null entries = missing frame
            public NTexture[] Textures;
            public bool Failed;
        }

        private sealed class ActiveClip
        {
            public LoadedClip Clip;
            public GImage Image;
            public float Elapsed;
            public int LastFrame = -1;
        }

        private sealed class AuraSlot
        {
            public string AthleteId;
            public LiveSide Side;
            public GImage Image;
            public float Elapsed;
            public int LastFrame = -1;
        }

        private readonly SafeModFile _files;
        private readonly Dictionary<string, FxClipDef> _defs =
            new Dictionary<string, FxClipDef>();
        private readonly Dictionary<string, LoadedClip> _cache =
            new Dictionary<string, LoadedClip>();
        private readonly List<ActiveClip> _active = new List<ActiveClip>();
        private readonly List<AuraSlot> _auras = new List<AuraSlot>();
        private readonly HashSet<string> _loggedMissing = new HashSet<string>();
        private GComponent _root;
        private bool _healthy;

        public FxPlayer(string modFolder)
        {
            _files = new SafeModFile(modFolder);
            foreach (FxClipDef def in FxManifest.BuiltInClips())
                _defs[def.Id] = def;
        }

        public bool Healthy { get { return _healthy; } }
        public int ActiveCount { get { return _active.Count; } }
        public int AuraCount { get { return _auras.Count; } }

        public bool Attach()
        {
            if (_root != null) { _root.visible = true; return _healthy; }
            try
            {
                if (GRoot.inst == null) { _healthy = false; return false; }
                _root = new GComponent();
                _root.touchable = false;
                _root.SetSize(GRoot.inst.width, GRoot.inst.height);
                GRoot.inst.AddChild(_root);
                _healthy = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] FX attach failed: " + ex.Message);
                _healthy = false;
                _root = null;
                return false;
            }
        }

        /// <summary>Plays the clip mapped from an event, if any.</summary>
        public void OnEvent(LiveEvent ev, LiveSettings settings)
        {
            try
            {
                string id = FxManifest.ClipIdForEvent(ev, settings);
                if (id != null) Play(id);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] FX event failed: " + ex.Message);
            }
        }

        public bool Play(string clipId)
        {
            if (!_healthy || _root == null || clipId == null) return false;
            LoadedClip clip = Load(clipId);
            if (clip == null || clip.Failed) return false;

            // Concurrency cap: headline pre-empts oldest minor; minor
            // drops when two clips already run (chat/FX are lossy).
            if (_active.Count >= 2)
            {
                if (clip.Def.Priority < LivePriority.Headline) return false;
                StopAt(0);
            }

            var image = new GImage();
            image.touchable = false;
            Place(image, clip.Def, clip.Def.AnchorX, clip.Def.AnchorY);
            _root.AddChild(image);
            var active = new ActiveClip { Clip = clip, Image = image };
            _active.Add(active);
            ApplyFrame(active, 0);
            return true;
        }

        /// <summary>
        /// Reconciles looping bounty auras with the snapshot: athletes at
        /// or above the bounty threshold get an aura slot on their side
        /// rail; others are removed. Slot order follows snapshot order.
        /// </summary>
        public void SyncBountyAuras(BattleSnapshot snap, LiveSettings settings)
        {
            try
            {
                if (!_healthy || _root == null || snap == null
                    || settings == null || !settings.BountyAuraActive)
                {
                    ClearAuras();
                    return;
                }
                var wanted = new List<AthleteSnapshot>();
                foreach (AthleteSnapshot a in snap.Athletes)
                {
                    if (a != null && a.Alive
                        && a.Bounty >= SnapshotDiffTracker.BountyHighThreshold)
                        wanted.Add(a);
                }
                // Remove stale.
                for (int i = _auras.Count - 1; i >= 0; i--)
                {
                    bool keep = false;
                    foreach (AthleteSnapshot a in wanted)
                        if (a.Id == _auras[i].AthleteId) keep = true;
                    if (!keep)
                    {
                        _auras[i].Image.RemoveFromParent();
                        _auras.RemoveAt(i);
                    }
                }
                // Add new (cap 4 auras to bound texture churn).
                LoadedClip aura = null;
                foreach (AthleteSnapshot a in wanted)
                {
                    if (_auras.Count >= 4) break;
                    bool exists = false;
                    foreach (AuraSlot slot in _auras)
                        if (slot.AthleteId == a.Id) exists = true;
                    if (exists) continue;
                    if (aura == null) aura = Load(FxManifest.AuraClipId);
                    if (aura == null || aura.Failed) return;
                    var image = new GImage();
                    image.touchable = false;
                    // Enemy side: red tint over the blue master frames.
                    image.color = a.Side == LiveSide.Enemy
                        ? new Color(1f, 0.35f, 0.3f, 0.95f)
                        : new Color(0.65f, 0.85f, 1f, 0.95f);
                    _root.AddChild(image);
                    _auras.Add(new AuraSlot
                    {
                        AthleteId = a.Id,
                        Side = a.Side,
                        Image = image,
                    });
                }
                LayoutAuras();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Bounty aura sync failed: "
                                 + ex.Message);
                ClearAuras();
            }
        }

        private void LayoutAuras()
        {
            // Side rails: player left, enemy right, stacked from y=0.18.
            // (Portrait-anchored placement needs portrait bounds, which are
            // not public API; rails keep the signal visible and honest.)
            int playerSlot = 0, enemySlot = 0;
            LoadedClip aura = Load(FxManifest.AuraClipId);
            if (aura == null) return;
            foreach (AuraSlot slot in _auras)
            {
                int index = slot.Side == LiveSide.Enemy ? enemySlot++ : playerSlot++;
                float x = slot.Side == LiveSide.Enemy ? 0.93f : 0.07f;
                float y = 0.20f + index * 0.17f;
                Place(slot.Image, aura.Def, x, y);
            }
        }

        public void Tick(float dtSeconds)
        {
            if (_root == null || dtSeconds <= 0f) return;
            try
            {
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    ActiveClip active = _active[i];
                    active.Elapsed += dtSeconds;
                    int frame = (int)(active.Elapsed * active.Clip.Def.Fps);
                    if (frame >= active.Clip.Def.FrameCount)
                    {
                        StopAt(i);
                        continue;
                    }
                    if (frame != active.LastFrame)
                        ApplyFrame(active, frame);
                }
                LoadedClip aura = _auras.Count > 0
                    ? Load(FxManifest.AuraClipId) : null;
                if (aura != null && !aura.Failed)
                {
                    foreach (AuraSlot slot in _auras)
                    {
                        slot.Elapsed += dtSeconds;
                        int frame = (int)(slot.Elapsed * aura.Def.Fps)
                                    % Math.Max(1, aura.Def.FrameCount);
                        if (frame != slot.LastFrame)
                        {
                            slot.LastFrame = frame;
                            NTexture tex = aura.Textures[frame];
                            if (tex != null) slot.Image.texture = tex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] FX tick failed: " + ex.Message);
                ClearActive();
                ClearAuras();
            }
        }

        public void Detach()
        {
            ClearActive();
            ClearAuras();
            // Cached textures belong to the battle session; dispose so a
            // long session does not accumulate GPU memory across matches.
            foreach (KeyValuePair<string, LoadedClip> kv in _cache)
            {
                if (kv.Value.Frames == null) continue;
                foreach (Texture2D tex in kv.Value.Frames)
                    if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            _cache.Clear();
            if (_root != null)
            {
                _root.RemoveFromParent();
                _root = null;
            }
            _healthy = false;
        }

        private void Place(GImage image, FxClipDef def, float anchorX, float anchorY)
        {
            float rootW = _root.width > 0 ? _root.width : 1920f;
            float rootH = _root.height > 0 ? _root.height : 1080f;
            float w = def.WidthFraction * rootW;
            float h = def.HeightFraction * rootH;
            image.SetSize(w, h);
            image.SetXY(anchorX * rootW - w / 2f, anchorY * rootH - h / 2f);
        }

        private void ApplyFrame(ActiveClip active, int frame)
        {
            active.LastFrame = frame;
            if (frame < 0 || frame >= active.Clip.Textures.Length) return;
            NTexture tex = active.Clip.Textures[frame];
            if (tex != null) active.Image.texture = tex;
        }

        private void StopAt(int index)
        {
            if (index < 0 || index >= _active.Count) return;
            _active[index].Image.RemoveFromParent();
            _active.RemoveAt(index);
        }

        private void ClearActive()
        {
            foreach (ActiveClip active in _active)
                active.Image.RemoveFromParent();
            _active.Clear();
        }

        private void ClearAuras()
        {
            foreach (AuraSlot slot in _auras)
                slot.Image.RemoveFromParent();
            _auras.Clear();
        }

        /// <summary>
        /// Loads (once) and caches a clip's frames. A clip with zero
        /// readable frames is marked Failed and never retried this battle;
        /// partial sequences play with missing frames skipped.
        /// </summary>
        private LoadedClip Load(string clipId)
        {
            LoadedClip cached;
            if (_cache.TryGetValue(clipId, out cached)) return cached;
            FxClipDef def;
            if (!_defs.TryGetValue(clipId, out def)) return null;

            var clip = new LoadedClip
            {
                Def = def,
                Frames = new Texture2D[def.FrameCount],
                Textures = new NTexture[def.FrameCount],
            };
            int loaded = 0;
            for (int i = 0; i < def.FrameCount; i++)
            {
                string rel = def.FramePath(i);
                byte[] bytes = _files.ReadBytes(rel);
                if (bytes == null) continue;
                try
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        clip.Frames[i] = tex;
                        clip.Textures[i] = new NTexture(tex);
                        loaded++;
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(tex);
                    }
                }
                catch (Exception)
                {
                    // Single bad frame must not kill the clip.
                }
            }
            if (loaded == 0)
            {
                clip.Failed = true;
                if (_loggedMissing.Add(clipId))
                    Debug.Log("[GodfatherAIO][Live] FX clip '" + clipId
                              + "' has no readable frames under Assets/Live/Fx; inert.");
            }
            _cache[clipId] = clip;
            return clip;
        }
    }
}

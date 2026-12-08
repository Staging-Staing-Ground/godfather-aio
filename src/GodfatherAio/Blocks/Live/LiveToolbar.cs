using System;
using FairyGUI;
using UnityEngine;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// In-battle danmaku toolbar (Phase 7D): density / opacity / mute
    /// controls plus a collapse handle, top-centre, semi-transparent.
    ///
    /// The toolbar mutates the shared LiveSettings object (the same
    /// instance the director and audio read), so changes apply on-the-go;
    /// LiveBlock additionally records them as session overrides so its
    /// 1 s options refresh does not stomp them (an actual options-menu
    /// change still wins — see LiveBlock). Labels are ZH-first with EN
    /// when the resolved language is English.
    ///
    /// Only the small toolbar bounds are touchable; everything else stays
    /// click-through. Ordering follows the danmaku contract (below
    /// modals/popups) via LiveOverlayOrdering. Every entry point is
    /// exception-guarded: a toolbar failure disables only the toolbar.
    /// </summary>
    internal sealed class LiveToolbar
    {
        private readonly LiveSettings _settings;
        private readonly string _language;
        private readonly Action _onChanged;

        private GComponent _root;
        private GGraph _background;
        private GTextField _densityLabel;
        private GTextField _opacityLabel;
        private GTextField _muteLabel;
        private GTextField _collapseLabel;
        private bool _collapsed;
        private float _lastRootWidth;
        private float _orderingAccumulator;
        private float _idleSeconds;

        public bool Healthy { get; private set; }

        public LiveToolbar(LiveSettings settings, string language,
                           Action onChanged)
        {
            _settings = settings ?? LiveSettings.Defaults();
            _language = language == "en" ? "en" : "zh";
            _onChanged = onChanged;
            _collapsed = !_settings.ToolbarVisible;
        }

        private bool En { get { return _language == "en"; } }

        public bool Attach()
        {
            if (_root != null)
            {
                _root.visible = true;
                return Healthy;
            }
            try
            {
                if (GRoot.inst == null)
                {
                    Healthy = false;
                    return false;
                }
                _root = new GComponent();
                _root.sortingOrder = 0; // below modals, like danmaku
                _root.touchable = true; // bounds are only the toolbar itself
                _background = new GGraph();
                _background.touchable = false;
                _root.AddChild(_background);

                _densityLabel = MakeButton(OnDensityClicked);
                _opacityLabel = MakeButton(OnOpacityClicked);
                _muteLabel = MakeButton(OnMuteClicked);
                _collapseLabel = MakeButton(OnCollapseClicked);

                Layout();
                RefreshLabels();
                GRoot.inst.AddChild(_root);
                LiveOverlayOrdering.EnsureBelowModals(_root);
                Healthy = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Toolbar attach failed, "
                                 + "disabling toolbar: " + ex.Message);
                Healthy = false;
                Detach();
                return false;
            }
        }

        private GTextField MakeButton(EventCallback0 handler)
        {
            var field = new GTextField();
            field.touchable = true;
            field.onClick.Add(handler);
            _root.AddChild(field);
            return field;
        }

        /// <summary>Re-reads settings into button labels (after toolbar or
        /// options-menu changes).</summary>
        public void RefreshLabels()
        {
            if (_root == null) return;
            try
            {
                float rootH = GRoot.inst != null ? GRoot.inst.height : 1080f;
                SetLabel(_densityLabel,
                    (En ? "Chat x" : "弹幕×") + _settings.Density, rootH);
                SetLabel(_opacityLabel,
                    (En ? "Opacity " : "透明")
                    + Math.Round(_settings.Opacity * 100f).ToString("0") + "%",
                    rootH);
                SetLabel(_muteLabel,
                    _settings.AudioMuted
                        ? (En ? "Unmute" : "取消静音")
                        : (En ? "Mute" : "静音"),
                    rootH);
                SetLabel(_collapseLabel, _collapsed ? "＋" : "－", rootH);
                _densityLabel.visible = !_collapsed;
                _opacityLabel.visible = !_collapsed;
                _muteLabel.visible = !_collapsed;
                Layout();
            }
            catch (Exception)
            {
                // Labels are cosmetic; keep the toolbar alive.
            }
        }

        private void SetLabel(GTextField field, string text, float rootH)
        {
            if (field == null) return;
            field.text = text;
            FairyGuiDanmakuSurface.ApplyTextStyle(
                field, 20, rootH, true, Color.white);
        }

        private void Layout()
        {
            if (_root == null || GRoot.inst == null) return;
            float rootW = GRoot.inst.width > 0 ? GRoot.inst.width : 1920f;
            float rootH = GRoot.inst.height > 0 ? GRoot.inst.height : 1080f;
            _lastRootWidth = rootW;
            float scale = LiveLayoutMath.FontScale(rootH);
            float height = 36f * scale;
            float pad = 14f * scale;
            float gap = 18f * scale;

            GTextField[] buttons = _collapsed
                ? new[] { _collapseLabel }
                : new[] { _densityLabel, _opacityLabel, _muteLabel, _collapseLabel };
            float width = pad * 2f;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                float w = Math.Max(28f * scale, buttons[i].textWidth);
                buttons[i].SetSize(w, height);
                if (i > 0) width += gap;
                width += w;
            }
            _root.SetSize(width, height);
            _root.SetXY((rootW - width) * 0.5f, 8f * scale);
            _background.DrawRoundRect(width, height,
                new Color(0.05f, 0.05f, 0.08f, 0.55f),
                new float[] { 10f, 10f, 10f, 10f });
            _background.SetXY(0f, 0f);

            float x = pad;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                buttons[i].SetXY(x, height * 0.14f);
                x += buttons[i].width + gap;
            }
        }

        public void Tick(float dtSeconds)
        {
            if (_root == null || dtSeconds <= 0f) return;
            try
            {
                // Auto-dim when idle so the cluster does not sit bright
                // over the battle; any click restores full alpha.
                _idleSeconds += dtSeconds;
                _root.alpha = _idleSeconds > 6f ? 0.45f : 1f;

                if (GRoot.inst != null
                    && Math.Abs(GRoot.inst.width - _lastRootWidth) >= 1f)
                    Layout(); // resize: recentre + rescale
                _orderingAccumulator += dtSeconds;
                if (_orderingAccumulator >= 0.5f)
                {
                    _orderingAccumulator = 0f;
                    LiveOverlayOrdering.EnsureBelowModals(_root);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Toolbar tick failed: "
                                 + ex.Message);
                Healthy = false;
                Detach();
            }
        }

        private void Changed()
        {
            _idleSeconds = 0f;
            _settings.Normalize();
            RefreshLabels();
            try { if (_onChanged != null) _onChanged(); }
            catch (Exception) { /* session callback must not kill toolbar */ }
        }

        private void OnDensityClicked()
        {
            _settings.CycleDensity();
            Changed();
        }

        private void OnOpacityClicked()
        {
            _settings.CycleOpacity();
            Changed();
        }

        private void OnMuteClicked()
        {
            _settings.ToggleMute();
            Changed();
        }

        private void OnCollapseClicked()
        {
            _collapsed = !_collapsed;
            _settings.ToolbarVisible = !_collapsed;
            Changed();
        }

        public void Detach()
        {
            try
            {
                if (_densityLabel != null) _densityLabel.onClick.Remove(OnDensityClicked);
                if (_opacityLabel != null) _opacityLabel.onClick.Remove(OnOpacityClicked);
                if (_muteLabel != null) _muteLabel.onClick.Remove(OnMuteClicked);
                if (_collapseLabel != null) _collapseLabel.onClick.Remove(OnCollapseClicked);
                if (_root != null) _root.RemoveFromParent();
            }
            catch (Exception) { /* teardown must not throw */ }
            _root = null;
            _background = null;
            _densityLabel = null;
            _opacityLabel = null;
            _muteLabel = null;
            _collapseLabel = null;
            Healthy = false;
        }
    }
}

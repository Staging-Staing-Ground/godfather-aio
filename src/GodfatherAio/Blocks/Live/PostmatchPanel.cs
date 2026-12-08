using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Post-match chat panel rendering (design §12): a click-through
    /// right-side column over the settlement screen. Lines from
    /// PostmatchDirector reveal on their RevealDelaySeconds schedule,
    /// newest at the bottom, older lines dimming; the panel fades out
    /// and detaches itself after the script plus a hold period, or
    /// immediately on Detach (next battle / block disable).
    ///
    /// Geometry is viewport fractions; the panel occupies x 0.68..0.985,
    /// y 0.10..0.90 so it sits beside (not over) the centre settlement
    /// content. Exact settlement layout is an in-game tuning unknown —
    /// fractions are constants here for one-line adjustment.
    /// </summary>
    internal sealed class PostmatchPanel
    {
        private const float PanelLeft = 0.68f;
        private const float PanelTop = 0.10f;
        private const float PanelWidth = 0.305f;
        private const float PanelHeight = 0.80f;
        private const float HoldAfterScriptSeconds = 14f;
        private const float FadeSeconds = 1.2f;
        private const int MaxVisibleLines = 16;

        private sealed class RenderedLine
        {
            public GTextField Field;
            public float RevealAt;
            public bool Shown;
        }

        private readonly List<RenderedLine> _lines = new List<RenderedLine>();
        private GComponent _root;
        private GGraph _background;
        private float _elapsed;
        private float _scriptEnd;
        private float _opacity = 1f;
        private bool _healthy;

        public bool Healthy { get { return _healthy; } }
        public bool Active { get { return _root != null; } }

        /// <summary>Shows a panel script. Returns false when inert.</summary>
        public bool Show(List<PostmatchLine> script, float opacity)
        {
            Detach();
            if (script == null || script.Count == 0) return false;
            try
            {
                if (GRoot.inst == null) { _healthy = false; return false; }
                _opacity = Mathf.Clamp(opacity, 0.2f, 1f);
                float rootW = GRoot.inst.width > 0 ? GRoot.inst.width : 1920f;
                float rootH = GRoot.inst.height > 0 ? GRoot.inst.height : 1080f;

                _root = new GComponent();
                _root.touchable = false; // never block settlement buttons
                _root.SetSize(rootW, rootH);
                _root.alpha = _opacity;
                GRoot.inst.AddChild(_root);

                _background = new GGraph();
                _background.touchable = false;
                _background.DrawRoundRect(
                    PanelWidth * rootW, PanelHeight * rootH,
                    new Color(0.05f, 0.06f, 0.09f, 0.72f),
                    new float[] { 14f, 14f, 14f, 14f });
                _background.SetXY(PanelLeft * rootW, PanelTop * rootH);
                _root.AddChild(_background);

                float lineHeight = PanelHeight * rootH / MaxVisibleLines;
                _scriptEnd = 0f;
                for (int i = 0; i < script.Count; i++)
                {
                    PostmatchLine line = script[i];
                    var field = new GTextField();
                    field.touchable = false;
                    field.text = FormatLine(line);
                    TextFormat format = field.textFormat;
                    format.size = line.Kind == "header" ? 26
                                : line.Kind == "commentary"
                                  || line.Kind == "mvp" ? 21 : 19;
                    format.bold = line.Kind == "header"
                               || line.Kind == "mvp";
                    format.color = ColorFor(line);
                    field.textFormat = format;
                    field.SetSize(PanelWidth * rootW - 24f, lineHeight * 1.9f);
                    field.visible = false;
                    _root.AddChild(field);
                    _lines.Add(new RenderedLine
                    {
                        Field = field,
                        RevealAt = line.RevealDelaySeconds,
                    });
                    if (line.RevealDelaySeconds > _scriptEnd)
                        _scriptEnd = line.RevealDelaySeconds;
                }
                _elapsed = 0f;
                _healthy = true;
                Layout(rootW, rootH);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Post-match panel failed: "
                                 + ex.Message);
                Detach();
                _healthy = false;
                return false;
            }
        }

        /// <summary>
        /// Advances reveal/fade. Returns true while the panel should keep
        /// ticking, false once it has detached itself.
        /// </summary>
        public bool Tick(float dtSeconds)
        {
            if (_root == null) return false;
            try
            {
                _elapsed += Math.Max(0f, dtSeconds);
                float rootW = _root.width > 0 ? _root.width : 1920f;
                float rootH = _root.height > 0 ? _root.height : 1080f;
                bool changed = false;
                foreach (RenderedLine line in _lines)
                {
                    if (!line.Shown && _elapsed >= line.RevealAt)
                    {
                        line.Shown = true;
                        line.Field.visible = true;
                        changed = true;
                    }
                }
                if (changed) Layout(rootW, rootH);

                float fadeStart = _scriptEnd + HoldAfterScriptSeconds;
                if (_elapsed >= fadeStart)
                {
                    float t = (_elapsed - fadeStart) / FadeSeconds;
                    if (t >= 1f)
                    {
                        Detach();
                        return false;
                    }
                    _root.alpha = _opacity * (1f - t);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Post-match tick failed: "
                                 + ex.Message);
                Detach();
                return false;
            }
        }

        public void Detach()
        {
            try
            {
                if (_root != null) _root.RemoveFromParent();
            }
            catch (Exception)
            {
                // Teardown must not throw.
            }
            _root = null;
            _background = null;
            _lines.Clear();
            _healthy = false;
        }

        private void Layout(float rootW, float rootH)
        {
            // Visible lines stack from the panel top; when they overflow
            // the panel, the oldest visible lines hide (chat scroll).
            var visible = new List<RenderedLine>();
            foreach (RenderedLine line in _lines)
                if (line.Shown) visible.Add(line);
            int first = Math.Max(0, visible.Count - MaxVisibleLines);
            float lineHeight = PanelHeight * rootH / MaxVisibleLines;
            for (int i = 0; i < visible.Count; i++)
            {
                RenderedLine line = visible[i];
                if (i < first)
                {
                    line.Field.visible = false;
                    continue;
                }
                line.Field.visible = true;
                int row = i - first;
                line.Field.SetXY(PanelLeft * rootW + 12f,
                                 PanelTop * rootH + 10f + row * lineHeight);
                // Older lines dim slightly; newest is full strength.
                float age = visible.Count - 1 - i;
                line.Field.alpha = Mathf.Clamp(1f - age * 0.045f, 0.55f, 1f);
            }
        }

        private static string FormatLine(PostmatchLine line)
        {
            if (line == null) return string.Empty;
            if (string.IsNullOrEmpty(line.Speaker)) return line.Text ?? string.Empty;
            return line.Speaker + "：" + (line.Text ?? string.Empty);
        }

        private static Color ColorFor(PostmatchLine line)
        {
            switch (line.Kind)
            {
                case "header": return new Color(1f, 0.88f, 0.45f);
                case "commentary": return new Color(0.92f, 0.95f, 1f);
                case "mvp": return new Color(1f, 0.80f, 0.40f);
                case "interview": return new Color(0.80f, 0.95f, 0.85f);
                default:
                    if (line.Side == LiveSide.Player)
                        return new Color(1f, 0.78f, 0.60f);
                    if (line.Side == LiveSide.Enemy)
                        return new Color(0.60f, 0.78f, 1f);
                    return new Color(0.88f, 0.88f, 0.88f);
            }
        }
    }
}

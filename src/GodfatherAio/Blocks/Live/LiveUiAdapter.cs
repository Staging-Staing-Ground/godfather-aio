using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Rendering surface for danmaku. The director/lane logic is pure; this
    /// interface is the seam where FairyGUI (or a test fake) plugs in.
    /// Implementations must be click-through and must never throw into the
    /// battle loop: failures set <see cref="Healthy"/> false and the block
    /// disables only this subsystem (design §2, §6).
    /// </summary>
    public interface IDanmakuSurface
    {
        bool Healthy { get; }
        /// <summary>Attaches (lazily) above battle UI. Safe to call repeatedly.</summary>
        bool Attach();
        void SetVisible(bool visible);
        void SetOpacity(float opacity);
        /// <summary>Shows one scrolling message in the given lane.</summary>
        void ShowScrolling(ChatMessage message, int lane, int laneCount);
        /// <summary>Re-renders the pinned highlight rail for both sides.</summary>
        void ShowHighlights(IList<ChatMessage> playerSide, IList<ChatMessage> enemySide);
        /// <summary>Advances scrolling animation by dt seconds.</summary>
        void Tick(float dtSeconds);
        void Detach();
    }

    /// <summary>
    /// FairyGUI danmaku surface.
    ///
    /// Verified against reference-game/Managed/FairyGUI.dll via ILSpy:
    /// GRoot.inst, GComponent.AddChild/GetChildAt/SetChildIndex,
    /// GObject.{touchable,visible,alpha,x,y,width,height,sortingOrder,
    /// SetXY,SetSize,RemoveFromParent,onClick}, GTextField.{text,
    /// textFormat,color,stroke,strokeColor,shadowOffset,textWidth},
    /// TextFormat.{size,font,color,bold,outline,outlineColor,shadowOffset,
    /// shadowColor}, UIConfig.defaultFont, Window.modal.
    ///
    /// Phase 7D polish:
    ///  - Ordering: sortingOrder stays 0 (nonzero would pin us above the
    ///    modal layer); LiveOverlayOrdering periodically re-seats the root
    ///    above battle UI but below the first modal Window / popup.
    ///  - Font: UIConfig.defaultFont (the game's configured UI font, CJK
    ///    coverage included) + dark stroke/shadow, size scaled by height.
    ///  - Edge fade: per-message alpha over the outer 16% on both sides.
    ///  - Resize: root/lane/highlight geometry recomputed when GRoot size
    ///    changes; measured textWidth drives recycling.
    /// Remaining unknown: exact battle-UI sibling names (ordering is
    /// relative to modals/popups only, which is the part that matters).
    /// </summary>
    public sealed class FairyGuiDanmakuSurface : IDanmakuSurface
    {
        private sealed class ActiveLabel
        {
            public GTextField Field;
            public float SpeedPxPerSecond;
            public int Lane;
            public int LaneCount;
            public float Width;
        }

        private readonly List<ActiveLabel> _active = new List<ActiveLabel>();
        private readonly Stack<GTextField> _pool = new Stack<GTextField>();
        private readonly List<GTextField> _highlightFields = new List<GTextField>();
        private readonly List<GGraph> _highlightBackgrounds = new List<GGraph>();
        private string _highlightSignature = string.Empty;
        private GComponent _root;
        private float _opacity = 1f;
        private float _lastRootWidth;
        private float _lastRootHeight;
        private float _orderingAccumulator;

        public bool Healthy { get; private set; }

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
                _root.touchable = false; // click-through, always
                _root.sortingOrder = 0;  // see class summary: never pin above modals
                _root.SetSize(GRoot.inst.width, GRoot.inst.height);
                _root.alpha = _opacity;
                _lastRootWidth = _root.width;
                _lastRootHeight = _root.height;
                GRoot.inst.AddChild(_root);
                LiveOverlayOrdering.EnsureBelowModals(_root);
                Healthy = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Danmaku attach failed, disabling overlay: " + ex.Message);
                Healthy = false;
                _root = null;
                return false;
            }
        }

        public void SetVisible(bool visible)
        {
            if (_root != null) _root.visible = visible;
        }

        public void SetOpacity(float opacity)
        {
            _opacity = Mathf.Clamp(opacity, 0.2f, 1f);
            if (_root != null) _root.alpha = _opacity;
        }

        public void ShowScrolling(ChatMessage message, int lane, int laneCount)
        {
            if (!Healthy || _root == null || message == null || string.IsNullOrEmpty(message.Text))
                return;
            try
            {
                GTextField field = _pool.Count > 0 ? _pool.Pop() : new GTextField();
                field.touchable = false;
                field.text = message.Text;
                float rootHForFont = _root.height > 0 ? _root.height : 1080f;
                int baseSize = message.Style == ChatStyle.Headline ? 30
                             : message.Style == ChatStyle.Chant ? 24 : 22;
                ApplyTextStyle(field, baseSize, rootHForFont,
                    message.Style == ChatStyle.Headline
                    || message.Style == ChatStyle.Chant,
                    ColorFor(message.Side, message.Style));
                field.alpha = 0f; // edge fade raises it as it enters
                field.visible = true;

                float rootWidth = _root.width > 0 ? _root.width : 1920f;
                float rootHeight = _root.height > 0 ? _root.height : 1080f;
                float laneHeight = rootHeight * LaneAllocator.UsableHeightFraction
                                   / Math.Max(1, laneCount);
                float y = laneHeight * lane + laneHeight * 0.15f;
                field.SetXY(rootWidth + 8f, y); // start just off the right edge
                _root.AddChild(field);

                _active.Add(new ActiveLabel
                {
                    Field = field,
                    SpeedPxPerSecond = Math.Max(0.05f, message.Speed) * rootWidth,
                    Lane = lane,
                    LaneCount = Math.Max(1, laneCount),
                    Width = MeasuredWidth(field, message.Text),
                });
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] ShowScrolling failed: " + ex.Message);
                Healthy = false;
            }
        }

        /// <summary>
        /// Pinned highlight rails (Phase 4C): player highlights stack on
        /// the left edge, enemy on the right, max 2 per side (enforced by
        /// HighlightRail), each on a translucent side-coloured backing.
        /// Re-rendered only when the signature changes, so the per-frame
        /// call from LiveBlock is cheap. Click-through throughout.
        /// </summary>
        public void ShowHighlights(IList<ChatMessage> playerSide, IList<ChatMessage> enemySide)
        {
            if (!Healthy || _root == null) return;
            try
            {
                string signature = Signature(playerSide) + "|" + Signature(enemySide);
                if (signature == _highlightSignature) return;
                _highlightSignature = signature;
                ClearHighlights();
                RenderRail(playerSide, LiveSide.Player);
                RenderRail(enemySide, LiveSide.Enemy);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Highlight rail failed: "
                                 + ex.Message);
                ClearHighlights();
            }
        }

        private static string Signature(IList<ChatMessage> messages)
        {
            if (messages == null || messages.Count == 0) return "-";
            var sb = new System.Text.StringBuilder();
            foreach (ChatMessage m in messages)
                sb.Append(m == null ? string.Empty : m.Text).Append('\n');
            return sb.ToString();
        }

        private void RenderRail(IList<ChatMessage> messages, LiveSide side)
        {
            if (messages == null) return;
            float rootW = _root.width > 0 ? _root.width : 1920f;
            float rootH = _root.height > 0 ? _root.height : 1080f;
            float railWidth = rootW * 0.24f;
            float rowHeight = rootH * 0.055f;
            float x = side == LiveSide.Enemy ? rootW - railWidth - 12f : 12f;
            int row = 0;
            foreach (ChatMessage message in messages)
            {
                if (message == null || string.IsNullOrEmpty(message.Text)) continue;
                if (row >= HighlightRail.MaxPerSide) break;
                float y = rootH * 0.06f + row * (rowHeight + 8f);

                var bg = new GGraph();
                bg.touchable = false;
                bg.DrawRoundRect(railWidth, rowHeight,
                    side == LiveSide.Enemy
                        ? new Color(0.10f, 0.18f, 0.38f, 0.62f)
                        : new Color(0.38f, 0.18f, 0.10f, 0.62f),
                    new float[] { 10f, 10f, 10f, 10f });
                bg.SetXY(x, y);
                _root.AddChild(bg);
                _highlightBackgrounds.Add(bg);

                var field = new GTextField();
                field.touchable = false;
                field.text = message.Text;
                ApplyTextStyle(field, 22, rootH, true,
                    ColorFor(side, ChatStyle.Headline));
                field.SetSize(railWidth - 20f, rowHeight);
                field.SetXY(x + 10f, y + rowHeight * 0.18f);
                _root.AddChild(field);
                _highlightFields.Add(field);
                row++;
            }
        }

        private void ClearHighlights()
        {
            foreach (GTextField field in _highlightFields)
                field.RemoveFromParent();
            foreach (GGraph bg in _highlightBackgrounds)
                bg.RemoveFromParent();
            _highlightFields.Clear();
            _highlightBackgrounds.Clear();
        }

        public void Tick(float dtSeconds)
        {
            if (_root == null || dtSeconds <= 0f) return;
            try
            {
                HandleResizeIfNeeded();
                _orderingAccumulator += dtSeconds;
                if (_orderingAccumulator >= 0.5f)
                {
                    _orderingAccumulator = 0f;
                    LiveOverlayOrdering.EnsureBelowModals(_root);
                }
                float rootWidth = _root.width > 0 ? _root.width : 1920f;
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    ActiveLabel label = _active[i];
                    float newX = label.Field.x - label.SpeedPxPerSecond * dtSeconds;
                    label.Field.x = newX;
                    label.Field.alpha =
                        LiveLayoutMath.EdgeFadeAlpha(newX, label.Width, rootWidth);
                    if (newX + label.Width < -8f)
                    {
                        label.Field.RemoveFromParent();
                        label.Field.visible = false;
                        _pool.Push(label.Field);
                        _active.RemoveAt(i);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][Live] Danmaku tick failed: "
                                 + ex.Message);
                Healthy = false;
            }
        }

        private void HandleResizeIfNeeded()
        {
            if (GRoot.inst == null) return;
            float w = GRoot.inst.width;
            float h = GRoot.inst.height;
            if (w <= 0f || h <= 0f) return;
            if (Math.Abs(w - _lastRootWidth) < 1f
                && Math.Abs(h - _lastRootHeight) < 1f)
                return;
            float oldW = _lastRootWidth > 0 ? _lastRootWidth : w;
            _lastRootWidth = w;
            _lastRootHeight = h;
            _root.SetSize(w, h);
            foreach (ActiveLabel label in _active)
            {
                // Keep relative horizontal progress and lane placement.
                label.Field.x = label.Field.x * (w / oldW);
                label.SpeedPxPerSecond *= w / oldW;
                float laneHeight = h * LaneAllocator.UsableHeightFraction
                                   / Math.Max(1, label.LaneCount);
                label.Field.y = laneHeight * label.Lane + laneHeight * 0.15f;
            }
            // Highlight rails re-render at the new geometry next call.
            _highlightSignature = string.Empty;
            ClearHighlights();
        }

        /// <summary>Game UI font + stroke/shadow + height-scaled size.
        /// Shared by danmaku, highlights and the toolbar.</summary>
        internal static void ApplyTextStyle(GTextField field, int baseSize,
                                            float rootHeight, bool bold,
                                            Color color)
        {
            TextFormat format = field.textFormat;
            if (!string.IsNullOrEmpty(UIConfig.defaultFont))
                format.font = UIConfig.defaultFont;
            format.size = Math.Max(12,
                (int)Math.Round(baseSize * LiveLayoutMath.FontScale(rootHeight)));
            format.bold = bold;
            format.color = color;
            format.outline = 1f;
            format.outlineColor = new Color(0f, 0f, 0f, 0.85f);
            format.shadowOffset = new Vector2(1f, 1f);
            format.shadowColor = new Color(0f, 0f, 0f, 0.7f);
            field.textFormat = format;
            field.stroke = 1f;
            field.strokeColor = new Color(0f, 0f, 0f, 0.85f);
            field.shadowOffset = new Vector2(1f, 1f);
        }

        private static float MeasuredWidth(GTextField field, string text)
        {
            try
            {
                float measured = field.textWidth;
                if (measured > 10f) return measured;
            }
            catch (Exception) { /* fall through to estimate */ }
            return Math.Max(60f, (text != null ? text.Length : 0) * 22f);
        }

        public void Detach()
        {
            for (int i = 0; i < _active.Count; i++)
                _active[i].Field.RemoveFromParent();
            _active.Clear();
            _pool.Clear();
            ClearHighlights();
            _highlightSignature = string.Empty;
            if (_root != null)
            {
                _root.RemoveFromParent();
                _root = null;
            }
            Healthy = false;
        }

        private static Color ColorFor(LiveSide side, ChatStyle style)
        {
            // Player side warm, enemy side cool, neutral white. Final palette
            // is a playtest decision; keep contrast high over battle art.
            if (style == ChatStyle.Headline) return new Color(1f, 0.85f, 0.35f);
            if (side == LiveSide.Player) return new Color(1f, 0.75f, 0.55f);
            if (side == LiveSide.Enemy) return new Color(0.55f, 0.75f, 1f);
            return Color.white;
        }
    }

    /// <summary>
    /// Overlay ordering + pure layout maths (Phase 7D).
    ///
    /// Ordering contract: danmaku/toolbar sit above battle UI but below
    /// modal dialogs and popups. FairyGUI facts (ILSpy-verified): children
    /// render in child-index order; nonzero sortingOrder pins a child after
    /// all zero-order siblings (which would put us above the modal layer),
    /// so our roots keep sortingOrder 0 and are re-seated by index:
    /// just below the first modal Window when one exists, otherwise at the
    /// top unless a popup is open (popups must stay clickable/visible).
    /// Battle UI added later is handled by the periodic re-seat.
    /// </summary>
    internal static class LiveOverlayOrdering
    {
        /// <summary>Re-seats root below modals/popups. Never throws.</summary>
        public static void EnsureBelowModals(GObject root)
        {
            try
            {
                if (root == null || GRoot.inst == null) return;
                GComponent parent = root.parent;
                if (parent == null) return;
                int rootIndex = parent.GetChildIndex(root);
                int firstModal = -1;
                for (int i = 0; i < parent.numChildren; i++)
                {
                    Window win = parent.GetChildAt(i) as Window;
                    if (win != null && win.modal && win.visible)
                    {
                        firstModal = i;
                        break;
                    }
                }
                if (firstModal >= 0)
                {
                    if (rootIndex > firstModal)
                        parent.SetChildIndexBefore(root, firstModal);
                    return;
                }
                if (GRoot.inst.hasAnyPopup || GRoot.inst.hasModalWindow)
                    return; // leave popups/modal-wait on top
                int top = parent.numChildren - 1;
                if (rootIndex >= 0 && rootIndex < top)
                    parent.SetChildIndex(root, top);
            }
            catch (Exception)
            {
                // Ordering is cosmetic; never break the battle for it.
            }
        }

    }

    /// <summary>
    /// Audio seam (design §9–§10), implemented by LiveAudio (Phase 4C):
    /// crowd WAVs decoded locally by WavDecoder over SafeModFile bytes;
    /// music OGG via the single allowlisted file:// loader in LiveAudio. Native BGM is never modified
    /// (no verified public pause/restore API), so StopAllAndRestoreNative
    /// only stops our own sources.
    /// </summary>
    public interface ILiveAudio
    {
        bool Healthy { get; }
        void PlayCrowdCue(string cue, float intensity);
        void SetMurmurLevel(float level);
        void SetMusicPhase(string phase); // "BP" | "Player" | "Enemy" | "Inner"
        void StopAllAndRestoreNative();
    }
}

using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    public enum ChatStyle
    {
        Normal = 0,
        Chant = 1,
        Reply = 2,
        Headline = 3,
    }

    /// <summary>One rendered chat message ready for the overlay.</summary>
    public sealed class ChatMessage
    {
        public string Text;
        public LiveSide Side = LiveSide.Neutral;
        public ChatStyle Style = ChatStyle.Normal;
        public LivePriority Priority = LivePriority.Minor;
        /// <summary>Earliest display time (seconds, battle clock).</summary>
        public double DueTime;
        /// <summary>Scroll speed in viewport-widths per second.</summary>
        public float Speed = 0.16f;
        /// <summary>True for pinned highlight-rail messages (no scrolling).</summary>
        public bool Pinned;
    }

    /// <summary>
    /// Lane allocator for the scrolling overlay (design §6). Lanes occupy the
    /// top <see cref="UsableHeightFraction"/> of the viewport; the bottom
    /// 48% is reserved for cards. A lane is free once the previous message's
    /// tail has cleared the entry zone, which we model with a per-lane
    /// "free at" time computed from message width and speed.
    /// All geometry is in viewport fractions — resolution independent.
    /// </summary>
    public sealed class LaneAllocator
    {
        public const float UsableHeightFraction = 0.52f;
        public const float EdgeFadeFraction = 0.16f;

        private readonly double[] _laneFreeAt;
        private readonly Random _rng;

        public int LaneCount { get { return _laneFreeAt.Length; } }

        public LaneAllocator(int laneCount, Random rng)
        {
            if (laneCount < 1) laneCount = 1;
            if (laneCount > 24) laneCount = 24;
            _laneFreeAt = new double[laneCount];
            _rng = rng ?? new Random();
        }

        /// <summary>Y centre (viewport fraction, 0=top) for a lane.</summary>
        public float LaneCenterY(int lane)
        {
            float laneHeight = UsableHeightFraction / _laneFreeAt.Length;
            return laneHeight * (lane + 0.5f);
        }

        /// <summary>
        /// Tries to reserve a lane for a message of the given width
        /// (viewport fractions) starting at <paramref name="now"/>.
        /// Headline messages span two lanes. Returns the lane index, or -1
        /// when every lane is still occupied (caller drops or delays).
        /// </summary>
        public int TryReserve(double now, float widthFraction, float speed, bool doubleHeight)
        {
            if (speed <= 0f) speed = 0.16f;
            // Time until the tail clears the entry zone (+ small gap).
            double busyFor = (Math.Max(0.05f, widthFraction) + 0.04f) / speed;

            int best = -1;
            double bestFreeAt = double.MaxValue;
            // Random start offset spreads messages across lanes.
            int start = _rng.Next(_laneFreeAt.Length);
            for (int n = 0; n < _laneFreeAt.Length; n++)
            {
                int lane = (start + n) % _laneFreeAt.Length;
                if (doubleHeight && lane + 1 >= _laneFreeAt.Length) continue;
                double freeAt = _laneFreeAt[lane];
                if (doubleHeight) freeAt = Math.Max(freeAt, _laneFreeAt[lane + 1]);
                if (freeAt <= now)
                {
                    best = lane;
                    break;
                }
                if (freeAt < bestFreeAt)
                {
                    bestFreeAt = freeAt;
                    best = lane;
                }
            }
            if (best < 0) return -1;
            if (_laneFreeAt[best] > now && (!doubleHeight || _laneFreeAt[best + 1] > now))
            {
                // All lanes busy: only headline traffic may queue-jump by
                // taking the soonest lane anyway; normal traffic drops.
                if (!doubleHeight) return -1;
            }
            _laneFreeAt[best] = now + busyFor;
            if (doubleHeight && best + 1 < _laneFreeAt.Length)
                _laneFreeAt[best + 1] = now + busyFor;
            return best;
        }

        public void Clear()
        {
            Array.Clear(_laneFreeAt, 0, _laneFreeAt.Length);
        }
    }

    /// <summary>
    /// Pure overlay layout maths (Phase 7D): edge fade + font scaling.
    /// Kept FairyGUI-free so it is unit-testable anywhere; the surface and
    /// toolbar consume it.
    /// </summary>
    public static class LiveLayoutMath
    {
        /// <summary>
        /// Edge-fade alpha for a scrolling label: 0 off-screen, ramping to
        /// 1 over the outer EdgeFadeFraction of the width on entry (right)
        /// and exit (left), smoothstepped.
        /// </summary>
        public static float EdgeFadeAlpha(float x, float width, float rootWidth)
        {
            if (rootWidth <= 0f) return 1f;
            float fade = rootWidth * LaneAllocator.EdgeFadeFraction;
            float enter = (rootWidth - x) / fade;           // 0 at right edge
            float exit = (x + Math.Max(0f, width)) / fade;  // 0 past left edge
            float t = Math.Min(enter, exit);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t); // smoothstep
        }

        /// <summary>Font scale vs the 1080p design height, clamped so
        /// small windows stay readable and huge ones stay sane.</summary>
        public static float FontScale(float rootHeight)
        {
            if (rootHeight <= 0f) return 1f;
            float scale = rootHeight / 1080f;
            if (scale < 0.8f) return 0.8f;
            if (scale > 1.4f) return 1.4f;
            return scale;
        }
    }

    /// <summary>
    /// Pinned highlight rail (design §7): max 2 per side, stronger/newer
    /// replaces weaker, cleared on battle exit.
    /// </summary>
    public sealed class HighlightRail
    {
        public const int MaxPerSide = 2;

        private readonly List<ChatMessage> _player = new List<ChatMessage>();
        private readonly List<ChatMessage> _enemy = new List<ChatMessage>();

        public IList<ChatMessage> For(LiveSide side)
        {
            return side == LiveSide.Enemy ? (IList<ChatMessage>)_enemy : _player;
        }

        public void Pin(ChatMessage message)
        {
            if (message == null) return;
            message.Pinned = true;
            List<ChatMessage> list = message.Side == LiveSide.Enemy ? _enemy : _player;
            list.Add(message);
            // Keep the strongest (priority, then recency).
            while (list.Count > MaxPerSide)
            {
                int weakest = 0;
                for (int i = 1; i < list.Count; i++)
                {
                    if (list[i].Priority < list[weakest].Priority
                        || (list[i].Priority == list[weakest].Priority
                            && list[i].DueTime < list[weakest].DueTime))
                    {
                        weakest = i;
                    }
                }
                list.RemoveAt(weakest);
            }
        }

        public void Clear()
        {
            _player.Clear();
            _enemy.Clear();
        }
    }

    /// <summary>
    /// Reaction director (design §5 + §7): turns LiveEvents into a paced
    /// ChatMessage stream. Burst shaping by priority × density, token-bucket
    /// flood cap, chant/reply call-and-response in rival mode, headline
    /// pinning, ambient side weighting by momentum.
    ///
    /// Pure logic: the overlay pulls due messages via <see cref="DrainDue"/>.
    /// </summary>
    public sealed class DanmakuDirector
    {
        private readonly LiveSettings _settings;
        private readonly TemplateEngine _engine;
        private readonly RivalMomentum _momentum;
        private readonly List<ChatMessage> _queue = new List<ChatMessage>();
        private double _tokens;
        private double _lastRefill = -1;
        private int _rivalMessageCount;

        public readonly HighlightRail Highlights = new HighlightRail();

        /// <summary>Token bucket: burst capacity and refill (messages/sec at density 4).</summary>
        public double BucketCapacity = 14.0;
        public double BucketRefillPerSecond = 2.2;

        public DanmakuDirector(LiveSettings settings, TemplateEngine engine, RivalMomentum momentum)
        {
            _settings = settings ?? LiveSettings.Defaults();
            _engine = engine;
            _momentum = momentum ?? new RivalMomentum();
            _tokens = BucketCapacity;
        }

        public int QueuedCount { get { return _queue.Count; } }

        public void Reset()
        {
            _queue.Clear();
            Highlights.Clear();
            _tokens = BucketCapacity;
            _lastRefill = -1;
            _rivalMessageCount = 0;
        }

        /// <summary>Feeds one event; generated messages are queued with due times.</summary>
        public void OnEvent(LiveEvent ev, string language)
        {
            if (ev == null || _engine == null || !_settings.DanmakuActive) return;
            _momentum.Apply(ev);
            Refill(ev.TimeSeconds);

            int burst = BurstSize(ev);
            Dictionary<string, string> vars = TemplateEngine.VarsForEvent(ev);
            List<LineTemplate> pool = _engine.Bank.Category(ev.Category);
            if (pool == null && ev.Category != "ambient")
                pool = _engine.Bank.Category("ambient");
            if (pool == null) return;

            bool highlighted = false;
            for (int i = 0; i < burst; i++)
            {
                if (!SpendToken(ev.Priority)) break;
                string text = _engine.PickAndRender(pool, language, vars);
                if (string.IsNullOrEmpty(text)) continue;

                ChatMessage msg = new ChatMessage
                {
                    Text = text,
                    Side = MessageSide(ev),
                    Style = ChatStyle.Normal,
                    Priority = ev.Priority,
                    DueTime = ev.TimeSeconds + Stagger(i),
                    Speed = SpeedJitter(),
                };
                _queue.Add(msg);
                MaybeChantReply(ev, msg, language);
                if (!highlighted)
                {
                    highlighted = true; // at most one pin per event, not per burst line
                    MaybeHighlight(ev, msg, language, vars);
                }
            }
        }

        /// <summary>
        /// Removes and returns messages due at <paramref name="now"/>,
        /// highest priority first. Caller renders them (lane reservation is
        /// the overlay's job; dropped messages are simply discarded).
        /// </summary>
        public List<ChatMessage> DrainDue(double now, int maxCount)
        {
            List<ChatMessage> due = new List<ChatMessage>();
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (_queue[i].DueTime <= now)
                {
                    due.Add(_queue[i]);
                    _queue.RemoveAt(i);
                }
            }
            due.Sort(delegate (ChatMessage a, ChatMessage b)
            {
                int byPriority = b.Priority.CompareTo(a.Priority);
                return byPriority != 0 ? byPriority : a.DueTime.CompareTo(b.DueTime);
            });
            if (maxCount > 0 && due.Count > maxCount)
                due.RemoveRange(maxCount, due.Count - maxCount);
            return due;
        }

        private int BurstSize(LiveEvent ev)
        {
            float scale = _settings.DensityScale;
            int baseCount;
            switch (ev.Priority)
            {
                case LivePriority.Headline: baseCount = 5; break;
                case LivePriority.Major: baseCount = 3; break;
                case LivePriority.Minor: baseCount = 2; break;
                default: baseCount = 1; break;
            }
            int n = (int)Math.Round(baseCount * scale);
            if (n < 1) n = 1;
            if (n > 10) n = 10;
            return n;
        }

        private double Stagger(int index)
        {
            // 120–400 ms between burst messages, first one immediate.
            if (index == 0) return 0;
            return index * (0.12 + _engine.Rng.NextDouble() * 0.28);
        }

        private float SpeedJitter()
        {
            return 0.13f + (float)_engine.Rng.NextDouble() * 0.07f; // 0.13..0.20 vw/s
        }

        private LiveSide MessageSide(LiveEvent ev)
        {
            if (!_settings.RivalActive)
                return ev.Side; // normal mode: colour by event side
            if (ev.Kind == LiveEventKind.Ambient || ev.Side == LiveSide.Neutral)
            {
                // Ambient banter splits by momentum.
                return _engine.Rng.NextDouble() < _momentum.PlayerAmbientWeight
                    ? LiveSide.Player
                    : LiveSide.Enemy;
            }
            // Mostly the scoring side celebrates; occasionally the other side
            // reacts (despair/reply flavour comes from mood pools).
            return _engine.Rng.NextDouble() < 0.78
                ? ev.Side
                : (ev.Side == LiveSide.Player ? LiveSide.Enemy : LiveSide.Player);
        }

        private void MaybeChantReply(LiveEvent ev, ChatMessage parent, string language)
        {
            if (!_settings.RivalActive) return;
            if (ev.Priority < LivePriority.Minor) return;
            if (_engine.Rng.NextDouble() >= _momentum.ChantProbability(parent.Side)) return;

            string mood = MoodForEvent(ev);
            List<LineTemplate> chantPool = _engine.Bank.ReactionPool(mood, "chant");
            if (chantPool == null) return;
            string chant = _engine.PickAndRender(chantPool, language, null);
            if (string.IsNullOrEmpty(chant)) return;

            _queue.Add(new ChatMessage
            {
                Text = chant,
                Side = parent.Side,
                Style = ChatStyle.Chant,
                Priority = parent.Priority,
                DueTime = parent.DueTime + 0.35,
                Speed = SpeedJitter(),
            });

            if (_engine.Rng.NextDouble() >= _momentum.ReplyProbability(parent.Side)) return;
            LiveSide other = parent.Side == LiveSide.Player ? LiveSide.Enemy : LiveSide.Player;
            List<LineTemplate> replyPool = _engine.Bank.ReactionPool(mood, "reply");
            if (replyPool == null) return;
            string reply = _engine.PickAndRender(replyPool, language, null);
            if (string.IsNullOrEmpty(reply)) return;

            _queue.Add(new ChatMessage
            {
                Text = reply,
                Side = other,
                Style = ChatStyle.Reply,
                Priority = parent.Priority,
                DueTime = parent.DueTime + 0.8 + _engine.Rng.NextDouble() * 1.2,
                Speed = SpeedJitter(),
            });
        }

        private void MaybeHighlight(LiveEvent ev, ChatMessage msg, string language,
                                    Dictionary<string, string> vars)
        {
            if (!_settings.HeadlinesActive) return;

            string key = ev.HeadlineKey;
            bool periodic = false;
            if (_settings.RivalActive)
            {
                _rivalMessageCount++;
                periodic = _rivalMessageCount % 10 == 0;
            }
            if (key == null && !periodic) return;

            string text = null;
            if (key != null)
            {
                List<LineTemplate> pool = _engine.Bank.HeadlinePool(key);
                if (pool != null) text = _engine.PickAndRender(pool, language, vars);
            }
            if (string.IsNullOrEmpty(text))
            {
                if (!periodic) return;
                text = msg.Text; // promote the burst message itself
            }

            Highlights.Pin(new ChatMessage
            {
                Text = text,
                Side = msg.Side,
                Style = ChatStyle.Headline,
                Priority = LivePriority.Headline,
                DueTime = msg.DueTime,
                Speed = 0f,
            });
        }

        private string MoodForEvent(LiveEvent ev)
        {
            switch (ev.Kind)
            {
                case LiveEventKind.Ace: return "ace";
                case LiveEventKind.Legendary: return "godlike";
                case LiveEventKind.MultiKill: return "hype";
                case LiveEventKind.Dragon:
                case LiveEventKind.DragonStack: return "dragon";
                case LiveEventKind.Pioneer:
                case LiveEventKind.PioneerStack: return "pioneer";
                case LiveEventKind.Colossus:
                case LiveEventKind.ColossusStack: return "colossus";
                case LiveEventKind.Tower:
                case LiveEventKind.FirstTower:
                case LiveEventKind.OuterTower:
                case LiveEventKind.InnerTower: return "push";
                case LiveEventKind.Comeback: return "comeback";
                case LiveEventKind.Collapse: return "despair";
                case LiveEventKind.Shutdown: return "shock";
                case LiveEventKind.Finish: return "finish";
                case LiveEventKind.DamageShare: return "output";
                case LiveEventKind.ObjectiveSoon: return "tension";
                case LiveEventKind.Ambient: return "idle";
                default: return "cheer";
            }
        }

        private void Refill(double now)
        {
            if (_lastRefill < 0)
            {
                _lastRefill = now;
                return;
            }
            double dt = now - _lastRefill;
            _lastRefill = now;
            if (dt <= 0) return;
            _tokens += dt * BucketRefillPerSecond * _settings.DensityScale;
            if (_tokens > BucketCapacity) _tokens = BucketCapacity;
        }

        private bool SpendToken(LivePriority priority)
        {
            // Headlines always get through; ambient is first to starve.
            if (priority == LivePriority.Headline) return true;
            double cost = priority == LivePriority.Ambient ? 1.5 : 1.0;
            if (_tokens < cost) return false;
            _tokens -= cost;
            return true;
        }
    }
}

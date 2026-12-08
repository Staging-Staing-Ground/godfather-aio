using System;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Rival-fans momentum model (design §7). Scalar in [-1, +1] from the
    /// player's perspective: positive = player-side crowd is loud.
    /// Events push it toward the scoring side with diminishing returns
    /// (push is scaled by remaining headroom); it decays exponentially
    /// toward 0 with a ~25 s time constant. Pure logic, caller supplies time.
    /// </summary>
    public sealed class RivalMomentum
    {
        public const double DecayTauSeconds = 25.0;

        private double _value;
        private double _lastTime = -1;

        public double Value { get { return _value; } }

        /// <summary>Side currently favoured by momentum (Neutral when even).</summary>
        public LiveSide LeadingSide
        {
            get
            {
                if (_value > 0.08) return LiveSide.Player;
                if (_value < -0.08) return LiveSide.Enemy;
                return LiveSide.Neutral;
            }
        }

        public void Reset()
        {
            _value = 0;
            _lastTime = -1;
        }

        /// <summary>Advances decay to <paramref name="nowSeconds"/>.</summary>
        public void Tick(double nowSeconds)
        {
            if (_lastTime < 0)
            {
                _lastTime = nowSeconds;
                return;
            }
            double dt = nowSeconds - _lastTime;
            _lastTime = nowSeconds;
            if (dt <= 0) return;
            _value *= Math.Exp(-dt / DecayTauSeconds);
            if (Math.Abs(_value) < 0.001) _value = 0;
        }

        /// <summary>Applies an event's push. Neutral events do not move it.</summary>
        public void Apply(LiveEvent ev)
        {
            if (ev == null || ev.Side == LiveSide.Neutral) return;
            Tick(ev.TimeSeconds);
            double push = PushFor(ev);
            if (push <= 0) return;
            double direction = ev.Side == LiveSide.Player ? 1.0 : -1.0;
            // Diminishing returns: the closer to the rail, the smaller the step.
            double headroom = 1.0 - Math.Abs(_value);
            _value += direction * push * (0.35 + 0.65 * headroom);
            if (_value > 1.0) _value = 1.0;
            if (_value < -1.0) _value = -1.0;
        }

        public static double PushFor(LiveEvent ev)
        {
            switch (ev.Kind)
            {
                case LiveEventKind.Finish: return 0.90;
                case LiveEventKind.Ace: return 0.55;
                case LiveEventKind.Comeback:
                case LiveEventKind.Collapse: return 0.50;
                case LiveEventKind.Legendary: return 0.40;
                case LiveEventKind.MultiKill: return 0.18 + 0.09 * Math.Max(0, ev.Count - 2);
                case LiveEventKind.FirstBlood: return 0.30;
                case LiveEventKind.Shutdown: return 0.32;
                case LiveEventKind.Dragon:
                case LiveEventKind.Pioneer:
                case LiveEventKind.Colossus: return 0.30;
                case LiveEventKind.DragonStack:
                case LiveEventKind.PioneerStack:
                case LiveEventKind.ColossusStack: return 0.22;
                case LiveEventKind.FirstTower: return 0.26;
                case LiveEventKind.InnerTower: return 0.24;
                case LiveEventKind.OuterTower: return 0.18;
                case LiveEventKind.Tower: return 0.16;
                case LiveEventKind.HotStreak: return 0.20;
                case LiveEventKind.Carry: return 0.16;
                case LiveEventKind.DamageShare: return 0.10 + 0.04 * (ev.Tier / 10 - 3);
                case LiveEventKind.Kill: return 0.12;
                case LiveEventKind.BountyHigh: return 0.08;
                default: return 0.0;
            }
        }

        /// <summary>
        /// Probability an ambient rival message belongs to the player side.
        /// Even at 0 momentum; capped so the losing side never goes silent.
        /// </summary>
        public double PlayerAmbientWeight
        {
            get
            {
                double w = 0.5 + 0.38 * _value;
                if (w < 0.12) w = 0.12;
                if (w > 0.88) w = 0.88;
                return w;
            }
        }

        /// <summary>
        /// Mood key for end-of-match / ambient selection given momentum and
        /// whether the match is nearly over.
        /// </summary>
        public string MoodFor(bool nearEnd)
        {
            if (nearEnd)
            {
                if (_value > 0.15) return "final_ahead";
                if (_value < -0.15) return "final_behind";
                return "final_even";
            }
            if (_value > 0.55) return "hype";
            if (_value > 0.25) return "cheer";
            if (_value < -0.55) return "despair";
            if (_value < -0.25) return "panic";
            return "tension";
        }

        /// <summary>
        /// Chant probability for a burst from the given side: louder when
        /// momentum already favours that side.
        /// </summary>
        public double ChantProbability(LiveSide side)
        {
            double favour = side == LiveSide.Player ? _value
                          : side == LiveSide.Enemy ? -_value
                          : 0.0;
            double p = 0.22 + 0.35 * favour;
            if (p < 0.05) p = 0.05;
            if (p > 0.65) p = 0.65;
            return p;
        }

        /// <summary>
        /// Reply (call-and-response) probability: the *other* side answers a
        /// chant more often when it is behind and stung.
        /// </summary>
        public double ReplyProbability(LiveSide chantingSide)
        {
            double sting = chantingSide == LiveSide.Player ? _value
                         : chantingSide == LiveSide.Enemy ? -_value
                         : 0.0;
            double p = 0.30 + 0.30 * sting;
            if (p < 0.10) p = 0.10;
            if (p > 0.70) p = 0.70;
            return p;
        }
    }
}

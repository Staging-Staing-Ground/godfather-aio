using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>Which side an event/message belongs to, from the player's view.</summary>
    public enum LiveSide
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2,
    }

    public enum LivePriority
    {
        Ambient = 0,
        Minor = 1,
        Major = 2,
        Headline = 3,
    }

    /// <summary>
    /// Event taxonomy (design §4). Category strings for content lookup are
    /// produced by <see cref="LiveEvent.Category"/>; they intentionally keep
    /// the 25-way taxonomy from the analysis because it is a good split.
    /// </summary>
    public enum LiveEventKind
    {
        Ambient,
        FirstBlood,
        Kill,
        HotStreak,          // "hot": on a streak, below legendary
        Carry,              // standout performance signal
        Legendary,          // long streak / godlike
        MultiKill,          // Count = 2..5
        DamageShare,        // Share crossed 0.30 / 0.40 / 0.50 (see Tier)
        Tower,
        FirstTower,
        OuterTower,
        InnerTower,
        Dragon,
        DragonStack,
        Pioneer,
        PioneerStack,
        Colossus,
        ColossusStack,
        ObjectiveSoon,      // Objective field says which
        Ace,
        Shutdown,
        Comeback,
        Collapse,
        BountyHigh,
        Finish,
    }

    public enum ObjectiveKind
    {
        None = 0,
        Dragon,
        Pioneer,
        Colossus,
    }

    /// <summary>One typed match event emitted by the tracker.</summary>
    public sealed class LiveEvent
    {
        public LiveEventKind Kind;
        public LiveSide Side = LiveSide.Neutral;
        public LivePriority Priority = LivePriority.Minor;

        /// <summary>Athlete display name (may be null; renderer uses fallbacks).</summary>
        public string Name;
        /// <summary>Hero display name (may be null).</summary>
        public string Hero;
        /// <summary>Team/club display name for the event's side (may be null).</summary>
        public string Team;

        /// <summary>Multikill size, streak length, stack count, etc.</summary>
        public int Count;
        /// <summary>Total kills for the athlete/side, when known. -1 = unknown.</summary>
        public int Kills = -1;
        /// <summary>Damage share 0..1, when relevant. -1 = unknown.</summary>
        public float Share = -1f;
        /// <summary>Damage-share tier crossed: 30, 40 or 50. 0 = n/a.</summary>
        public int Tier;
        public ObjectiveKind Objective = ObjectiveKind.None;

        public int Round;
        /// <summary>Seconds since battle start (monotonic, supplied by caller).</summary>
        public double TimeSeconds;

        public LiveEvent(LiveEventKind kind, LiveSide side)
        {
            Kind = kind;
            Side = side;
            Priority = DefaultPriority(kind);
        }

        public static LivePriority DefaultPriority(LiveEventKind kind)
        {
            switch (kind)
            {
                case LiveEventKind.Ambient:
                    return LivePriority.Ambient;
                case LiveEventKind.FirstBlood:
                case LiveEventKind.Ace:
                case LiveEventKind.Legendary:
                case LiveEventKind.Comeback:
                case LiveEventKind.Collapse:
                case LiveEventKind.Finish:
                    return LivePriority.Headline;
                case LiveEventKind.MultiKill:
                case LiveEventKind.Shutdown:
                case LiveEventKind.FirstTower:
                case LiveEventKind.Dragon:
                case LiveEventKind.Pioneer:
                case LiveEventKind.Colossus:
                case LiveEventKind.DragonStack:
                case LiveEventKind.PioneerStack:
                case LiveEventKind.ColossusStack:
                    return LivePriority.Major;
                default:
                    return LivePriority.Minor;
            }
        }

        /// <summary>Content category key for the danmaku bank.</summary>
        public string Category
        {
            get
            {
                switch (Kind)
                {
                    case LiveEventKind.Ambient: return "ambient";
                    case LiveEventKind.FirstBlood: return "first";
                    case LiveEventKind.Kill: return "kill";
                    case LiveEventKind.HotStreak: return "hot";
                    case LiveEventKind.Carry: return "carry";
                    case LiveEventKind.Legendary: return "legendary";
                    case LiveEventKind.MultiKill: return "multi";
                    case LiveEventKind.DamageShare:
                        return Tier >= 50 ? "damage50" : Tier >= 40 ? "damage40" : "damage30";
                    case LiveEventKind.Tower: return "tower";
                    case LiveEventKind.FirstTower: return "firsttower";
                    case LiveEventKind.OuterTower: return "outertower";
                    case LiveEventKind.InnerTower: return "innertower";
                    case LiveEventKind.Dragon: return "dragon";
                    case LiveEventKind.DragonStack: return "dragon_stack";
                    case LiveEventKind.Pioneer: return "pioneer";
                    case LiveEventKind.PioneerStack: return "pioneer_stack";
                    case LiveEventKind.Colossus: return "colossus";
                    case LiveEventKind.ColossusStack: return "colossus_stack";
                    case LiveEventKind.ObjectiveSoon:
                        if (Objective == ObjectiveKind.Dragon) return "dragon_soon";
                        if (Objective == ObjectiveKind.Pioneer) return "pioneer_soon";
                        if (Objective == ObjectiveKind.Colossus) return "colossus_soon";
                        return "ambient";
                    case LiveEventKind.Ace: return "ace";
                    case LiveEventKind.Shutdown: return "shutdown";
                    // No dedicated bank category: reuse the closest pool.
                    case LiveEventKind.Comeback: return "ace";
                    case LiveEventKind.Collapse: return "shutdown";
                    case LiveEventKind.BountyHigh: return "hot";
                    case LiveEventKind.Finish: return "ace";
                    default: return "ambient";
                }
            }
        }

        /// <summary>Headline-bank key, or null if this event never pins.</summary>
        public string HeadlineKey
        {
            get
            {
                switch (Kind)
                {
                    case LiveEventKind.FirstBlood: return "first";
                    case LiveEventKind.MultiKill: return Count >= 3 ? "multi" : null;
                    case LiveEventKind.Legendary: return "legendary";
                    case LiveEventKind.FirstTower: return "firsttower";
                    case LiveEventKind.Dragon: return "dragon";
                    case LiveEventKind.Pioneer: return "pioneer";
                    case LiveEventKind.Colossus: return "colossus";
                    case LiveEventKind.Ace: return "ace";
                    case LiveEventKind.Shutdown:
                        return Side == LiveSide.Player ? "shutdown" : "our_shutdown";
                    case LiveEventKind.Comeback: return "comeback";
                    case LiveEventKind.Collapse: return "collapse";
                    case LiveEventKind.Finish: return "finish";
                    default: return null;
                }
            }
        }
    }

    /// <summary>Per-athlete slice of a battle snapshot. Plain data, no game types.</summary>
    public sealed class AthleteSnapshot
    {
        public string Id;            // stable within a battle (athlete guid/name)
        public LiveSide Side;
        public string Name;
        public string Hero;
        public int Kills;
        public int Deaths;
        public int Assists;
        public int Streak;           // current kill streak without dying
        public int Bounty;
        public float DamageShare = -1f; // 0..1 of team damage, -1 unknown
        public bool Alive = true;
    }

    /// <summary>
    /// Point-in-time battle state the tracker diffs. The game adapter
    /// (integration work, reflection quarantine per design §3) fills this in;
    /// everything downstream is pure logic over this shape.
    /// Unknown numeric fields use -1 so diffing can skip them safely.
    /// </summary>
    public sealed class BattleSnapshot
    {
        public double TimeSeconds;
        public int Round;
        public bool InFight;                 // inner/fight phase active
        /// <summary>Side currently in its team (operation) phase, Phase 7D.
        /// Neutral = unknown / neither / both (adapter degrades safely).</summary>
        public LiveSide OperatingSide = LiveSide.Neutral;
        public bool Finished;

        /// <summary>Music-resolver turn hint: 1 player, 2 enemy, 0 unknown.</summary>
        public int TurnHint
        {
            get
            {
                return OperatingSide == LiveSide.Player ? 1
                     : OperatingSide == LiveSide.Enemy ? 2 : 0;
            }
        }
        public LiveSide Winner = LiveSide.Neutral;

        public int PlayerKills = -1;
        public int EnemyKills = -1;
        public int PlayerTowers = -1;        // towers taken BY player side
        public int EnemyTowers = -1;
        public LiveSide FirstTowerWinner = LiveSide.Neutral;

        public int PlayerDragonStacks = -1;
        public int EnemyDragonStacks = -1;
        public int PlayerPioneerStacks = -1;
        public int EnemyPioneerStacks = -1;
        public int PlayerColossusStacks = -1;
        public int EnemyColossusStacks = -1;

        /// <summary>Seconds until objective spawns; -1 = unknown/not pending.</summary>
        public float DragonSoonIn = -1f;
        public float PioneerSoonIn = -1f;
        public float ColossusSoonIn = -1f;

        public string PlayerTeamName;
        public string EnemyTeamName;

        public readonly List<AthleteSnapshot> Athletes = new List<AthleteSnapshot>();

        public string TeamName(LiveSide side)
        {
            return side == LiveSide.Player ? PlayerTeamName
                 : side == LiveSide.Enemy ? EnemyTeamName
                 : null;
        }
    }

    /// <summary>
    /// Source of battle snapshots. Implemented by the game adapter at
    /// integration time; tests use fakes. Returning false = no battle /
    /// surface unavailable; the session then idles instead of throwing.
    /// </summary>
    public interface ISnapshotSource
    {
        bool TryGetSnapshot(BattleSnapshot reuse);
    }

    /// <summary>Final match stats handed to the post-match director.</summary>
    public sealed class MatchSummary
    {
        public LiveSide Winner = LiveSide.Neutral;
        public int PlayerKills;
        public int EnemyKills;
        public string PlayerTeamName;
        public string EnemyTeamName;
        public string MvpName;
        public string MvpHero;
        public readonly List<AthleteSnapshot> Athletes = new List<AthleteSnapshot>();
    }
}

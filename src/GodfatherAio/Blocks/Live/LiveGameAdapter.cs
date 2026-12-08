using System;
using GameMain.BattleSystem;
using GameMain.ClubSystem;
using GameMain.UnitSystem;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Snapshot adapter (design §3): the only Live file that reads game
    /// battle state. All signatures verified via ILSpy against
    /// reference-game/Managed/Assembly-CSharp.dll:
    ///   Battle.Rounds / IsInFight / WinnerClubIndex / BattleTeams[0..1]
    ///   Battle.C_Data.GetPioneerCountDown()
    ///   Battle.C_Unit.GetMiniBossCountDown() / GetBossFightTime(out bool)
    ///   BattleTeam.Club / Heroes / C_Data.TowerCountGetValue() /
    ///     GetWinMniBossCount() (Dragon) / GetWinBossCount() (Colossus) /
    ///     GetWinPioneerCount()
    ///   Unit.Id / Name (hero setting name) / Athlete.AthleteName /
    ///     BattleIsAlive / Bonus / C_Data.GetKillCount() / GetDieCount() /
    ///     GetAssistKillCount() / GetKillInARowCount() / GetDamageTotal()
    ///   Club.IsPlayer / ClubName.shortName|fullName
    ///   BattleTeam.IsOperating (Phase 7D enemy-turn signal: public getter,
    ///     set true for exactly the duration of that team's
    ///     AgentComponent.Co_OnTeamPhaseAction, false afterwards —
    ///     verified by ILSpy on Assembly-CSharp BattleTeam)
    ///
    /// No reflection: everything above is public API. Every field read is
    /// individually guarded so a game update that breaks one signal
    /// degrades that signal to "unknown" (-1) instead of killing the block.
    ///
    /// Known unknowns (see README TODOs):
    ///  - Bounty (Phase 4C workaround): Unit.Bonus is a status-layer count,
    ///    not gold. The public C_Data.GoldDropBeingKilledGetValue() is the
    ///    gold a killer receives (base + bounty growth); BountyTracker
    ///    subtracts each athlete's first-observed baseline, so snapshot
    ///    Bounty = growth above base kill gold. No reflection/private API.
    ///    Caveat: a first poll after an athlete already grew inflates
    ///    their baseline (aura fires late/never — safe direction).
    ///  - Objective countdowns are in ROUNDS in the game API; converted at
    ///    15 s/round so the tracker's 20 s "soon" window means
    ///    "next round or now".
    ///  - FirstTowerWinner is latched by observation (first side seen with
    ///    towers destroyed > 0); if both appear in the same poll it stays
    ///    Neutral and no FirstTower event fires.
    /// </summary>
    internal sealed class LiveGameAdapter : ISnapshotSource
    {
        private const float SecondsPerRoundEstimate = 15f;

        private readonly Battle _battle;
        private readonly BountyTracker _bounty = new BountyTracker();
        private LiveSide _firstTowerWinner = LiveSide.Neutral;

        /// <summary>Battle-clock seconds, supplied by the session each poll.</summary>
        public double ElapsedSeconds;

        public LiveGameAdapter(Battle battle)
        {
            _battle = battle;
        }

        public bool TryGetSnapshot(BattleSnapshot reuse)
        {
            if (_battle == null || reuse == null) return false;
            try
            {
                BattleTeam team0 = Safe(() => _battle.BattleTeams[0]);
                BattleTeam team1 = Safe(() => _battle.BattleTeams[1]);
                if (team0 == null && team1 == null) return false;

                int playerIndex = PlayerTeamIndex(team0, team1);
                BattleTeam playerTeam = playerIndex == 0 ? team0 : team1;
                BattleTeam enemyTeam = playerIndex == 0 ? team1 : team0;

                reuse.TimeSeconds = ElapsedSeconds;
                reuse.Round = SafeInt(() => _battle.Rounds, 0);
                reuse.InFight = SafeBool(() => _battle.IsInFight);

                // Enemy-turn signal (Phase 7D): exactly one team should be
                // operating during a team phase. Both/neither (fight phase,
                // transitions, API drift) degrades to Neutral/unknown, and
                // the music resolver then keeps its previous behaviour.
                bool playerOperating = playerTeam != null
                    && SafeBool(() => playerTeam.IsOperating);
                bool enemyOperating = enemyTeam != null
                    && SafeBool(() => enemyTeam.IsOperating);
                reuse.OperatingSide = playerOperating == enemyOperating
                    ? LiveSide.Neutral
                    : playerOperating ? LiveSide.Player : LiveSide.Enemy;

                int winnerIndex = SafeInt(() => _battle.WinnerClubIndex, -1);
                reuse.Finished = winnerIndex >= 0;
                reuse.Winner = winnerIndex < 0 ? LiveSide.Neutral
                    : winnerIndex == playerIndex ? LiveSide.Player : LiveSide.Enemy;

                reuse.PlayerTeamName = ClubDisplayName(playerTeam);
                reuse.EnemyTeamName = ClubDisplayName(enemyTeam);

                reuse.PlayerTowers = TowersDestroyed(playerTeam);
                reuse.EnemyTowers = TowersDestroyed(enemyTeam);
                if (_firstTowerWinner == LiveSide.Neutral)
                {
                    bool playerHas = reuse.PlayerTowers > 0;
                    bool enemyHas = reuse.EnemyTowers > 0;
                    if (playerHas && !enemyHas) _firstTowerWinner = LiveSide.Player;
                    else if (enemyHas && !playerHas) _firstTowerWinner = LiveSide.Enemy;
                }
                reuse.FirstTowerWinner = _firstTowerWinner;

                reuse.PlayerDragonStacks = SafeInt(() => playerTeam.C_Data.GetWinMniBossCount(), -1);
                reuse.EnemyDragonStacks = SafeInt(() => enemyTeam.C_Data.GetWinMniBossCount(), -1);
                reuse.PlayerColossusStacks = SafeInt(() => playerTeam.C_Data.GetWinBossCount(), -1);
                reuse.EnemyColossusStacks = SafeInt(() => enemyTeam.C_Data.GetWinBossCount(), -1);
                reuse.PlayerPioneerStacks = SafeInt(() => playerTeam.C_Data.GetWinPioneerCount(), -1);
                reuse.EnemyPioneerStacks = SafeInt(() => enemyTeam.C_Data.GetWinPioneerCount(), -1);

                reuse.DragonSoonIn = CountdownSeconds(SafeInt(() => _battle.C_Unit.GetMiniBossCountDown(), -1));
                reuse.PioneerSoonIn = CountdownSeconds(SafeInt(() => _battle.C_Data.GetPioneerCountDown(), -1));
                reuse.ColossusSoonIn = CountdownSeconds(SafeInt(() =>
                {
                    bool alive;
                    return _battle.C_Unit.GetBossFightTime(out alive);
                }, -1));

                reuse.Athletes.Clear();
                int playerKills = FillAthletes(playerTeam, LiveSide.Player, reuse);
                int enemyKills = FillAthletes(enemyTeam, LiveSide.Enemy, reuse);
                reuse.PlayerKills = playerKills;
                reuse.EnemyKills = enemyKills;
                return true;
            }
            catch (Exception)
            {
                return false; // session idles / safe-disables; never throw into battle
            }
        }

        /// <summary>Final summary for post-match (design §4/§12), best-effort.</summary>
        public MatchSummary BuildSummary()
        {
            var summary = new MatchSummary();
            var snap = new BattleSnapshot();
            if (!TryGetSnapshot(snap)) return summary;
            summary.Winner = snap.Winner;
            summary.PlayerKills = Math.Max(0, snap.PlayerKills);
            summary.EnemyKills = Math.Max(0, snap.EnemyKills);
            summary.PlayerTeamName = snap.PlayerTeamName;
            summary.EnemyTeamName = snap.EnemyTeamName;
            AthleteSnapshot mvp = null;
            foreach (AthleteSnapshot a in snap.Athletes)
            {
                summary.Athletes.Add(a);
                // Cheap MVP proxy until the game's MVP signal is confirmed:
                // most kills, then damage share. TODO: real MVP field.
                if (mvp == null || a.Kills > mvp.Kills
                    || (a.Kills == mvp.Kills && a.DamageShare > mvp.DamageShare))
                    mvp = a;
            }
            if (mvp != null)
            {
                summary.MvpName = mvp.Name;
                summary.MvpHero = mvp.Hero;
            }
            return summary;
        }

        private static int PlayerTeamIndex(BattleTeam team0, BattleTeam team1)
        {
            // Player perspective; AI-vs-AI falls back to team0 so danmaku
            // still has a consistent "our side".
            if (SafeBool(() => team1 != null && team1.Club != null && team1.Club.IsPlayer)
                && !SafeBool(() => team0 != null && team0.Club != null && team0.Club.IsPlayer))
                return 1;
            return 0;
        }

        private static string ClubDisplayName(BattleTeam team)
        {
            return Safe(() =>
            {
                Club club = team?.Club;
                if (club == null) return null;
                string shortName = club.ClubName.shortName;
                return !string.IsNullOrEmpty(shortName) ? shortName : club.ClubName.fullName;
            });
        }

        private static int TowersDestroyed(BattleTeam team)
        {
            if (team == null) return -1;
            return SafeInt(() => team.C_Data.TowerCountGetValue(), -1);
        }

        private static float CountdownSeconds(int rounds)
        {
            if (rounds < 0) return -1f;
            return rounds * SecondsPerRoundEstimate;
        }

        private int FillAthletes(BattleTeam team, LiveSide side, BattleSnapshot snap)
        {
            if (team == null) return -1;
            int teamKills = 0;
            int teamDamage = 0;
            int startIndex = snap.Athletes.Count;
            try
            {
                foreach (Unit unit in team.Heroes)
                {
                    if (unit == null) continue;
                    var a = new AthleteSnapshot
                    {
                        Id = Safe(() => unit.Id.ToString()),
                        Side = side,
                        Name = Safe(() => unit.Athlete != null ? unit.Athlete.AthleteName : null),
                        Hero = Safe(() => unit.Name),
                        Kills = SafeInt(() => unit.C_Data.GetKillCount(), 0),
                        Deaths = SafeInt(() => unit.C_Data.GetDieCount(), 0),
                        Assists = SafeInt(() => unit.C_Data.GetAssistKillCount(), 0),
                        Streak = SafeInt(() => unit.C_Data.GetKillInARowCount(), 0),
                        Bounty = _bounty.Observe(
                            Safe(() => unit.Id.ToString()),
                            SafeInt(() => unit.C_Data.GoldDropBeingKilledGetValue(), -1)),
                        Alive = SafeBool(() => unit.BattleIsAlive),
                    };
                    int damage = SafeInt(() => unit.C_Data.GetDamageTotal(), 0);
                    a.DamageShare = damage; // temporarily raw damage; normalised below
                    teamDamage += Math.Max(0, damage);
                    teamKills += Math.Max(0, a.Kills);
                    snap.Athletes.Add(a);
                }
            }
            catch (Exception)
            {
                // Heroes collection unavailable this poll (e.g. pre-draft):
                // keep whatever was collected, totals stay best-effort.
            }
            for (int i = startIndex; i < snap.Athletes.Count; i++)
            {
                AthleteSnapshot a = snap.Athletes[i];
                a.DamageShare = teamDamage > 0 ? a.DamageShare / teamDamage : -1f;
            }
            return teamKills;
        }

        private static T Safe<T>(Func<T> read)
        {
            try { return read(); }
            catch (Exception) { return default(T); }
        }

        private static int SafeInt(Func<int> read, int fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        private static bool SafeBool(Func<bool> read)
        {
            try { return read(); }
            catch (Exception) { return false; }
        }
    }
}

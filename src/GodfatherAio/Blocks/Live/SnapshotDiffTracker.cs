using System;
using System.Collections.Generic;

namespace GodfatherAio.Blocks.Live
{
    /// <summary>
    /// Poll-and-diff event tracker (design §4). Feed it snapshots at
    /// 50–80 ms cadence; it emits typed <see cref="LiveEvent"/>s by diffing
    /// against the previous snapshot. Pure logic: no game/Unity types, no
    /// allocation in steady state beyond the returned event list (callers may
    /// pass a reusable buffer).
    ///
    /// Coalescing rules:
    ///  - Multiple kills by one athlete inside one poll window collapse into
    ///    a single MultiKill (highest tier) instead of N Kill events.
    ///  - An ace (all 5 opponents dead after a fight) suppresses the plain
    ///    Kill events of that window; headline + multikill still fire.
    ///  - Damage-share thresholds (30/40/50) fire once per athlete per tier.
    ///  - ObjectiveSoon fires once per countdown crossing.
    ///  - BountyHigh fires once per athlete until bounty drops below 200.
    ///  - Comeback/Collapse: kill-deficit swing of >= 6 from the worst
    ///    deficit seen, once per side per match.
    /// </summary>
    public sealed class SnapshotDiffTracker
    {
        public const int BountyHighThreshold = 200;
        public const float ObjectiveSoonWindowSeconds = 20f;
        public const int ComebackSwing = 6;

        private BattleSnapshot _prev;
        private bool _firstBloodFired;
        private bool _finishFired;
        private readonly HashSet<string> _shareTierFired = new HashSet<string>();
        private readonly HashSet<string> _bountyFired = new HashSet<string>();
        private readonly HashSet<ObjectiveKind> _soonFired = new HashSet<ObjectiveKind>();
        private int _worstPlayerDeficit;   // most negative (playerKills-enemyKills)
        private int _worstEnemyDeficit;
        private bool _playerComebackFired;
        private bool _enemyComebackFired;
        private double _lastEventTime = -1;

        /// <summary>Seconds without an event before an Ambient tick is due.</summary>
        public double AmbientIntervalSeconds = 14.0;

        public void Reset()
        {
            _prev = null;
            _firstBloodFired = false;
            _finishFired = false;
            _shareTierFired.Clear();
            _bountyFired.Clear();
            _soonFired.Clear();
            _worstPlayerDeficit = 0;
            _worstEnemyDeficit = 0;
            _playerComebackFired = false;
            _enemyComebackFired = false;
            _lastEventTime = -1;
        }

        /// <summary>
        /// Diffs <paramref name="snap"/> against the previous snapshot and
        /// appends events to <paramref name="output"/>. The tracker keeps a
        /// defensive copy of the fields it needs, so the caller may reuse
        /// and mutate its snapshot object between polls.
        /// </summary>
        public void Poll(BattleSnapshot snap, List<LiveEvent> output)
        {
            if (snap == null || output == null) return;
            if (_prev == null)
            {
                _prev = Clone(snap);
                _lastEventTime = snap.TimeSeconds;
                return; // first sighting is a baseline, not an event burst
            }

            int before = output.Count;
            DiffAthletes(snap, output);
            DiffTeamTotals(snap, output);
            DiffObjectives(snap, output);
            DiffComeback(snap, output);

            if (snap.Finished && !_finishFired)
            {
                _finishFired = true;
                LiveEvent ev = new LiveEvent(LiveEventKind.Finish, snap.Winner);
                FillCommon(ev, snap);
                output.Add(ev);
            }

            if (output.Count > before)
            {
                _lastEventTime = snap.TimeSeconds;
            }
            else if (!snap.Finished
                     && _lastEventTime >= 0
                     && snap.TimeSeconds - _lastEventTime >= AmbientIntervalSeconds)
            {
                _lastEventTime = snap.TimeSeconds;
                LiveEvent ev = new LiveEvent(LiveEventKind.Ambient, LiveSide.Neutral);
                FillCommon(ev, snap);
                output.Add(ev);
            }

            _prev = Clone(snap);
        }

        private void DiffAthletes(BattleSnapshot snap, List<LiveEvent> output)
        {
            // Index previous athletes by id.
            Dictionary<string, AthleteSnapshot> prevById = new Dictionary<string, AthleteSnapshot>();
            for (int i = 0; i < _prev.Athletes.Count; i++)
            {
                AthleteSnapshot a = _prev.Athletes[i];
                if (a != null && a.Id != null) prevById[a.Id] = a;
            }

            // Ace detection first: a side with >=5 athletes all dead, having
            // had someone alive last poll.
            LiveSide aceSide = DetectAce(snap, prevById);

            for (int i = 0; i < snap.Athletes.Count; i++)
            {
                AthleteSnapshot cur = snap.Athletes[i];
                if (cur == null || cur.Id == null) continue;
                AthleteSnapshot prev;
                if (!prevById.TryGetValue(cur.Id, out prev)) continue;

                int killDelta = cur.Kills - prev.Kills;
                if (killDelta > 0)
                {
                    if (!_firstBloodFired && TotalKills(_prev) <= 0)
                    {
                        _firstBloodFired = true;
                        LiveEvent fb = new LiveEvent(LiveEventKind.FirstBlood, cur.Side);
                        FillAthlete(fb, snap, cur);
                        output.Add(fb);
                    }
                    else if (killDelta >= 2)
                    {
                        LiveEvent mk = new LiveEvent(LiveEventKind.MultiKill, cur.Side);
                        mk.Count = Math.Min(killDelta, 5);
                        FillAthlete(mk, snap, cur);
                        output.Add(mk);
                    }
                    else if (aceSide == LiveSide.Neutral || cur.Side != aceSide)
                    {
                        LiveEvent k = new LiveEvent(LiveEventKind.Kill, cur.Side);
                        FillAthlete(k, snap, cur);
                        output.Add(k);
                    }

                    // Streak milestones ride along with the kill.
                    if (cur.Streak >= 8 && prev.Streak < 8)
                    {
                        LiveEvent leg = new LiveEvent(LiveEventKind.Legendary, cur.Side);
                        leg.Count = cur.Streak;
                        FillAthlete(leg, snap, cur);
                        output.Add(leg);
                    }
                    else if (cur.Streak >= 4 && prev.Streak < 4)
                    {
                        LiveEvent hot = new LiveEvent(LiveEventKind.HotStreak, cur.Side);
                        hot.Count = cur.Streak;
                        FillAthlete(hot, snap, cur);
                        output.Add(hot);
                    }
                }

                // Shutdown: a high-bounty / high-streak athlete died.
                if (prev.Alive && !cur.Alive && (prev.Bounty >= BountyHighThreshold || prev.Streak >= 5))
                {
                    LiveSide killerSide = cur.Side == LiveSide.Player ? LiveSide.Enemy
                                        : cur.Side == LiveSide.Enemy ? LiveSide.Player
                                        : LiveSide.Neutral;
                    LiveEvent sd = new LiveEvent(LiveEventKind.Shutdown, killerSide);
                    sd.Count = prev.Bounty;
                    FillAthlete(sd, snap, cur); // name/hero = the fallen star
                    output.Add(sd);
                }

                // Bounty threshold (once until it drops again).
                if (cur.Bounty >= BountyHighThreshold && !_bountyFired.Contains(cur.Id))
                {
                    _bountyFired.Add(cur.Id);
                    LiveEvent bh = new LiveEvent(LiveEventKind.BountyHigh, cur.Side);
                    bh.Count = cur.Bounty;
                    FillAthlete(bh, snap, cur);
                    output.Add(bh);
                }
                else if (cur.Bounty < BountyHighThreshold)
                {
                    _bountyFired.Remove(cur.Id);
                }

                // Damage-share tiers, once per athlete per tier.
                if (cur.DamageShare >= 0f)
                {
                    int[] tiers = { 50, 40, 30 };
                    for (int t = 0; t < tiers.Length; t++)
                    {
                        if (cur.DamageShare * 100f >= tiers[t])
                        {
                            string key = cur.Id + ":" + tiers[t];
                            if (_shareTierFired.Add(key))
                            {
                                LiveEvent ds = new LiveEvent(LiveEventKind.DamageShare, cur.Side);
                                ds.Tier = tiers[t];
                                ds.Share = cur.DamageShare;
                                FillAthlete(ds, snap, cur);
                                output.Add(ds);
                            }
                            break; // only the highest newly crossed tier
                        }
                    }
                }
            }

            if (aceSide != LiveSide.Neutral)
            {
                LiveEvent ace = new LiveEvent(LiveEventKind.Ace, aceSide);
                FillCommon(ace, snap);
                ace.Team = snap.TeamName(aceSide);
                output.Add(ace);
            }
        }

        private LiveSide DetectAce(BattleSnapshot snap, Dictionary<string, AthleteSnapshot> prevById)
        {
            int playerTotal = 0, playerDead = 0, enemyTotal = 0, enemyDead = 0;
            bool playerWasAlive = false, enemyWasAlive = false;
            for (int i = 0; i < snap.Athletes.Count; i++)
            {
                AthleteSnapshot a = snap.Athletes[i];
                if (a == null) continue;
                AthleteSnapshot prev;
                bool wasAlive = a.Id != null && prevById.TryGetValue(a.Id, out prev) && prev.Alive;
                if (a.Side == LiveSide.Player)
                {
                    playerTotal++; if (!a.Alive) playerDead++; if (wasAlive) playerWasAlive = true;
                }
                else if (a.Side == LiveSide.Enemy)
                {
                    enemyTotal++; if (!a.Alive) enemyDead++; if (wasAlive) enemyWasAlive = true;
                }
            }
            if (enemyTotal >= 5 && enemyDead >= enemyTotal && enemyWasAlive) return LiveSide.Player;
            if (playerTotal >= 5 && playerDead >= playerTotal && playerWasAlive) return LiveSide.Enemy;
            return LiveSide.Neutral;
        }

        private void DiffTeamTotals(BattleSnapshot snap, List<LiveEvent> output)
        {
            DiffTower(snap, output, LiveSide.Player, _prev.PlayerTowers, snap.PlayerTowers);
            DiffTower(snap, output, LiveSide.Enemy, _prev.EnemyTowers, snap.EnemyTowers);

            if (_prev.FirstTowerWinner == LiveSide.Neutral
                && snap.FirstTowerWinner != LiveSide.Neutral)
            {
                LiveEvent ev = new LiveEvent(LiveEventKind.FirstTower, snap.FirstTowerWinner);
                FillCommon(ev, snap);
                ev.Team = snap.TeamName(snap.FirstTowerWinner);
                output.Add(ev);
            }
        }

        private void DiffTower(BattleSnapshot snap, List<LiveEvent> output,
                               LiveSide side, int prevCount, int curCount)
        {
            if (prevCount < 0 || curCount < 0 || curCount <= prevCount) return;
            // First tower overall gets its own event via FirstTowerWinner;
            // generic tower events still fire for pacing, tiered by count.
            LiveEventKind kind = curCount >= 5 ? LiveEventKind.InnerTower
                               : curCount >= 2 ? LiveEventKind.OuterTower
                               : LiveEventKind.Tower;
            LiveEvent ev = new LiveEvent(kind, side);
            ev.Count = curCount;
            FillCommon(ev, snap);
            ev.Team = snap.TeamName(side);
            output.Add(ev);
        }

        private void DiffObjectives(BattleSnapshot snap, List<LiveEvent> output)
        {
            DiffStack(snap, output, LiveSide.Player, ObjectiveKind.Dragon,
                      _prev.PlayerDragonStacks, snap.PlayerDragonStacks);
            DiffStack(snap, output, LiveSide.Enemy, ObjectiveKind.Dragon,
                      _prev.EnemyDragonStacks, snap.EnemyDragonStacks);
            DiffStack(snap, output, LiveSide.Player, ObjectiveKind.Pioneer,
                      _prev.PlayerPioneerStacks, snap.PlayerPioneerStacks);
            DiffStack(snap, output, LiveSide.Enemy, ObjectiveKind.Pioneer,
                      _prev.EnemyPioneerStacks, snap.EnemyPioneerStacks);
            DiffStack(snap, output, LiveSide.Player, ObjectiveKind.Colossus,
                      _prev.PlayerColossusStacks, snap.PlayerColossusStacks);
            DiffStack(snap, output, LiveSide.Enemy, ObjectiveKind.Colossus,
                      _prev.EnemyColossusStacks, snap.EnemyColossusStacks);

            DiffSoon(snap, output, ObjectiveKind.Dragon, snap.DragonSoonIn);
            DiffSoon(snap, output, ObjectiveKind.Pioneer, snap.PioneerSoonIn);
            DiffSoon(snap, output, ObjectiveKind.Colossus, snap.ColossusSoonIn);
        }

        private void DiffStack(BattleSnapshot snap, List<LiveEvent> output, LiveSide side,
                               ObjectiveKind objective, int prevCount, int curCount)
        {
            if (prevCount < 0 || curCount < 0 || curCount <= prevCount) return;
            // First take = objective event; subsequent = stack event.
            LiveEventKind kind;
            if (objective == ObjectiveKind.Dragon)
                kind = prevCount == 0 ? LiveEventKind.Dragon : LiveEventKind.DragonStack;
            else if (objective == ObjectiveKind.Pioneer)
                kind = prevCount == 0 ? LiveEventKind.Pioneer : LiveEventKind.PioneerStack;
            else
                kind = prevCount == 0 ? LiveEventKind.Colossus : LiveEventKind.ColossusStack;

            LiveEvent ev = new LiveEvent(kind, side);
            ev.Objective = objective;
            ev.Count = curCount;
            FillCommon(ev, snap);
            ev.Team = snap.TeamName(side);
            output.Add(ev);
            _soonFired.Remove(objective); // next spawn may warn again
        }

        private void DiffSoon(BattleSnapshot snap, List<LiveEvent> output,
                              ObjectiveKind objective, float soonIn)
        {
            if (soonIn < 0f)
            {
                _soonFired.Remove(objective);
                return;
            }
            if (soonIn <= ObjectiveSoonWindowSeconds && _soonFired.Add(objective))
            {
                LiveEvent ev = new LiveEvent(LiveEventKind.ObjectiveSoon, LiveSide.Neutral);
                ev.Objective = objective;
                FillCommon(ev, snap);
                output.Add(ev);
            }
        }

        private void DiffComeback(BattleSnapshot snap, List<LiveEvent> output)
        {
            if (snap.PlayerKills < 0 || snap.EnemyKills < 0) return;
            int diff = snap.PlayerKills - snap.EnemyKills;
            if (diff < _worstPlayerDeficit) _worstPlayerDeficit = diff;
            if (-diff < _worstEnemyDeficit) _worstEnemyDeficit = -diff;

            if (!_playerComebackFired
                && _worstPlayerDeficit <= -ComebackSwing
                && diff >= 0)
            {
                _playerComebackFired = true;
                LiveEvent ev = new LiveEvent(LiveEventKind.Comeback, LiveSide.Player);
                FillCommon(ev, snap);
                ev.Team = snap.PlayerTeamName;
                output.Add(ev);
            }
            if (!_enemyComebackFired
                && _worstEnemyDeficit <= -ComebackSwing
                && diff <= 0)
            {
                // From the player's seat this reads as a collapse.
                _enemyComebackFired = true;
                LiveEvent ev = new LiveEvent(LiveEventKind.Collapse, LiveSide.Enemy);
                FillCommon(ev, snap);
                ev.Team = snap.EnemyTeamName;
                output.Add(ev);
            }
        }

        private static int TotalKills(BattleSnapshot snap)
        {
            int total = 0;
            if (snap.PlayerKills > 0) total += snap.PlayerKills;
            if (snap.EnemyKills > 0) total += snap.EnemyKills;
            if (total == 0)
            {
                for (int i = 0; i < snap.Athletes.Count; i++)
                    if (snap.Athletes[i] != null) total += snap.Athletes[i].Kills;
            }
            return total;
        }

        private static void FillCommon(LiveEvent ev, BattleSnapshot snap)
        {
            ev.Round = snap.Round;
            ev.TimeSeconds = snap.TimeSeconds;
        }

        private static void FillAthlete(LiveEvent ev, BattleSnapshot snap, AthleteSnapshot athlete)
        {
            FillCommon(ev, snap);
            ev.Name = athlete.Name;
            ev.Hero = athlete.Hero;
            ev.Kills = athlete.Kills;
            if (ev.Share < 0f) ev.Share = athlete.DamageShare;
            ev.Team = snap.TeamName(athlete.Side);
        }

        private static BattleSnapshot Clone(BattleSnapshot s)
        {
            BattleSnapshot c = new BattleSnapshot
            {
                TimeSeconds = s.TimeSeconds,
                Round = s.Round,
                InFight = s.InFight,
                Finished = s.Finished,
                Winner = s.Winner,
                PlayerKills = s.PlayerKills,
                EnemyKills = s.EnemyKills,
                PlayerTowers = s.PlayerTowers,
                EnemyTowers = s.EnemyTowers,
                FirstTowerWinner = s.FirstTowerWinner,
                PlayerDragonStacks = s.PlayerDragonStacks,
                EnemyDragonStacks = s.EnemyDragonStacks,
                PlayerPioneerStacks = s.PlayerPioneerStacks,
                EnemyPioneerStacks = s.EnemyPioneerStacks,
                PlayerColossusStacks = s.PlayerColossusStacks,
                EnemyColossusStacks = s.EnemyColossusStacks,
                DragonSoonIn = s.DragonSoonIn,
                PioneerSoonIn = s.PioneerSoonIn,
                ColossusSoonIn = s.ColossusSoonIn,
                PlayerTeamName = s.PlayerTeamName,
                EnemyTeamName = s.EnemyTeamName,
            };
            for (int i = 0; i < s.Athletes.Count; i++)
            {
                AthleteSnapshot a = s.Athletes[i];
                if (a == null) continue;
                c.Athletes.Add(new AthleteSnapshot
                {
                    Id = a.Id,
                    Side = a.Side,
                    Name = a.Name,
                    Hero = a.Hero,
                    Kills = a.Kills,
                    Deaths = a.Deaths,
                    Assists = a.Assists,
                    Streak = a.Streak,
                    Bounty = a.Bounty,
                    DamageShare = a.DamageShare,
                    Alive = a.Alive,
                });
            }
            return c;
        }
    }
}

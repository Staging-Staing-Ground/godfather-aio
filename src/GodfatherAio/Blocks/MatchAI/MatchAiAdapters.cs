using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using GameMain.BattleSystem;
using GameMain.UnitSystem;
using GameMain.UnitSystem.Equipment;
using GodfatherAio.Blocks.Equipment;
using GodfatherAio.Blocks.Heroes;
using UnityEngine;

namespace GodfatherAio.Blocks.MatchAI
{
    /// <summary>
    /// Phase 7B adapters: feed real game state into the pure Draft / Item /
    /// Card / Map decision models. Signatures verified via ILSpy against
    /// reference-game/Managed/Assembly-CSharp.dll (game assemblies only):
    ///   Battle.BattleTeams / Rounds, Battle.C_Unit.GetMiniBossCountDown(),
    ///     Battle.C_Data.GetPioneerCountDown()
    ///   BattleTeam.Heroes / Athletes / BanHeroes / EnergyCurrent /
    ///     HandCards.GetCards() / C_Data.GetWinMniBossCount() /
    ///     GetWinBossCount() / GetWinPioneerCount() / TowerCountGetValue()
    ///   Unit.Setting (UnitSetting.Key / RoleFlags) / Athlete /
    ///     BattleIsAlive / HeroRoleFlag / C_Data.GetGold() / GetHp() /
    ///     GetHpMax() / GetLevel() / GetKillCount() /
    ///     C_Equipment.AllEquipments (HeroEquipment.Setting.Key)
    ///   Athlete.C_Data.GetHeroData(UnitSetting, out AthleteHeroData)
    ///     -> .level / .heroEquipSettings (loadout)
    ///   BattleCard.Setting.Key / EnergyCost / Hero /
    ///     Setting.IsFightCard()|IsPokeCard()|IsFarmCard()|IsMoveCard()|
    ///     IsSupportCard() / Setting.CardSeries
    ///
    /// Every read is individually guarded (Safe/SafeInt): a broken signal
    /// degrades to a neutral default, never throws into the battle.
    ///
    /// Honest proxies / unknowns (no public API found):
    ///  - Draft relations (counter/synergy graph), OP tier and series pick
    ///    counts are not exposed to mods: RelationTo stays empty, OpTier 0,
    ///    PickedCountThisSeries from an optional caller-supplied table.
    ///    IsCoreHero is proxied by best mastery >= 7 on the deciding team.
    ///  - Team power is a proxy (level + HP fraction + kills + gold +
    ///    items), not the game's internal fight prediction.
    ///  - Card expected values are classification proxies from the card
    ///    setting's AI type helpers, not simulated outcomes.
    ///  - Map travel distance / lane pressure are not exposed: 0 / neutral.
    /// </summary>
    internal static class MatchAiAdapters
    {
        // ---------- shared helpers ----------

        internal static T Safe<T>(Func<T> read)
        {
            try { return read(); }
            catch (Exception) { return default(T); }
        }

        internal static int SafeInt(Func<int> read, int fallback)
        {
            try { return read(); }
            catch (Exception) { return fallback; }
        }

        internal static bool SafeBool(Func<bool> read)
        {
            try { return read(); }
            catch (Exception) { return false; }
        }

        public static string RoleName(HeroRoleFlags flags)
        {
            if ((flags & HeroRoleFlags.Top) != 0) return "top";
            if ((flags & HeroRoleFlags.Jug) != 0) return "jug";
            if ((flags & HeroRoleFlags.Mid) != 0) return "mid";
            if ((flags & HeroRoleFlags.Adc) != 0) return "adc";
            if ((flags & HeroRoleFlags.Sup) != 0) return "sup";
            return null;
        }

        public static HashSet<string> RoleNames(HeroRoleFlags flags)
        {
            var roles = new HashSet<string>();
            if ((flags & HeroRoleFlags.Top) != 0) roles.Add("top");
            if ((flags & HeroRoleFlags.Jug) != 0) roles.Add("jug");
            if ((flags & HeroRoleFlags.Mid) != 0) roles.Add("mid");
            if ((flags & HeroRoleFlags.Adc) != 0) roles.Add("adc");
            if ((flags & HeroRoleFlags.Sup) != 0) roles.Add("sup");
            return roles;
        }

        /// <summary>Team-power proxy; see class remarks. ~10 per hero.</summary>
        public static double TeamPower(BattleTeam team)
        {
            if (team == null) return 0.0;
            double power = 0.0;
            try
            {
                foreach (Unit unit in team.Heroes)
                {
                    if (unit == null) continue;
                    if (!SafeBool(() => unit.BattleIsAlive)) continue;
                    power += 4.0;
                    power += SafeInt(() => unit.C_Data.GetLevel(), 1) * 0.8;
                    int hp = SafeInt(() => unit.C_Data.GetHp(), 0);
                    int max = SafeInt(() => unit.C_Data.GetHpMax(), 0);
                    if (max > 0) power += 3.0 * Math.Max(0.0, Math.Min(1.0, (double)hp / max));
                    power += SafeInt(() => unit.C_Data.GetKillCount(), 0) * 0.7;
                    power += SafeInt(() => unit.C_Data.GetGold(), 0) / 1000.0;
                    power += SafeInt(() => unit.C_Equipment.AllEquipments.Count, 0) * 1.2;
                }
            }
            catch (Exception) { /* partial power is still usable */ }
            return power;
        }

        public static double PowerRatio(BattleTeam ours, BattleTeam enemy)
        {
            double o = TeamPower(ours), e = TeamPower(enemy);
            if (o <= 0 || e <= 0) return 1.0;
            double r = o / e;
            return Math.Max(0.4, Math.Min(2.5, r));
        }

        /// <summary>Logistic win probability from a power ratio.</summary>
        public static double WinProbability(double powerRatio)
        {
            double x = (powerRatio - 1.0) * 3.0;
            return 1.0 / (1.0 + Math.Exp(-x));
        }

        public static double LowestAllyHpFraction(BattleTeam team)
        {
            double lowest = 1.0;
            if (team == null) return lowest;
            try
            {
                foreach (Unit unit in team.Heroes)
                {
                    if (unit == null || !SafeBool(() => unit.BattleIsAlive)) continue;
                    int hp = SafeInt(() => unit.C_Data.GetHp(), 0);
                    int max = SafeInt(() => unit.C_Data.GetHpMax(), 0);
                    if (max > 0) lowest = Math.Min(lowest, (double)hp / max);
                }
            }
            catch (Exception) { }
            return lowest;
        }

        // ---------- Draft ----------

        /// <summary>
        /// Build draft candidates for <paramref name="pool"/> hero settings.
        /// When pool is null, candidates are the union of both teams'
        /// athletes' hero pools (heroData keys) — the heroes actually
        /// draftable by someone in this match.
        /// </summary>
        public static List<DraftCandidate> DraftCandidates(
            BattleTeam ours, BattleTeam enemy,
            IEnumerable<UnitSetting> pool = null,
            IDictionary<string, int> pickedCountThisSeries = null)
        {
            var settings = new Dictionary<string, UnitSetting>();
            if (pool != null)
            {
                foreach (UnitSetting s in pool)
                {
                    string key = Safe(() => s.Key);
                    if (key != null) settings[key] = s;
                }
            }
            else
            {
                CollectAthletePools(ours, settings);
                CollectAthletePools(enemy, settings);
            }

            HashSet<string> unavailable = UnavailableHeroKeys(ours, enemy);
            var result = new List<DraftCandidate>();
            foreach (KeyValuePair<string, UnitSetting> kv in settings)
            {
                UnitSetting setting = kv.Value;
                var c = new DraftCandidate
                {
                    HeroKey = kv.Key,
                    Slug = kv.Key.ToLowerInvariant(),
                    Available = !unavailable.Contains(kv.Key),
                    Roles = RoleNames(Safe(() => setting.RoleFlags)),
                };
                // AIO heroes respect their toggles / implemented state;
                // vanilla heroes are always enabled+implemented.
                HeroEntry aio = FindAioHero(kv.Key);
                if (aio != null)
                {
                    c.Slug = aio.Slug;
                    c.Implemented = aio.Implemented && HeroRegistry.IsRegistered(aio.Slug);
                    c.Enabled = HeroesOptions.HeroOn(aio.Slug);
                }
                int[] oursMastery = MasteryLevels(ours, setting);
                int[] enemyMastery = MasteryLevels(enemy, setting);
                c.BestMastery = oursMastery[0];
                c.SecondMastery = oursMastery[1];
                c.EnemyBestMastery = enemyMastery[0];
                c.EnemySecondMastery = enemyMastery[1];
                c.IsCoreHero = c.BestMastery >= 7 || c.EnemyBestMastery >= 7;
                int picked;
                if (pickedCountThisSeries != null &&
                    pickedCountThisSeries.TryGetValue(kv.Key, out picked))
                    c.PickedCountThisSeries = picked;
                // RelationTo / OpTier: no public API (see remarks).
                result.Add(c);
            }
            return result;
        }

        public static DraftContext DraftContextFor(
            BattleTeam ours, BattleTeam enemy, DraftActionKind action, bool hell)
        {
            var ctx = new DraftContext { Action = action, Hell = hell };
            CollectPickedKeys(ours, ctx.OurPicks, ctx.OurFilledRoles);
            CollectPickedKeys(enemy, ctx.EnemyPicks, null);
            return ctx;
        }

        private static void CollectAthletePools(
            BattleTeam team, Dictionary<string, UnitSetting> into)
        {
            if (team == null) return;
            try
            {
                foreach (Athlete athlete in team.Athletes)
                {
                    if (athlete == null) continue;
                    var keys = Safe(() => athlete.C_Data.GetHeroDataKeys());
                    if (keys == null) continue;
                    foreach (UnitSetting s in keys)
                    {
                        string key = Safe(() => s.Key);
                        if (key != null) into[key] = s;
                    }
                }
            }
            catch (Exception) { }
        }

        private static HashSet<string> UnavailableHeroKeys(
            BattleTeam ours, BattleTeam enemy)
        {
            var keys = new HashSet<string>();
            foreach (BattleTeam team in new[] { ours, enemy })
            {
                if (team == null) continue;
                try
                {
                    foreach (UnitSetting banned in team.BanHeroes)
                    {
                        string key = Safe(() => banned.Key);
                        if (key != null) keys.Add(key);
                    }
                    foreach (Unit unit in team.Heroes)
                    {
                        string key = Safe(() => unit.Setting.Key);
                        if (key != null) keys.Add(key);
                    }
                }
                catch (Exception) { }
            }
            return keys;
        }

        private static void CollectPickedKeys(
            BattleTeam team, List<string> picks, HashSet<string> filledRoles)
        {
            if (team == null) return;
            try
            {
                foreach (Unit unit in team.Heroes)
                {
                    string key = Safe(() => unit.Setting.Key);
                    if (key != null && !picks.Contains(key)) picks.Add(key);
                    if (filledRoles != null)
                        foreach (string role in RoleNames(Safe(() => unit.HeroRoleFlag)))
                            filledRoles.Add(role);
                }
            }
            catch (Exception) { }
        }

        /// <summary>Best and second mastery levels on a team for a hero.</summary>
        private static int[] MasteryLevels(BattleTeam team, UnitSetting setting)
        {
            int best = 0, second = 0;
            if (team == null || setting == null) return new[] { 0, 0 };
            try
            {
                foreach (Athlete athlete in team.Athletes)
                {
                    if (athlete == null) continue;
                    int level = SafeInt(() =>
                    {
                        AthleteHeroData data;
                        return athlete.C_Data.GetHeroData(setting, out data)
                            ? data.level : 0;
                    }, 0);
                    if (level > best) { second = best; best = level; }
                    else if (level > second) { second = level; }
                }
            }
            catch (Exception) { }
            return new[] { best, second };
        }

        private static HeroEntry FindAioHero(string heroKey)
        {
            foreach (HeroEntry hero in HeroRegistry.All)
                if (hero.Key == heroKey) return hero;
            return null;
        }

        // ---------- Items ----------

        public static string ItemCategoryName(EquipmentEntry entry)
        {
            if (entry == null) return "special";
            if (entry.Support) return "support";
            if (entry.Defence) return "defense";
            if (entry.Category == 2) return "mage";
            if (entry.Category == 1) return "warrior";
            return "special";
        }

        /// <summary>All 93 merged items as candidates (registry is data;
        /// unimplemented entries are marked and never chosen).</summary>
        public static List<ItemCandidate> ItemCandidates()
        {
            var result = new List<ItemCandidate>();
            foreach (EquipmentEntry entry in EquipmentRegistry.All)
            {
                var c = new ItemCandidate
                {
                    ItemId = entry.Key,
                    Slug = entry.Slug,
                    Implemented = entry.Implemented,
                    InPool = true, // rotation not exposed; pool injection is ours
                    Price = entry.Price,
                    Category = ItemCategoryName(entry),
                    Attack = entry.Attack,
                    Hp = entry.Hp,
                    Armor = entry.Armor,
                    CritChance = entry.CritChance,
                    CritDamage = entry.CritDamage,
                    Presence = entry.Presence,
                };
                string systems = entry.Systems ?? "";
                c.SupportActive = systems.Contains("support-active");
                c.TransformLine = systems.Contains("transform") ||
                                  systems.Contains("stacking") ||
                                  entry.Slug == "manamune" ||
                                  entry.Slug == "archangels_staff" ||
                                  entry.Slug == "rod_of_ages" ||
                                  entry.Slug == "mejais_soulstealer";
                // Guardian Angel keeps the merged-set last-slot rule.
                if (entry.Slug == "guardian_angel")
                    c.SlotRule = ItemSlotRule.Last;
                foreach (string tag in systems.Split(','))
                {
                    string t = tag.Trim();
                    if (t.Length > 0) c.Tags.Add(t);
                }
                if (systems.Contains("grievous")) c.Tags.Add("anti-heal");
                if (systems.Contains("penetration")) c.Tags.Add("penetration");
                if (systems.Contains("revive")) c.Tags.Add("revive");
                if (c.SupportActive) c.Tags.Add("support-active");
                result.Add(c);
            }
            return result;
        }

        public static ItemContext ItemContextFor(Unit hero, Battle battle)
        {
            var ctx = new ItemContext();
            if (hero == null) return ctx;
            ctx.HeroSlug = Safe(() => hero.Setting.Key);
            HeroEntry aio = ctx.HeroSlug != null ? FindAioHero(ctx.HeroSlug) : null;
            if (aio != null) ctx.HeroSlug = aio.Slug;
            ctx.Role = RoleName(Safe(() => hero.HeroRoleFlag));
            ctx.Gold = SafeInt(() => hero.C_Data.GetGold(), 0);
            ctx.MapRound = battle != null ? SafeInt(() => battle.Rounds, 0) : 0;

            try
            {
                foreach (HeroEquipment owned in hero.C_Equipment.AllEquipments)
                {
                    string key = Safe(() => owned.Setting.Key);
                    if (key == null) continue;
                    if (!ctx.OwnedItemIds.Add(key)) continue;
                    ctx.OrdinarySlotsUsed++;
                    if (key.StartsWith("aio.exclusive.",
                                       StringComparison.Ordinal))
                        ctx.HasExclusive = true;
                    EquipmentEntry entry = FindEquipment(key);
                    if (entry != null)
                        ctx.OwnedCategories.Add(ItemCategoryName(entry));
                }
            }
            catch (Exception) { }

            // Loadout from the athlete's hero data (must/may build picks).
            try
            {
                Athlete athlete = hero.Athlete;
                UnitSetting setting = hero.Setting;
                if (athlete != null && setting != null)
                {
                    AthleteHeroData data;
                    if (athlete.C_Data.GetHeroData(setting, out data) &&
                        data.heroEquipSettings != null)
                    {
                        foreach (HeroEquipmentSetting equip in data.heroEquipSettings)
                        {
                            string key = Safe(() => equip.Key);
                            if (key != null) ctx.LoadoutItemIds.Add(key);
                        }
                    }
                }
            }
            catch (Exception) { }

            BattleTeam team = Safe(() => hero.BattleTeam);
            if (team != null)
                ctx.Behind = PowerRatio(team, Safe(() => team.BattleTeamEnemy)) < 0.95;
            return ctx;
        }

        private static EquipmentEntry FindEquipment(string key)
        {
            foreach (EquipmentEntry entry in EquipmentRegistry.All)
                if (entry.Key == key) return entry;
            return null;
        }

        // ---------- Cards ----------

        public static List<CardCandidate> CardCandidates(BattleTeam team)
        {
            var result = new List<CardCandidate>();
            if (team == null) return result;
            int energy = SafeInt(() => team.EnergyCurrent, 0);
            double lowestEnemyHp = LowestAllyHpFraction(
                Safe(() => team.BattleTeamEnemy));
            try
            {
                foreach (BattleCard card in team.C_Cards.HandCards.GetCards())
                {
                    if (card == null) continue;
                    string key = Safe(() => card.Setting.Key) ?? "unknown";
                    int cost = SafeInt(() => card.EnergyCost, 0);
                    var c = new CardCandidate
                    {
                        // Unique per instance: planner dedupes by CardId.
                        CardId = key + "#" + Safe(() => card.Id.ToString()),
                        Cost = cost,
                        Usable = cost <= energy,
                    };
                    // Classification proxies (see remarks).
                    if (SafeBool(() => card.Setting.IsFightCard()))
                    {
                        c.ExpectedDamage = 120.0 + 60.0 * cost;
                        c.KillProbability = lowestEnemyHp < 0.35 ? 0.45 : 0.12;
                        c.ComboTags.Add("fight");
                    }
                    if (SafeBool(() => card.Setting.IsPokeCard()))
                    {
                        c.ExpectedDamage += 50.0 + 25.0 * cost;
                        c.ComboTags.Add("poke");
                    }
                    if (SafeBool(() => card.Setting.IsFarmCard()))
                    {
                        c.SetupValue += 6.0;
                        c.ComboTags.Add("farm");
                    }
                    if (SafeBool(() => card.Setting.IsMoveCard()))
                    {
                        c.SetupValue += 5.0;
                        c.ObjectiveValue += 8.0;
                        c.ComboTags.Add("move");
                    }
                    if (SafeBool(() => card.Setting.IsSupportCard()))
                    {
                        c.ExpectedHeal = 60.0 + 40.0 * cost;
                        c.ExpectedShield = 50.0 + 30.0 * cost;
                        c.ComboTags.Add("support");
                    }
                    c.IsDerived = key.StartsWith("AIO_", StringComparison.Ordinal) ||
                                  key.IndexOf("DERIVED", StringComparison.Ordinal) >= 0;
                    c.IsSupportActive = c.IsDerived &&
                        (key.IndexOf("LOCKET", StringComparison.Ordinal) >= 0 ||
                         key.IndexOf("REDEMPTION", StringComparison.Ordinal) >= 0 ||
                         key.IndexOf("SHURELYA", StringComparison.Ordinal) >= 0 ||
                         key.IndexOf("KNIGHT", StringComparison.Ordinal) >= 0);
                    if (c.IsSupportActive) c.ComboTags.Add("support-active");
                    // Draw proxy: support/move cards cycle the hand.
                    if (c.ComboTags.Contains("support") ||
                        c.ComboTags.Contains("move"))
                        c.DrawCount = 1;
                    var series = Safe(() => card.Setting.CardSeries);
                    if (series != null)
                        foreach (string s in series)
                            if (!string.IsNullOrEmpty(s)) c.ComboTags.Add(s);
                    result.Add(c);
                }
            }
            catch (Exception) { }
            return result;
        }

        public static CardContext CardContextFor(BattleTeam team, Battle battle)
        {
            int energy = team != null ? SafeInt(() => team.EnergyCurrent, 0) : 0;
            int round = battle != null ? SafeInt(() => battle.Rounds, 0) : 0;
            int handCount = 0;
            if (team != null)
            {
                try
                {
                    foreach (BattleCard ignored in team.C_Cards.HandCards.GetCards())
                        handCount++;
                }
                catch (Exception) { handCount = 0; }
            }
            return new CardContext
            {
                Energy = energy,
                // Cheap state version: changes with round/energy/hand size.
                StateVersion = round * 1000 + energy * 10 + handCount,
                TeamPowerRatio = team != null
                    ? PowerRatio(team, Safe(() => team.BattleTeamEnemy)) : 1.0,
            };
        }

        // ---------- Map ----------

        public static MapContext MapContextFor(
            BattleTeam ours, BattleTeam enemy, bool evelynnRevealed = false)
        {
            return new MapContext
            {
                TeamPowerRatio = PowerRatio(ours, enemy),
                LowestAllyHpFraction = LowestAllyHpFraction(ours),
                EvelynnInMatch = TeamHasHero(enemy, "AIO_HERO_EVELYNN") ||
                                 TeamHasHero(ours, "AIO_HERO_EVELYNN"),
                EvelynnRevealed = evelynnRevealed,
            };
        }

        private static bool TeamHasHero(BattleTeam team, string heroKey)
        {
            if (team == null) return false;
            try
            {
                foreach (Unit unit in team.Heroes)
                    if (Safe(() => unit.Setting.Key) == heroKey) return true;
            }
            catch (Exception) { }
            return false;
        }

        /// <summary>
        /// Candidate map actions from live objective/tower state. Travel
        /// distance and lane pressure are not exposed (0 / neutral);
        /// ambush belief comes from the caller's EvelynnBelief if supplied.
        /// </summary>
        public static List<MapAction> MapActions(
            Battle battle, BattleTeam ours, BattleTeam enemy,
            double ambushBelief = 0.0, double reconHitProbability = 0.0)
        {
            double ratio = PowerRatio(ours, enemy);
            double win = WinProbability(ratio);
            double lowestHp = LowestAllyHpFraction(ours);
            var actions = new List<MapAction>
            {
                new MapAction { Id = "hold", Kind = MapActionKind.Hold },
                new MapAction
                {
                    Id = "poke", Kind = MapActionKind.Poke,
                    WinProbability = win, ExpectedGold = 60,
                    DeathRisk = 0.08, AmbushBelief = ambushBelief,
                },
                new MapAction
                {
                    Id = "push", Kind = MapActionKind.Push,
                    ObjectiveValue = 35, ExpectedGold = 90, LanePressure = 0.5,
                    DeathRisk = 0.12, AmbushBelief = ambushBelief,
                },
                new MapAction
                {
                    Id = "fight", Kind = MapActionKind.Fight,
                    WinProbability = win, ExpectedGold = 150, ExpectedExp = 80,
                    DeathRisk = Math.Max(0.05, 0.45 - win * 0.3),
                    AmbushBelief = ambushBelief,
                },
                new MapAction
                {
                    Id = "retreat", Kind = MapActionKind.Retreat,
                    DeathRisk = 0.01,
                },
            };

            if (battle != null && ours != null)
            {
                int dragonIn = SafeInt(() => battle.C_Unit.GetMiniBossCountDown(), -1);
                int pioneerIn = SafeInt(() => battle.C_Data.GetPioneerCountDown(), -1);
                int dragonStacks = SafeInt(() => ours.C_Data.GetWinMniBossCount(), 0);
                int colossusStacks = SafeInt(() => ours.C_Data.GetWinBossCount(), 0);
                if (dragonIn <= 1)
                    actions.Add(Objective("dragon", win,
                        45 + dragonStacks * 12, ambushBelief));
                if (pioneerIn <= 1)
                    actions.Add(Objective("pioneer", win, 40, ambushBelief));
                // Colossus (Baron-equivalent): no simple countdown; offer
                // when stacks exist or late game.
                int round = SafeInt(() => battle.Rounds, 0);
                if (colossusStacks > 0 || round >= 30)
                    actions.Add(Objective("colossus", win,
                        70 + colossusStacks * 10, ambushBelief));
            }

            MapContext ctx = MapContextFor(ours, enemy);
            if (ctx.EvelynnInMatch && !ctx.EvelynnRevealed)
                actions.Add(new MapAction
                {
                    Id = "recon", Kind = MapActionKind.Recon,
                    ReconHitProbability = reconHitProbability > 0
                        ? reconHitProbability : 0.25,
                });
            if (lowestHp > 0.6)
                actions.RemoveAll(a => a.Id == "retreat");
            return actions;
        }

        private static MapAction Objective(
            string id, double win, double value, double ambushBelief)
        {
            return new MapAction
            {
                Id = id, Kind = MapActionKind.Objective,
                WinProbability = win, ObjectiveValue = value,
                ExpectedGold = 120, ExpectedExp = 60,
                DeathRisk = Math.Max(0.05, 0.4 - win * 0.25),
                AmbushBelief = ambushBelief,
            };
        }

        // ---------- one-call decisions (trace-friendly) ----------

        /// <summary>Run all four models against live state and return a
        /// one-line summary for Trace logging. Never throws.</summary>
        public static string SummarizeDecisions(Battle battle, BattleTeam team)
        {
            try
            {
                if (battle == null || team == null) return "no battle/team";
                BattleTeam enemy = Safe(() => team.BattleTeamEnemy);
                AiProfileSet profile = AiProfiles.Ordinary;

                CardPlan plan = CardAi.Plan(
                    CardCandidates(team), CardContextFor(team, battle), profile.Cards);
                MapDecision map = MapAi.Decide(
                    MapActions(battle, team, enemy),
                    MapContextFor(team, enemy), profile.Map);
                DraftDecision pick = DraftAi.Decide(
                    DraftCandidates(team, enemy),
                    DraftContextFor(team, enemy, DraftActionKind.Pick, false),
                    profile.Draft);

                string itemSummary = "n/a";
                foreach (Unit hero in team.Heroes)
                {
                    if (hero == null) continue;
                    ItemDecision item = ItemAi.Decide(
                        ItemCandidates(), ItemContextFor(hero, battle), profile.Items);
                    itemSummary = item != null && item.Choice != null
                        ? item.Choice.Slug : "none-affordable";
                    break;
                }

                return "round=" + SafeInt(() => battle.Rounds, -1) +
                       " energy=" + SafeInt(() => team.EnergyCurrent, -1) +
                       " cardPlan=" + (plan.EndTurn ? "end-turn"
                           : plan.Cards.Count + " cards/" + plan.TotalCost + " energy") +
                       " map=" + (map != null && map.Choice != null ? map.Choice.Id : "?") +
                       " draftPick=" + (pick != null && pick.Choice != null
                           ? pick.Choice.HeroKey : "?") +
                       " item=" + itemSummary +
                       " powerRatio=" + PowerRatio(team, enemy).ToString("0.00");
            }
            catch (Exception ex)
            {
                return "adapter summary failed: " + ex.Message;
            }
        }
    }
}

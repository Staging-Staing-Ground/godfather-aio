using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum CareerRecordMetric
    {
        Kills, Assists, Deaths, Wins, MvpCount, Objectives, DamageDealt,
        HealingDone, VisionScore, GoldEarned
    }

    /// <summary>One of the 10 career personalities. EN names are from the
    /// design doc; ZH names are designed (ZH-first, user veto). Each scales
    /// one athlete ability from a cumulative career record, settled at
    /// match start (design §4). Curves are designed defaults.</summary>
    internal sealed class CareerPersonalityEntry
    {
        public string Id;             // aio.personality.cp01
        public string Key;            // PERSONALITY_AIO_CP01
        public string NameZh;
        public string NameEn;
        public CareerRecordMetric Metric;
        public AthleteAbilityFlags Ability;
        public double PerSqrtRecord;  // bonus = floor(sqrt(record) * this)
        public int Cap;

        public int ComputeBonus(long record)
        {
            if (record <= 0) return 0;
            int bonus = (int)Math.Floor(Math.Sqrt(record) * PerSqrtRecord);
            return bonus > Cap ? Cap : bonus;
        }
    }

    internal static class CareerPersonalities
    {
        public static readonly CareerPersonalityEntry[] All =
        {
            E(1, "锋芒毕露", "Razor Edge", CareerRecordMetric.Kills, AthleteAbilityFlags.Aggressive, 0.60, 12),
            E(2, "冷酷无情", "Ruthless", CareerRecordMetric.Kills, AthleteAbilityFlags.Exercise, 0.50, 10),
            E(3, "稳如磐石", "Dependable", CareerRecordMetric.Wins, AthleteAbilityFlags.Defence, 0.80, 12),
            E(4, "好胜心切", "Competitive", CareerRecordMetric.MvpCount, AthleteAbilityFlags.Aggressive, 1.20, 12),
            E(5, "百折不挠", "Resilient", CareerRecordMetric.Deaths, AthleteAbilityFlags.Defence, 0.45, 10),
            E(6, "不知疲倦", "Relentless", CareerRecordMetric.Objectives, AthleteAbilityFlags.Farming, 0.70, 12),
            E(7, "洞若观火", "Keen Eye", CareerRecordMetric.VisionScore, AthleteAbilityFlags.Reflection, 0.25, 10),
            E(8, "嗜血好战", "Bloodthirsty", CareerRecordMetric.DamageDealt, AthleteAbilityFlags.Aggressive, 0.02, 12),
            E(9, "成人之美", "Enabler", CareerRecordMetric.Assists, AthleteAbilityFlags.Reflection, 0.55, 12),
            E(10, "万众瞩目", "Showboat", CareerRecordMetric.GoldEarned, AthleteAbilityFlags.Farming, 0.01, 10),
        };

        private static CareerPersonalityEntry E(int n, string zh, string en,
            CareerRecordMetric metric, AthleteAbilityFlags ability, double per, int cap)
        {
            return new CareerPersonalityEntry
            {
                Id = "aio.personality.cp" + n.ToString("00"),
                Key = "PERSONALITY_AIO_CP" + n.ToString("00"),
                NameZh = zh,
                NameEn = en,
                Metric = metric,
                Ability = ability,
                PerSqrtRecord = per,
                Cap = cap,
            };
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            if (All.Length != 10) errors.Add("expected 10 personalities, got " + All.Length);
            foreach (CareerPersonalityEntry p in All)
            {
                if (string.IsNullOrEmpty(p.NameZh)) errors.Add(p.Id + ": missing ZH");
                if (p.Cap <= 0) errors.Add(p.Id + ": cap must be positive");
                if (p.ComputeBonus(0) != 0) errors.Add(p.Id + ": bonus at 0 record");
                if (p.ComputeBonus(long.MaxValue / 4) != p.Cap)
                    errors.Add(p.Id + ": bonus does not cap");
            }
            return errors;
        }

        /// <summary>
        /// Builds setting objects but does NOT register them by default:
        /// AthletePersonalitySettingObject has no canLearn-style opt-out,
        /// so registering inert personalities could leak them into athlete
        /// generation. Registration stays gated until the personality pool
        /// API is confirmed in-game (API unknown). abilityMax carries the
        /// designed cap so the objects are meaningful once wired.
        /// </summary>
        public static List<AthletePersonalitySettingObject> BuildSettingObjects()
        {
            var result = new List<AthletePersonalitySettingObject>();
            for (int i = 0; i < All.Length; i++)
            {
                CareerPersonalityEntry p = All[i];
                var obj = new AthletePersonalitySettingObject
                {
                    Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003" + (200 + i).ToString("000")),
                    rarity = AthletePersonalityRarity.SR,
                    iconUrl = "Texture/personalities/cp" + (i + 1).ToString("00") + ".png",
                };
                obj.name = p.Key;
                obj.ShowName = p.Key;
                obj.abilityMax[p.Ability] = p.Cap;
                result.Add(obj);
            }
            return result;
        }

        public static int Register(SettingObjectLoadedContext context, bool force)
        {
            if (!force)
            {
                Debug.Log("[GodfatherAIO][Heroes] Career personalities built (" +
                          All.Length + ") but not registered: pool opt-out API unconfirmed.");
                return 0;
            }
            if (context == null || !HeroesOptions.Get(HeroesOptions.PersonalitiesEnabled))
                return 0;
            int count = 0;
            foreach (AthletePersonalitySettingObject obj in BuildSettingObjects())
            {
                try { context.AddObject(obj); count++; }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Heroes] Personality registration failed: " +
                                     ex.Message);
                }
            }
            return count;
        }
    }

    /// <summary>Persistable career-record totals for one athlete.
    /// Toggle-off policy (design §4): stop accruing/applying on new run,
    /// totals retained. Serialization into the save is an API unknown;
    /// this model is the in-memory shape that will be persisted.</summary>
    internal sealed class CareerRecordState
    {
        private readonly Dictionary<CareerRecordMetric, long> _totals =
            new Dictionary<CareerRecordMetric, long>();

        public long Get(CareerRecordMetric metric)
        {
            long v;
            return _totals.TryGetValue(metric, out v) ? v : 0;
        }

        public void Add(CareerRecordMetric metric, long delta)
        {
            if (!HeroesOptions.Get(HeroesOptions.PersonalitiesEnabled)) return;
            _totals[metric] = Get(metric) + delta;
        }

        /// <summary>Match-start settlement: ability bonus per personality.</summary>
        public int SettleBonus(CareerPersonalityEntry personality)
        {
            if (personality == null ||
                !HeroesOptions.Get(HeroesOptions.PersonalitiesEnabled))
                return 0;
            return personality.ComputeBonus(Get(personality.Metric));
        }
    }
}

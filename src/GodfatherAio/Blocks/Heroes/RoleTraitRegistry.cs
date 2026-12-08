using System;
using System.Collections.Generic;
using GameMain.AthleteSystem;
using GameMain.UnitSystem;
using UnityEngine;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum RoleTraitKind { Combat, Development }
    internal enum RoleTraitPath { Role, Synergy, Collection }

    /// <summary>One of the 30 role traits (5 roles x 3 combat + 3
    /// development, each with a 4-level skill). Names/effects are our own
    /// designed wording (parity of structure; exact original trait text is
    /// not documented, so these are flagged designed / user-veto).</summary>
    internal sealed class RoleTraitEntry
    {
        public string Id;             // aio.trait.top.combat.1
        public string Key;            // TRAIT_AIO_TOP_COMBAT_1
        public string RoleSlug;       // top/jug/mid/adc/sup
        public HeroRoleFlags Role;
        public RoleTraitKind Kind;
        public RoleTraitPath Path;
        public string NameZh;
        public string NameEn;
        public string EffectZh;
        public string EffectEn;
        public int MaxLevel { get { return 4; } }
        public string Toggle { get { return HeroesOptions.RoleTraitToggle(RoleSlug); } }
    }

    internal static class RoleTraitRegistry
    {
        public static readonly string[] RoleSlugs = { "top", "jug", "mid", "adc", "sup" };

        private static readonly HeroRoleFlags[] RoleFlags =
        {
            HeroRoleFlags.Top, HeroRoleFlags.Jug, HeroRoleFlags.Mid,
            HeroRoleFlags.Adc, HeroRoleFlags.Sup
        };

        // [role][0..2 combat, 3..5 development] — designed names, ZH first.
        private static readonly string[,] NamesZh =
        {
            { "压线先锋", "孤岛守望", "侧翼切入", "抗压发育", "单带牵制", "传送支援" },
            { "野区猎手", "节奏引擎", "资源掌控", "路线规划", "反蹲意识", "先锋指挥" },
            { "线权压制", "游走支援", "爆发核心", "补刀功底", "视野布控", "团战站位" },
            { "走砍精通", "输出机器", "残局收割", "发育节奏", "保命走位", "装备理解" },
            { "开团先手", "保护核心", "视野大师", "游走联动", "消耗拉扯", "指挥调度" },
        };

        private static readonly string[,] NamesEn =
        {
            { "Line Pressure", "Island Watch", "Flank Entry", "Pressure Farming", "Split Threat", "Teleport Support" },
            { "Jungle Hunter", "Tempo Engine", "Resource Control", "Pathing Plan", "Counter-Gank Sense", "Objective Caller" },
            { "Lane Priority", "Roam Support", "Burst Core", "Last-Hit Craft", "Vision Control", "Teamfight Positioning" },
            { "Kiting Mastery", "Damage Engine", "Cleanup Closer", "Farm Tempo", "Survival Footwork", "Item Insight" },
            { "First Engage", "Core Guardian", "Vision Master", "Roam Link", "Poke and Pull", "Shot Calling" },
        };

        public static readonly RoleTraitEntry[] All = Build();

        private static RoleTraitEntry[] Build()
        {
            var list = new List<RoleTraitEntry>();
            for (int r = 0; r < RoleSlugs.Length; r++)
            {
                for (int i = 0; i < 6; i++)
                {
                    bool combat = i < 3;
                    int n = (i % 3) + 1;
                    string kindSlug = combat ? "combat" : "development";
                    list.Add(new RoleTraitEntry
                    {
                        Id = "aio.trait." + RoleSlugs[r] + "." + kindSlug + "." + n,
                        Key = "TRAIT_AIO_" + RoleSlugs[r].ToUpperInvariant() + "_" +
                              kindSlug.ToUpperInvariant() + "_" + n,
                        RoleSlug = RoleSlugs[r],
                        Role = RoleFlags[r],
                        Kind = combat ? RoleTraitKind.Combat : RoleTraitKind.Development,
                        // Paths rotate role/synergy/collection across the
                        // three slots of each kind (design §3).
                        Path = (RoleTraitPath)(i % 3),
                        NameZh = NamesZh[r, i],
                        NameEn = NamesEn[r, i],
                        EffectZh = combat
                            ? "战斗特性（4级技能）：随等级提升本位置的战斗收益，收藏节点附带代价。"
                            : "养成特性（4级技能）：随等级提升本位置的成长收益，收藏节点附带代价。",
                        EffectEn = combat
                            ? "Combat trait (4-level skill): raises this role's fight payoff per level; collection nodes carry a cost."
                            : "Development trait (4-level skill): raises this role's growth payoff per level; collection nodes carry a cost.",
                    });
                }
            }
            return list.ToArray();
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (RoleTraitEntry t in All)
            {
                if (!ids.Add(t.Id)) errors.Add("duplicate trait " + t.Id);
                if (string.IsNullOrEmpty(t.NameZh)) errors.Add(t.Id + ": missing ZH");
            }
            if (All.Length != 30) errors.Add("expected 30 traits, got " + All.Length);
            return errors;
        }

        /// <summary>
        /// Builds inert setting objects for the 30 traits. canLearn=false
        /// keeps them out of the learnable trait pool until their effector
        /// missions are implemented per trait — registering live-but-empty
        /// traits into the pool would dilute drafts. Combat traits map to
        /// AthleteTraitTypes.Prime, development to Develop; series groups
        /// them per role for the future collection UI.
        /// </summary>
        public static List<AthleteTraitSettingObject> BuildSettingObjects()
        {
            var result = new List<AthleteTraitSettingObject>();
            for (int i = 0; i < All.Length; i++)
            {
                RoleTraitEntry t = All[i];
                var obj = new AthleteTraitSettingObject
                {
                    Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003" + (100 + i).ToString("000")),
                    traitType = t.Kind == RoleTraitKind.Combat
                        ? AthleteTraitTypes.Prime
                        : AthleteTraitTypes.Develop,
                    traitName = t.NameZh,
                    traitEffect = t.EffectZh,
                    traitTextureUrl = "Texture/traits/" + t.RoleSlug + "_" +
                                      (t.Kind == RoleTraitKind.Combat ? "combat" : "development") +
                                      "_" + ((i % 3) + 1) + ".png",
                    canLearn = false, // stub guard, see summary
                    level = 1,
                    series = "aio.role." + t.RoleSlug,
                    skillRoleFlag = t.Role,
                };
                obj.name = t.Key;
                obj.ShowName = t.Key;
                obj.traitRequest.Add(t.Role);
                result.Add(obj);
            }
            return result;
        }

        public static int Register(SettingObjectLoadedContext context)
        {
            if (context == null || !HeroesOptions.Get(HeroesOptions.RoleTraitsEnabled))
                return 0;
            int count = 0;
            List<AthleteTraitSettingObject> objects = BuildSettingObjects();
            for (int i = 0; i < objects.Count; i++)
            {
                if (!HeroesOptions.Get(All[i].Toggle)) continue;
                try
                {
                    context.AddObject(objects[i]);
                    count++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[GodfatherAIO][Heroes] Trait " + All[i].Id +
                                     " registration failed: " + ex.Message);
                }
            }
            Debug.Log("[GodfatherAIO][Heroes] Registered " + count +
                      " role-trait stubs (canLearn=false until effects land).");
            return count;
        }
    }
}

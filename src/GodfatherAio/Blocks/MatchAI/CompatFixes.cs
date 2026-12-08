using System.Collections.Generic;

namespace GodfatherAio.Blocks.MatchAI
{
    internal enum DamageClass { Attack, Ability, Indirect }
    internal enum CritRule { Never, Normal, ExceptionNoted }
    internal enum CompatSurface { OfficialApi, NeedsCompatHook }

    internal sealed class CompatFix
    {
        public string Id;
        public string ToggleKey;
        public CompatSurface Surface;
        public string SummaryZh;
        public string SummaryEn;
        public bool On { get { return MatchAiOptions.CompatOn(ToggleKey); } }
    }

    /// <summary>
    /// Compatibility fixes, deliberately separated from Match AI
    /// (design §6): these keep content mechanically correct and must
    /// stay on even when every MatchAI submodule is off. This file is
    /// the registry + the pure classification logic; it contains no
    /// Harmony and no patching. Fixes whose surface is NeedsCompatHook
    /// are inert until a future Compat module provides the named hook
    /// (see docs/matchai-traits-objectives.md §2 for the exact list).
    /// </summary>
    internal static class CompatFixes
    {
        public static readonly CompatFix[] All =
        {
            new CompatFix
            {
                Id = "compat.damage-classification",
                ToggleKey = MatchAiOptions.CompatDamageClassification,
                Surface = CompatSurface.NeedsCompatHook,
                SummaryZh = "伤害分类（普攻/技能/间接）与暴击例外规则",
                SummaryEn = "Damage classification (attack/ability/indirect) and crit exceptions",
            },
            new CompatFix
            {
                Id = "compat.draft-pool-filter",
                ToggleKey = MatchAiOptions.CompatDraftPoolFilter,
                Surface = CompatSurface.NeedsCompatHook,
                SummaryZh = "禁用英雄不进入 BP/野区/对方选人池",
                SummaryEn = "Disabled heroes excluded from BP/jungle/opponent pools",
            },
            new CompatFix
            {
                Id = "compat.card-cost-pipeline",
                ToggleKey = MatchAiOptions.CompatCardCostPipeline,
                Surface = CompatSurface.NeedsCompatHook,
                SummaryZh = "卡牌费用修正管线（羁绊/法力等折扣叠加）",
                SummaryEn = "Card-cost modifier pipeline (bond/mana discounts compose)",
            },
        };

        /// <summary>
        /// Crit exceptions are data, not special-case code (design §2.1).
        /// Key: ability id. Noted exceptions from the spec: Kindred Q
        /// arrows trigger on-hit per arrow; Yone Q and tornado can crit;
        /// Viego R never crits; Jhin R final shot and Viego M7 Q keep
        /// their documented exceptions.
        /// </summary>
        public static readonly Dictionary<string, CritRule> CritExceptions =
            new Dictionary<string, CritRule>
            {
                { "aio.ability.kindred.q", CritRule.ExceptionNoted },
                { "aio.ability.yone.q", CritRule.Normal },
                { "aio.ability.yone.tornado", CritRule.Normal },
                { "aio.ability.viego.r", CritRule.Never },
                { "aio.ability.jhin.r.final", CritRule.ExceptionNoted },
                { "aio.ability.viego.q.m7", CritRule.ExceptionNoted },
            };

        /// <summary>
        /// Classify a damage instance for item-effect triggering.
        /// Rules (design §1.2/§2): native attacks are Attack; pure
        /// skills and reflection stay Ability; knock-on damage keeps
        /// its Indirect boundary and never upgrades to Attack.
        /// </summary>
        public static DamageClass Classify(bool isNativeAttack,
                                           bool isSkill,
                                           bool isReflection,
                                           bool isKnockOn)
        {
            if (isKnockOn) return DamageClass.Indirect;
            if (isNativeAttack && !isSkill && !isReflection)
                return DamageClass.Attack;
            return DamageClass.Ability;
        }

        public static bool CanCrit(string abilityId, DamageClass cls)
        {
            if (!MatchAiOptions.CompatOn(MatchAiOptions.CompatDamageClassification))
                return cls == DamageClass.Attack;
            CritRule rule;
            if (abilityId != null && CritExceptions.TryGetValue(abilityId, out rule))
                return rule != CritRule.Never;
            return cls == DamageClass.Attack;
        }

        /// <summary>On-hit item effects trigger on Attack-class damage,
        /// plus per-arrow exceptions (Kindred Q).</summary>
        public static bool TriggersOnHit(string abilityId, DamageClass cls)
        {
            if (cls == DamageClass.Attack) return true;
            return abilityId == "aio.ability.kindred.q";
        }

        public static List<string> Validate()
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (CompatFix f in All)
            {
                if (!ids.Add(f.Id)) errors.Add("duplicate compat fix " + f.Id);
                if (string.IsNullOrEmpty(f.SummaryZh))
                    errors.Add(f.Id + ": missing ZH summary");
            }
            return errors;
        }
    }
}

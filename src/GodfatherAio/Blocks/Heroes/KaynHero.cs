using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    internal enum KaynForm
    {
        Base, Rhaast, ShadowAssassin
    }

    /// <summary>
    /// Kayn form-choice model (pure logic). Combat builds two progress
    /// tracks: melee favours Rhaast (sustain), ranged favours the
    /// Shadow Assassin (burst). When combined progress first reaches
    /// 100, the higher track is locked in as the favoured form and
    /// unlocks immediately (ties favour Rhaast). The unfavoured form
    /// unlocks later, whichever comes first: +50 further progress in
    /// its own track measured from its value at favoured unlock, or
    /// 10 phase ticks waited after favoured unlock. Unlocking only
    /// grants a choice card (see DerivedCards); transformation happens
    /// when the player plays 暗裔/影流, never automatically. Numbers
    /// approved by Li (100 / +50 / 10 ticks).
    /// </summary>
    internal sealed class KaynForms
    {
        public const int ProgressToChoose = 100;
        public const int UnfavouredExtraProgress = 50;
        public const int UnfavouredWaitRounds = 10;
        public const int ProgressCap = 150;
        public const int MeleeProgressPerFight = 12;
        public const int RangedProgressPerFight = 12;
        public const int RhaastSustainPercent = 15;
        public const int ShadowBurstPercent = 15;

        // Carrier-status keys shared by HeroAbilities (writer) and
        // DerivedCards (choice-card validation). Registered in
        // HeroAbilityCommon.Statuses.
        public const string MeleeProgressKey = "STATUS_AIO_HERO_KAYN_MELEE_PROGRESS";
        public const string RangedProgressKey = "STATUS_AIO_HERO_KAYN_RANGED_PROGRESS";
        public const string FavouredKey = "STATUS_AIO_HERO_KAYN_FAVOURED";
        public const string UnfavouredBaselineKey = "STATUS_AIO_HERO_KAYN_UNFAVOURED_BASELINE";
        public const string WaitRoundsKey = "STATUS_AIO_HERO_KAYN_WAIT_ROUNDS";
        public const string FavouredCardGrantedKey = "STATUS_AIO_HERO_KAYN_FAVOURED_CARD";
        public const string UnfavouredCardGrantedKey = "STATUS_AIO_HERO_KAYN_UNFAVOURED_CARD";
        public const string RhaastFormKey = "STATUS_AIO_HERO_KAYN_RHAAST";
        public const string ShadowFormKey = "STATUS_AIO_HERO_KAYN_SHADOW";

        public KaynForm Form { get; private set; }
        public int MeleeProgress { get; private set; }
        public int RangedProgress { get; private set; }
        /// <summary>Locked at combined 100; Base until then.</summary>
        public KaynForm FavouredForm { get; private set; }
        /// <summary>Unfavoured track value when favoured unlocked.</summary>
        public int UnfavouredBaselineProgress { get; private set; }
        public int RoundsSinceFavouredUnlock { get; private set; }

        public KaynForms() { }

        /// <summary>Rebuild from carrier-status layers (effectors and
        /// choice cards reconstruct state this way each event).</summary>
        public KaynForms(int meleeProgress, int rangedProgress,
            KaynForm favouredForm, int unfavouredBaselineProgress,
            int roundsSinceFavouredUnlock, KaynForm form)
        {
            MeleeProgress = ClampProgress(meleeProgress);
            RangedProgress = ClampProgress(rangedProgress);
            FavouredForm = favouredForm;
            UnfavouredBaselineProgress = ClampProgress(unfavouredBaselineProgress);
            RoundsSinceFavouredUnlock = Math.Max(0,
                Math.Min(UnfavouredWaitRounds, roundsSinceFavouredUnlock));
            Form = form;
        }

        private static int ClampProgress(int value)
        {
            return Math.Max(0, Math.Min(ProgressCap, value));
        }

        public int RawTotalProgress
        {
            get { return MeleeProgress + RangedProgress; }
        }

        public int TotalProgress
        {
            get { return Math.Min(ProgressToChoose, RawTotalProgress); }
        }

        public bool FavouredUnlocked
        {
            get { return FavouredForm != KaynForm.Base; }
        }

        public KaynForm UnfavouredForm
        {
            get
            {
                if (FavouredForm == KaynForm.Rhaast) return KaynForm.ShadowAssassin;
                if (FavouredForm == KaynForm.ShadowAssassin) return KaynForm.Rhaast;
                return KaynForm.Base;
            }
        }

        public int ProgressOf(KaynForm form)
        {
            if (form == KaynForm.Rhaast) return MeleeProgress;
            if (form == KaynForm.ShadowAssassin) return RangedProgress;
            return 0;
        }

        public bool IsUnlocked(KaynForm form)
        {
            if (form == KaynForm.Base || !FavouredUnlocked) return false;
            if (form == FavouredForm) return true;
            return ProgressOf(form) >=
                       UnfavouredBaselineProgress + UnfavouredExtraProgress
                   || RoundsSinceFavouredUnlock >= UnfavouredWaitRounds;
        }

        public bool CanChooseForm(KaynForm form)
        {
            return Form == KaynForm.Base && IsUnlocked(form);
        }

        /// <summary>Any form currently choosable (favoured card in hand).</summary>
        public bool CanChoose
        {
            get { return Form == KaynForm.Base && FavouredUnlocked; }
        }

        public void OnFight(bool againstMelee)
        {
            OnProgress(againstMelee,
                againstMelee ? MeleeProgressPerFight : RangedProgressPerFight);
        }

        /// <summary>Add progress to one track. The event that first
        /// brings combined progress to 100 locks the favoured form
        /// (higher track, ties Rhaast) and snapshots the unfavoured
        /// baseline. Progress keeps accruing after unlock so the
        /// unfavoured +50 path stays reachable; it stops once a form
        /// is chosen.</summary>
        public void OnProgress(bool againstMelee, int amount)
        {
            if (Form != KaynForm.Base || amount <= 0) return;
            if (againstMelee)
                MeleeProgress = ClampProgress(MeleeProgress + amount);
            else
                RangedProgress = ClampProgress(RangedProgress + amount);
            if (!FavouredUnlocked && RawTotalProgress >= ProgressToChoose)
            {
                FavouredForm = RangedProgress > MeleeProgress
                    ? KaynForm.ShadowAssassin
                    : KaynForm.Rhaast;
                UnfavouredBaselineProgress = ProgressOf(UnfavouredForm);
                RoundsSinceFavouredUnlock = 0;
            }
        }

        /// <summary>One phase tick waited after favoured unlock.
        /// Returns true on the tick the unfavoured form unlocks by
        /// waiting (the 10th), so callers can grant its card then.</summary>
        public bool TickRound()
        {
            if (Form != KaynForm.Base || !FavouredUnlocked) return false;
            if (IsUnlocked(UnfavouredForm)) return false;
            RoundsSinceFavouredUnlock++;
            return RoundsSinceFavouredUnlock >= UnfavouredWaitRounds;
        }

        /// <summary>Choose an unlocked form once (playing its choice
        /// card). The unfavoured form is rejected until its +50
        /// progress or 10-tick wait completes.</summary>
        public bool TryChoose(KaynForm form)
        {
            if (!CanChooseForm(form)) return false;
            Form = form;
            return true;
        }

        /// <summary>Healing-from-damage percent (Rhaast only).</summary>
        public int SustainPercent
        {
            get { return Form == KaynForm.Rhaast ? RhaastSustainPercent : 0; }
        }

        /// <summary>Opening burst bonus percent (Shadow Assassin only).</summary>
        public int BurstPercent
        {
            get { return Form == KaynForm.ShadowAssassin ? ShadowBurstPercent : 0; }
        }
    }

    /// <summary>Kayn （凯隐）, jungle assassin. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class KaynHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003023");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "kayn",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAYN_FORM_CHOICE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003024"),
                        SummaryZh = "与近战交手积累暗裔进度，与远程交手积累影流进度。总进度达100时较高一侧立即解锁并获得变身卡；另一侧需再积累50点自身进度或等待10个阶段后解锁。打出暗裔/影流卡完成变身。",
                        SummaryEn = "Melee combat builds Rhaast progress, ranged combat Shadow Assassin progress. At 100 total progress the higher side unlocks at once and grants its form card; the other side unlocks after +50 more of its own progress or waiting 10 phases. Play the Rhaast/Shadow card to transform.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAYN_REAPING_SLASH",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003025"),
                        SummaryZh = "挥镰横扫并突进，暗裔形态下按造成伤害回复生命。",
                        SummaryEn = "Sweeps his scythe and dashes; as Rhaast he heals from the damage dealt.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_KAYN_SHADOW_STEP",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003026"),
                        SummaryZh = "穿墙潜行绕后，影流形态下现身首击附带爆发增伤。",
                        SummaryEn = "Slips through terrain to flank; as the Shadow Assassin his opening strike carries burst bonus damage.",
                    },
                },
            });
        }
    }
}

using System;
using System.Collections.Generic;
using GameMain;
using GameMain.AthleteSystem;
using GameMain.ClubSystem;
using GameMain.UnitSystem;
using LogicFramework;
using UnityEngine;

namespace GodfatherAio.Blocks
{
    /// <summary>
    /// Block 4 — Team forever （组一辈子战队）.
    /// Applies per-option boosts to the five starting athletes of the player
    /// club when a game is entered:
    ///   Longage       career life +99
    ///   HeroAdaption  S adaptability for every hero class
    ///   PrimeSetLimit prime/trait-set limit raised to 3
    ///   PotentialRank S+ potential for every ability
    ///   HeroPool      hero-pool cap raised to 13
    ///
    /// Stacking safety: the original mod re-applied additive effects on every
    /// save load. Here every effect is idempotent and persisted in the save:
    ///  - prime-set limit / hero-pool cap are only topped up to their target
    ///    (delta computed from the current value, so re-entry adds 0);
    ///  - career life is only boosted while below 99 (vanilla starting values
    ///    are far below that; after +99 it stays above for effectively ever);
    ///  - adaption / potential are plain sets;
    ///  - plus an in-session guard set of athlete ids already processed.
    /// All athletes are null-guarded (e.g. during new-save creation).
    /// </summary>
    internal static class TeamForeverBlock
    {
        private const int CareerLifeBonus = 99;
        private const int PrimeSetLimitTarget = 3;
        private const int HeroPoolTarget = 13;

        private static readonly HeroRoleFlags[] Roles =
        {
            HeroRoleFlags.Top,
            HeroRoleFlags.Mid,
            HeroRoleFlags.Jug,
            HeroRoleFlags.Adc,
            HeroRoleFlags.Sup,
        };

        private static readonly HeroClassTypes[] HeroClasses =
        {
            HeroClassTypes.Assassin,
            HeroClassTypes.Magician,
            HeroClassTypes.Shooter,
            HeroClassTypes.Support,
            HeroClassTypes.Tank,
            HeroClassTypes.Warrior,
            HeroClassTypes.LightWarrior,
        };

        private static readonly AthleteAbilityFlags[] Abilities =
        {
            AthleteAbilityFlags.Aggressive,
            AthleteAbilityFlags.Defence,
            AthleteAbilityFlags.Farming,
            AthleteAbilityFlags.Reflection,
            AthleteAbilityFlags.Exercise,
        };

        // In-session once-per-athlete guard (persisted value checks above are
        // the cross-session guard).
        private static readonly HashSet<Guid> AppliedAthleteIds = new HashSet<Guid>();

        public static void OnGameEntered(Game game)
        {
            if (!AioOptions.Get(AioOptions.TeamForeverEnabled))
            {
                return;
            }
            try
            {
                Club club = game?.ClubPlayer;
                if (club == null)
                {
                    return;
                }

                foreach (HeroRoleFlags role in Roles)
                {
                    Athlete athlete = null;
                    try
                    {
                        athlete = club.GetAthlete(role);
                    }
                    catch (Exception)
                    {
                        // Roster may not exist yet during new-save creation.
                    }
                    if (athlete == null)
                    {
                        continue;
                    }
                    ApplyToAthlete(athlete);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][TeamForever] Failed: " + ex.Message);
            }
        }

        private static void ApplyToAthlete(Athlete athlete)
        {
            try
            {
                if (athlete.Id != Guid.Empty && AppliedAthleteIds.Contains(athlete.Id))
                {
                    return;
                }

                LogicEntity_Athlete entity = athlete.Entity;
                if (entity == null || athlete.C_Data == null)
                {
                    return;
                }

                if (AioOptions.Get(AioOptions.TeamForeverLongage))
                {
                    if (athlete.C_Data.GetCareerLife() < CareerLifeBonus)
                    {
                        entity.GetBehaviour_DoAddCareerLife(
                            CareerLifeBonus, CareerLifeChangeReason.None);
                    }
                }

                if (AioOptions.Get(AioOptions.TeamForeverHeroAdaption))
                {
                    foreach (HeroClassTypes heroClass in HeroClasses)
                    {
                        entity.GetBehaviour_DoSetHeroAdaption(heroClass, HeroClassAdaption.S);
                    }
                }

                if (AioOptions.Get(AioOptions.TeamForeverPrimeSetLimit) && athlete.C_Traits != null)
                {
                    int delta = PrimeSetLimitTarget - athlete.C_Traits.PrimeSetLimit;
                    if (delta > 0)
                    {
                        entity.GetBehaviour_DoAddPrimeSetLimit(delta);
                    }
                }

                if (AioOptions.Get(AioOptions.TeamForeverPotentialRank))
                {
                    foreach (AthleteAbilityFlags ability in Abilities)
                    {
                        entity.GetBehaviour_DoSetAbilityPotentialRank(
                            ability, AbilityPotentialRank.S_Plus);
                    }
                }

                if (AioOptions.Get(AioOptions.TeamForeverHeroPool))
                {
                    int delta = HeroPoolTarget - athlete.C_Data.GetHeroPoolMax();
                    if (delta > 0)
                    {
                        entity.GetBehaviour_DoAddHeroPoolCount(delta);
                    }
                }

                if (athlete.Id != Guid.Empty)
                {
                    AppliedAthleteIds.Add(athlete.Id);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GodfatherAIO][TeamForever] Athlete apply failed: " + ex.Message);
            }
        }
    }
}

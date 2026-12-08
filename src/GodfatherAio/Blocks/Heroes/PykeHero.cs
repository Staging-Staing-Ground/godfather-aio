using System;
using Utility.SettingSystem;

namespace GodfatherAio.Blocks.Heroes
{
    /// <summary>
    /// Pyke execute model (pure logic). His execute line is a target
    /// HP-percent threshold raised by penetration; a successful execute
    /// chains (the ultimate re-arms) and shares the spoils. Hook/stun
    /// are engage tools modelled as a simple ready/cooldown state.
    /// Numbers are designed defaults for user veto; battle hooks that
    /// would call this model are not confirmed yet.
    /// </summary>
    internal sealed class PykeExecute
    {
        public const int BaseThresholdPercent = 15;
        public const int MaxThresholdPercent = 35;
        public const int HookCooldownRounds = 3;

        public int ChainExecutes { get; private set; }
        public int HookCooldownLeft { get; private set; }
        public bool HookReady { get { return HookCooldownLeft <= 0; } }

        /// <summary>Execute threshold as target HP percent: base 15%,
        /// +1% per 2 penetration, capped at 35% (designed defaults).</summary>
        public static int ThresholdPercent(int penetration)
        {
            if (penetration < 0) penetration = 0;
            int value = BaseThresholdPercent + penetration / 2;
            return Math.Min(MaxThresholdPercent, value);
        }

        public static bool CanExecute(int targetHpPercent, int penetration)
        {
            return targetHpPercent > 0 &&
                   targetHpPercent <= ThresholdPercent(penetration);
        }

        /// <summary>Record an execute: chains the ultimate and returns
        /// the new chain length (spoils share count).</summary>
        public int OnExecute()
        {
            ChainExecutes++;
            return ChainExecutes;
        }

        public void OnChainEnd() { ChainExecutes = 0; }

        public bool TryHook()
        {
            if (!HookReady) return false;
            HookCooldownLeft = HookCooldownRounds;
            return true;
        }

        public void TickRound()
        {
            if (HookCooldownLeft > 0) HookCooldownLeft--;
        }
    }

    /// <summary>Pyke （派克）, support assassin. Fieldable via
    /// HeroBuilder; cards/mastery are template placeholders.</summary>
    internal static class PykeHero
    {
        public static readonly Guid HeroId =
            Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003007");

        public static bool Register(SettingObjectLoadedContext context)
        {
            return HeroBuilder.Register(context, new HeroBuildSpec
            {
                Slug = "pyke",
                UnitId = HeroId,
                Abilities = new[]
                {
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_PYKE_EXECUTE_LINE",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003008"),
                        SummaryZh = "穿甲抬高斩杀线：目标生命低于斩杀线时可被处决，处决后可连续释放。",
                        SummaryEn = "Penetration raises the execute line; targets below it can be executed, and executes chain.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_PYKE_HOOK",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003009"),
                        SummaryZh = "出钩把后排敌人拖入险境，随后追击眩晕。",
                        SummaryEn = "Hooks a backline enemy into danger, then chases with a stun.",
                    },
                    new HeroAbilityDef
                    {
                        Key = "AIO_ABILITY_PYKE_DEATH_FROM_BELOW",
                        Id = Guid.Parse("a10a0003-7c3d-4e21-9b5a-000000003010"),
                        SummaryZh = "跃起处决斩杀线以下的敌人，并与队友分享战利品；成功处决可再次释放。",
                        SummaryEn = "Leaps to execute enemies below the line and shares the spoils; a successful execute can be cast again.",
                    },
                },
            });
        }
    }
}

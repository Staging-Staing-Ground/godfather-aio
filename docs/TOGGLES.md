# Godfather AIO — Toggle Reference

Every option registered by the mod, its default, and when a change takes
effect. Source of truth: `src/GodfatherAio/AioOptions.cs`,
`Blocks/Heroes/HeroesOptions.cs`, `Blocks/MatchAI/MatchAiOptions.cs`,
`Blocks/Traits/TraitsOptions.cs`, `Blocks/Compat/CompatBlock.cs`
(proof patch), `Blocks/Compat/HeroHooks/HeroHooks.cs`. Labels below are
the in-game Chinese/English strings from
`Localization/{Chinese,English}/ModOptions.json` (107 keys per language,
ZH/EN parity verified: 92 options + 15 group labels).

**Defaults: every boolean defaults ON** (including Rival Fans and
Anti-AI), per the AIO decision — **except**
`Content.MatchAI.AgentSwapExperiment`, which defaults **OFF** (Phase 7B
experiment; see MatchAI section). If options were never registered
(unexpected hook order), code falls back to ON / slider defaults.

**General rule:** toggle changes only need to take effect on a **new
run/save** (restart + new save is the safe assumption for anything that
registers content). Exceptions that apply sooner are marked per group:
medals next battle, Live density/opacity/volumes live (~1 s), other Live
toggles next battle, portraits next launch (packaging-time).

There is **no per-item equipment toggle** (per-system only), **no
HeroCards toggle** (cards/mastery follow their hero's toggle), and **no
runtime portraits toggle** (packaging-time, see end).

## MedalLimit — 勋章无限配置 / Unlimited Medal Config

Applies: **next battle entered** (read on battle entry).

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `MedalLimit.Enabled` | ON | 启用勋章无限配置 / Enable unlimited medal config | Master switch for the block |
| `MedalLimit.UnlimitedSlots` | ON | 勋章配置栏无上限（已拥有勋章数 + 3） / Unlimited medal slots (owned medals + 3) | Slot cap = owned configurable medals + 3. Raised cap may persist in the save |
| `MedalLimit.AutoEquipAll` | ON | 进入比赛时自动配置全部已拥有勋章 / Auto-configure all owned medals on battle entry | Auto-configures owned non-fixed, non-hidden medals each match; manual deselection holds for that match |

## HellCustomTeam — 地狱难度自建队伍 / Hell Difficulty Custom Team

Applies: **new run** (preset mutated at setting-load).

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `HellCustomTeam.Enabled` | ON | 地狱难度可以自建队伍 / Allow custom team creation on Hell difficulty | Flips `GameCustom.ClubCreate` to `true` in the builtin Hell preset; other Hell values untouched. Achievement impact untested |

## TeamForever — 组一辈子战队 / Team Forever

Applies: **on game entered**; designed idempotent/once-per-save, so
leaving it ON across reloads does not stack. Turning a sub-toggle off
later does not undo effects already written into a save — use a new save
to test OFF states.

| Key | Default | Label (ZH / EN) | Effect (five starters) |
|---|---|---|---|
| `TeamForever.Enabled` | ON | 启用组一辈子战队 / Enable Team Forever | Master switch |
| `TeamForever.Longage` | ON | 五个位置选手职业寿命增加99 / Career lifespan +99 | Career life +99 (only boosted while below 99) |
| `TeamForever.HeroAdaption` | ON | 五个位置选手全英雄适配性S / S adaptability to all heroes | S adaptability, all hero classes |
| `TeamForever.PrimeSetLimit` | ON | 五个位置选手特性组上限3 / Prime/trait-set limit 3 | Prime-set limit topped up to 3 |
| `TeamForever.PotentialRank` | ON | 五个位置选手能力成长性S+ / S+ ability-growth potential | S+ potential, all abilities |
| `TeamForever.HeroPool` | ON | 五个位置选手英雄池上限13 / Hero-pool cap 13 | Hero-pool cap topped up to 13 |

## AntiAiCheat — 反作弊（针对AI） / Anti-Cheat vs AI

Applies: **new run** (trait registered at setting-load; OFF = trait not
registered at all).

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `AntiAiCheat.Enabled` | ON | 启用特性：窝要验牌 / Enable trait: Show Your Cards | Player-only trait, all roles. AI card confirmed without recorded acquisition → +1 tactical point and add 智库 (`SC10015`) to hand |

## Equipment — 装备（合并LoL装备） / Equipment (Merged LoL Items)

Applies: **new run** (items/statuses/cards registered at setting-load;
pool injection and AI weights decided then). Per-system toggles gate
their subsystem's effects; items themselves remain in the pool.

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `Equipment.Enabled` | ON | 启用合并装备 / Enable merged equipment | Master switch: no items registered when OFF |
| `Equipment.AddImmediately` | ON | 立即加入装备池 / Add to equipment pool immediately | Append implemented items to the default equipment pool (deduped) |
| `Equipment.AllowAIUse` | ON | 允许AI使用 / Allow AI use | OFF zeroes AI equip weights |
| `Equipment.GrievousWounds` | ON | 重伤系统 / Grievous wounds system | Unified grievous-wounds status (−50% cure) |
| `Equipment.Penetration` | ON | 护甲穿透系统 / Penetration system | Percentage/flat penetration helpers |
| `Equipment.Execute` | ON | 处决系统 / Execute system | Execute thresholds (e.g. Collector 5%) |
| `Equipment.Revive` | ON | 复活系统 / Revive system | Revive stacks (Guardian Angel, last-slot rule) |
| `Equipment.Mana` | ON | 法力系统 / Mana system | Mana charge, cost reduction, transform tracking |
| `Equipment.AbilityHaste` | ON | 技能急速系统 / Ability haste system | Haste charge → extra skill-card draw |
| `Equipment.MoveSpeed` | ON | 移速充能系统 / Move-speed charge system | Move-speed charge → free roam card |
| `Equipment.Stacking` | ON | 叠层系统 / Stacking system | Stacking items (Mejai's, Rod of Ages, Jak'Sho, …) |
| `Equipment.SupportActive` | ON | 辅助主动系统 / Support active system | Derived active cards (support actives + Phase 4B actives), granted every 4 phase starts |

## LiveReactions — 现场弹幕 / Live Reactions

Applies: **density/opacity/volumes live** (refreshed ~1×/s in battle);
**all other Live toggles next battle** (settings read on battle entry).
Missing FX/audio/music assets (core/lite packages) make only that cue
inert, regardless of toggles.

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `LiveReactions.Enabled` | ON | 启用现场弹幕 / Enable Live Reactions | Master switch |
| `LiveReactions.Danmaku` | ON | 比赛弹幕 / Match danmaku | Scrolling danmaku overlay (click-through, top ~52%) |
| `LiveReactions.RivalFans` | ON | 对立粉丝（红蓝互怼） / Rival fans (red/blue banter) | Rival-fan momentum, chant/reply. ON by default here, unlike the original |
| `LiveReactions.Headlines` | ON | 重点弹幕置顶 / Pinned highlights | Headline pins / highlight rails (max 2 per side) |
| `LiveReactions.PostmatchChat` | ON | 赛后弹幕 / Post-match chat | Post-match panel with topic threads/reactions |
| `LiveReactions.Density` | **4** (range 2–8) | 弹幕密度（2/4/8） / Danmaku density (2/4/8) | Slider; snapped to 2/4/8 |
| `LiveReactions.OpacityPercent` | **100** (range 20–100) | 弹幕不透明度（%） / Danmaku opacity (%) | Slider, percent |

### LiveReactionsContent — 现场弹幕·解说 / Live Reactions · Commentary

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `LiveReactions.Commentary` | ON | 评论员/观众评价 / Commentator/audience evaluation | Commentary section of post-match panel |
| `LiveReactions.Interviews` | ON | 赛后采访与MVP锐评 / Interviews & MVP comments | Interview Q/A + MVP comment |

### LiveReactionsEffects — 现场弹幕·特效音效 / Live Reactions · FX & Audio

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `LiveReactions.EventEffects` | ON | 事件特效 / Event effects | Event FX clips (first blood/tower/dragon/…) |
| `LiveReactions.KillFx` | ON | 击杀演出 / Kill FX | Multikill/celebration FX |
| `LiveReactions.BountyAura` | ON | 赏金光焰 / Bounty aura | Aura for bounty ≥ 200 (side rails) |
| `LiveReactions.CrowdAudio` | ON | 观众声浪 / Crowd audio | Crowd cues + murmur loop (WAV) |
| `LiveReactions.MatchMusic` | ON | 比赛音乐 / Match music | 4-phase music BP/Player/Enemy/Inner (original OGG via single allowlisted `file://` UnityWebRequest, WAV fallback if present; Enemy phase from `BattleTeam.IsOperating` signal since Phase 7D; additive over native BGM) |
| `LiveReactions.CrowdVolumePercent` | **100** (range 0–100) | 观众音量（%） / Crowd volume (%) | Slider, percent |
| `LiveReactions.MusicVolumePercent` | **100** (range 0–100) | 音乐音量（%） / Music volume (%) | Slider, percent |

## Content.Heroes — 英雄（合并内容） / Heroes (merged content)

Applies: **new run / restart** (registration + draft-pool exclusion).
Disabled heroes leave draft pools; saved mastery is untouched. A hero
only enters pools if enabled **and** implemented **and** successfully
registered. Phase 6 packages contain all 18 heroes, including
`shuangjin`/`essa`.

| Key | Default | Hero |
|---|---|---|
| `Content.Heroes.Enabled` | ON | Master switch （启用合并英雄 / Enable merged heroes) |
| `Content.Heroes.shuangjin` | ON | 霜烬 Shuangjin |
| `Content.Heroes.essa` | ON | 厄萨 Essa |
| `Content.Heroes.aphelios` | ON | 厄斐琉斯 Aphelios |
| `Content.Heroes.yone` | ON | 永恩 Yone |
| `Content.Heroes.ahri` | ON | 阿狸 Ahri |
| `Content.Heroes.pyke` | ON | 派克 Pyke |
| `Content.Heroes.kindred` | ON | 千珏 Kindred |
| `Content.Heroes.jhin` | ON | 烬 Jhin |
| `Content.Heroes.camille` | ON | 卡蜜尔 Camille |
| `Content.Heroes.kayn` | ON | 凯隐 Kayn |
| `Content.Heroes.thresh` | ON | 锤石 Thresh |
| `Content.Heroes.zed` | ON | 劫 Zed |
| `Content.Heroes.evelynn` | ON | 伊芙琳 Evelynn |
| `Content.Heroes.anivia` | ON | 艾尼维亚 Anivia |
| `Content.Heroes.qiyana` | ON | 奇亚娜 Qiyana |
| `Content.Heroes.viego` | ON | 佛耶戈 Viego |
| `Content.Heroes.kaisa` | ON | 卡莎 Kai'Sa |
| `Content.Heroes.janna` | ON | 迦娜 Janna |

Hero Q/W/E/R cards and M3/M5/M7 mastery (16 packaged heroes) follow the
hero toggle — no separate switch.

## Content.RoleTraits — 五路特性 / Role Traits

Applies: **new run**. Effective state also requires the
`Content.TraitsEffectors.*` layer below (both must be ON).

| Key | Default | Label (ZH / EN) |
|---|---|---|
| `Content.RoleTraits.Enabled` | ON | 启用五路特性 / Enable role traits |
| `Content.RoleTraits.top` | ON | 启用上单特性 / Enable Top traits |
| `Content.RoleTraits.jug` | ON | 启用打野特性 / Enable Jungle traits |
| `Content.RoleTraits.mid` | ON | 启用中单特性 / Enable Mid traits |
| `Content.RoleTraits.adc` | ON | 启用ADC特性 / Enable ADC traits |
| `Content.RoleTraits.sup` | ON | 启用辅助特性 / Enable Support traits |

Each role has 6 traits (3 combat + 3 development, 4-level shape) = 30.
OFF for a role keeps its traits inert (`canLearn=false`) so they cannot
dilute drafts.

## Content.CareerPersonalities — 生涯性格 / Career Personalities

Applies: **new run**. Also gated by `Content.TraitsEffectors.Personalities`.

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `Content.CareerPersonalities.Enabled` | ON | 启用生涯性格 / Enable career personalities | ON registers all 10 personalities (SR rarity); OFF registers none — registration gating is the pool exclusion. Lifetime record totals persist in the game either way |

## Content.Objectives — 野区目标 / Objectives

Applies: **new run**. Also gated by `Content.TraitsEffectors.Objectives`
(and `ReconLamp` for the lamp).

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `Content.Objectives.Enabled` | ON | 启用野区目标 / Enable objectives | Master switch |
| `Content.Objectives.Baron` | ON | 男爵与男爵之力 / Baron and Baron Power | Baron Power team buff, 15 map rounds |
| `Content.Objectives.DragonSouls` | ON | 龙魂 / Dragon Souls | 6 dragon souls, seeded per match, unlock after 2 dragon wins |

## Content.TraitsEffectors — 特性与目标效果 / Trait & Objective Effects

Applies: **new run**. This is the effector layer under the three
`Content.*` groups above: effective = Heroes-layer toggle **AND**
effector toggle. Turning either layer off disables the content.

| Key | Default | Label (ZH / EN) | Effect |
|---|---|---|---|
| `Content.TraitsEffectors.Enabled` | ON | 启用特性/性格/目标效果 / Enable trait/personality/objective effects | Master switch for the effector layer |
| `Content.TraitsEffectors.RoleTraits` | ON | 五路特性效果与可学习 / Role trait effects & learnability | Wires trait missions + `canLearn` |
| `Content.TraitsEffectors.Personalities` | ON | 生涯性格结算与注册 / Personality settlement & registration | Registration + match-start settlement from lifetime counters |
| `Content.TraitsEffectors.Objectives` | ON | 野区目标效果（男爵/龙魂） / Objective effects (Baron/dragon souls) | Baron/soul/recon battle hooks |
| `Content.TraitsEffectors.ReconLamp` | ON | 破魅明灯（伊芙琳对策） / Recon lamp (Evelynn counterplay) | Lamp card (cost 1) to opposing team every 15 rounds while Evelynn is in match; reveal 8 rounds |
| `Content.TraitsEffectors.Trace` | ON | 效果日志 / Effect trace log | Diagnostic `[GodfatherAIO][Traits]` log lines |

## Content.MatchAI — 比赛AI / Match AI

Applies: **new run** (draft profile retune at setting-load; Harmony
patches applied at mod init). Phase 9 (Li approved Harmony
2026-12-10): draft/item/card/map choice substitution is now applied
via Harmony prefixes/postfixes registered in `CompatBlock`
(`Blocks/Compat/PATCHES.md` #2-6), gated by these toggles plus the
`Content.Compat.Enabled` master switch; every patch body is fail-soft
to vanilla. The Phase 7B agent-swap experiment remains default OFF,
observe-only, and is no longer needed for substitution.

| Key | Default | Label (ZH / EN) |
|---|---|---|
| `Content.MatchAI.Enabled` | ON | 启用比赛AI / Enable Match AI |
| `Content.MatchAI.Draft` | ON | AI选人（BP） / AI draft (ban/pick) |
| `Content.MatchAI.Items` | ON | AI配装 / AI itemisation |
| `Content.MatchAI.Cards` | ON | AI出牌 / AI card play |
| `Content.MatchAI.Map` | ON | AI地图决策 / AI map decisions |
| `Content.MatchAI.Trace` | ON | AI决策日志 / AI decision trace log |
| `Content.MatchAI.AgentSwapExperiment` | **OFF** | 实验：AI代理替换（默认关，仅观察日志） / Experiment: AI agent swap (default OFF, observe-only log) |

## Content.Compat — 兼容修复 / Compatibility Fixes

Applies: **new run**. Deliberately a **separate tree** from MatchAI:
turning Match AI off must never turn compatibility fixes off.

| Key | Default | Label (ZH / EN) | State |
|---|---|---|---|
| `Content.Compat.Enabled` | ON | 启用兼容修复 / Enable compatibility fixes | Master switch |
| `Content.Compat.DamageClassification` | ON | 伤害分类与暴击例外 / Damage classification & crit exceptions | Implemented as data (damage classification used by equipment procs) |
| `Content.Compat.DraftPoolFilter` | ON | 禁用英雄池过滤 / Disabled-hero pool filter | Still `NeedsCompatHook` — no patch yet; pool exclusion currently via `heroKeys` |
| `Content.Compat.CardCostPipeline` | ON | 卡牌费用管线 / Card-cost pipeline | Composition gate; exact pipeline is the HeroHooks card-cost patch below |
| `Content.Compat.ProofPatchLogging` | ON | Harmony 验证补丁日志 / Harmony proof-patch logging | Logging-only postfix on `AgentAI.Co_Action`; validates Harmony loads/patches/fires |
| `Content.Compat.HeroHooks.Enabled` | ON | 启用英雄精确钩子（Harmony） / Enable exact hero hooks (Harmony) | Master switch for the five hero-hook groups below |
| `Content.Compat.HeroHooks.CardCost` | ON | 英雄钩子：卡牌费用管线 / Hero hooks: card-cost pipeline | `BattleCard.GetCost` postfix |
| `Content.Compat.HeroHooks.Damage` | ON | 英雄钩子：伤害下限/金身 / Hero hooks: damage floor / stasis | `SetHpTakeDamage` prefixes (Zhonya stasis, Kindred floor) |
| `Content.Compat.HeroHooks.Geometry` | ON | 英雄钩子：位移观察 / Hero hooks: movement observer | `SetCoord` prefix/postfix observer |
| `Content.Compat.HeroHooks.Exclusive` | ON | 英雄钩子：专属装备归属 / Hero hooks: exclusive owner enforcement | `Co_EnableEquipment` prefix |
| `Content.Compat.HeroHooks.ActiveCast` | ON | 英雄钩子：主动释放观察 / Hero hooks: active-cast observer | `SetUsingCost` postfix observer seam (experimental) |

## Portraits — 立绘 (no runtime toggle)

The 19-set portrait pack has **no in-game option**: the game scans
portrait folders, so inclusion is packaging/install-time, default all 19
included (full package only; core/lite omit `Portrait/` entirely).

- Whole block off: rename installed `Portrait` → `Portrait.disabled`,
  relaunch.
- Per-set off: prefix its line with `-` in `tools/portraits-list.txt`
  (e.g. `-Athlete_F/TamakiSummer`), re-run
  `python3 tools/package_portraits.py`, reinstall.
- Applies next launch / new run. Removing a portrait an existing save
  references is out of scope (new-save-only target).

See `docs/portraits.md` for layout/validation details.

## Counts

- 88 boolean toggles: 87 default ON, 1 default OFF
  (`Content.MatchAI.AgentSwapExperiment`); 4 range sliders
  (Density 4, Opacity 100, CrowdVolume 100, MusicVolume 100).
- 15 option groups. No other options are registered anywhere in `src/`
  (verified by grepping `AddBoolOption`/`AddRangeOption`).

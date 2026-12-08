# Equipment — Phase 4B Hero-only items
All 62 Hero-only pool items are implemented (`Implemented=true`), joining the 31 LoL-Equipment entries for 93/93. Original Hero Battleground mechanics/numbers for these items are largely undocumented in the permitted clean-room sources, so **every number below is a designed default for Li to veto/tune**, not claimed parity. Item identities follow the merged registry; wording is original (ZH first, EN second).
## Damage classification (new shared system)
Exact event layouts confirmed from the game assembly (`Assembly-CSharp.dll`, ILSpy on game assemblies only):
- Battle deal/take damage: `[other, physical, magical, isAttack, isCrit, isIndirect]`
- Fight attack deal/take: same plus `[lostHp]`
- Fight generic deal/take: `[value, other, isCrit, isIndirect]` — no attack/ability flag, no physical/magical split.
Consequences: attack-only procs use battle + fight-attack events; magical-only procs fire only on classified magical damage (battle, or fight-attack magical component); non-attack ("ability") procs treat fight generic damage as non-attack — a documented approximation. Indirect (item-effect) damage never retriggers item procs, and a re-entry guard prevents recursion.
## Shared systems added
- Generic statuses: Slow, Tailwind, Battle Fury (+5 Attack/layer), Ironhide (+5 Armor/layer), Resistance Surge (+5/+5 per layer), Vulnerable (+5% damage taken/layer, assumed fractional combiner), Regeneration, Physical/Magical Adaptation, Marked (-5 fight speed, +10% vulnerability).
- Per-item stack-counter and cooldown statuses for all 62 items (layer = stacks; cooldown lifetime in turns, assumed).
- Ally/enemy hero queries, lowest-HP ally/enemy, highest-Attack enemy, dispel (cleanse negative / strip positive; source-value semantics unverified).
- Nine derived active cards (Galeforce, Everfrost, Zhonya's, Prowler's, Mikael's, Gargoyle, Stridebreaker, Hextech Sweeper, Deathfire), granted every 4 phase starts under the existing SupportActive toggle (no new options were added). Zhonya's "stasis" is approximated as cleanse + large shield + armor — true invulnerability was not confidently expressible.
## Icons
`reference-mods/3798453402/Texture/` (52 files) contains only hero/avatar/ability art — no matching ordinary item icons for the 62 items. Icon paths remain placeholders `Texture/items/<slug>.png` (files absent) and derived-card covers `Texture/cards/<slug>.png` (absent). No unrelated hero art was substituted.
## Designed stats by archetype
| Archetype | Category | Defence | Support | Attack | HP | Armor | Crit | CritDmg | Presence | Price |
|---|---|---|---|---|---|---|---|---|---|---|
| bruiser | 1 | False | False | 45 | 250 | 5 | 0 | 0 | 10 | 1800 |
| crit | 1 | False | False | 40 | 100 | 0 | 0.2 | 0.15 | 10 | 1800 |
| assassin | 1 | False | False | 60 | 80 | 0 | 0.1 | 0.1 | 10 | 1800 |
| mage | 2 | False | False | 50 | 150 | 0 | 0 | 0 | 10 | 1800 |
| tank | 0 | True | False | 0 | 500 | 20 | 0 | 0 | 10 | 1800 |
| support | 0 | False | True | 15 | 300 | 5 | 0 | 0 | 30 | 1600 |
| hybrid | 1 | False | False | 40 | 200 | 5 | 0.1 | 0 | 10 | 1800 |

Category: 0 General, 1 Physical, 2 Magical.
## Items (designed effects)
| Item | Archetype | Systems | Effect (EN; ZH in localization) |
|---|---|---|---|
| 死亡之舞 / Death's Dance (`deaths_dance`) | bruiser | lifesteal,shield | Taking non-indirect damage grants a shield equal to 20% of it; kills restore 15% max HP. |
| 三相之力 / Trinity Force (`trinity_force`) | bruiser | on-hit,haste | Gain 2 ability-haste charge each phase; every 3rd attack deals bonus physical damage equal to 75% Attack. |
| 星蚀 / Eclipse (`eclipse`) | assassin | proc,shield | On damage, if ready, deal bonus damage equal to 6% of the target's max HP and gain a shield of 80 + 10% max HP (3-turn cooldown). |
| 渴血战斧 / Goredrinker (`goredrinker`) | bruiser | aoe,heal | Each phase, if enemies are near, damage enemies within 2 cells for 60 + 30% Attack and heal per enemy hit (max 3, 3-turn cooldown). |
| 朔极之矛 / Spear of Shojin (`spear_of_shojin`) | bruiser | haste,heal | Gain 3 ability-haste charge each phase; non-attack damage heals you for 8% of it. |
| 狂风之力 / Galeforce (`galeforce`) | crit | active,crit | Critical hits deal 40 bonus damage; gain a Galeforce Dash card every 4 phases. |
| 海妖杀手 / Kraken Slayer (`kraken_slayer`) | crit | on-hit | Every 3rd attack deals bonus damage of 80 + 4% of the target's max HP. |
| 不朽盾弓 / Immortal Shieldbow (`immortal_shieldbow`) | crit | lifeline,lifesteal | Attack damage heals for 10%; dropping to 30% HP or below grants a shield of 25% max HP (8-turn cooldown). |
| 黑火炬 / Blackfire Torch (`blackfire_torch`) | mage | burn,vulnerability | Magic damage burns the target for 3 turns and makes it vulnerable (+5% per stack, max 5). |
| 影焰 / Shadowflame (`shadowflame`) | mage | proc | Magic damage against shielded targets or targets below 40% HP deals 15% bonus magic damage. |
| 中娅沙漏 / Zhonya's Hourglass (`zhonyas_hourglass`) | mage | active,dispel,shield | Grants +10 physical and magic damage resistance; gain a Stasis card every 4 phases. |
| 爆裂宝珠 / Explosive Orb (`explosive_orb`) | mage | aoe,proc | Magic damage explodes to other enemy heroes near the target for 50% of the damage (2-turn cooldown). |
| 永霜 / Everfrost (`everfrost`) | mage | active,slow,haste | Gain 2 mana and 2 ability-haste charge each phase; gain an Everfrost card every 4 phases. |
| 德拉克萨的暮刃 / Duskblade of Draktharr (`duskblade_of_draktharr`) | assassin | proc,slow | When ready, attacks deal bonus damage of 100 + 50% Attack and slow the target; kills reset the cooldown (4 turns). |
| 暗行者之爪 / Prowler's Claw (`prowlers_claw`) | assassin | active,slow | Gain a Prowler Strike card every 4 phases. |
| 电震漩涡刃 / Electroshock Vortex Blade (`electroshock_vortex_blade`) | assassin | chain,proc | When ready, attacks arc to other enemy heroes near the target for 40% of the damage as magic damage (3-turn cooldown). |
| 恶毒余烬斧 / Malefic Ember Axe (`malefic_ember_axe`) | bruiser | burn,armor-shred | Damage burns the target and shreds armor (-10 per stack, max 6). |
| 弑君 / Regicide (`regicide`) | assassin | proc,gold | Deal 12% bonus damage to targets with Attack at least yours; kills grant 50 bonus gold. |
| 石像鬼石板甲 / Gargoyle Stoneplate (`gargoyle_stoneplate`) | tank | active,shield,resistance | Grants +10 physical and magic damage resistance; gain a Gargoyle Bulwark card every 4 phases. |
| 熔火之盾 / Molten Shield (`molten_shield`) | tank | reflect,shield | Gain 60 shield each phase; attackers take magic damage of 30 + 3% of your max HP. |
| 星夜斗篷 / Starry Night Cloak (`starry_night_cloak`) | support | aura,shield,haste | Healing and shielding +10%; each phase shield allied heroes within 2 cells for 50 and gain 2 ability-haste charge. |
| 月石再生器 / Moonstone Renewer (`moonstone_renewer`) | support | chain-heal | Healing or shielding an ally also heals the lowest-HP ally for 60 (2-turn cooldown). |
| 炽热香炉 / Ardent Censer (`ardent_censer`) | support | buff,haste | Gain 2 ability-haste charge each phase; healing or shielding an ally raises their Attack (+5 per stack, max 5, 3 turns). |
| 米凯尔的祝福 / Mikael's Crucible (`mikaels_crucible`) | support | active,dispel,heal | Healing and shielding +15%; each phase heal the lowest-HP ally for 40; gain a Mikael's Cleanse card every 4 phases. |
| 海力亚的回响 / Echoes of Helia (`echoes_of_helia`) | support | stacking,heal | Damage grants Echo stacks (max 5); healing or shielding an ally consumes them for +20 healing and 20 magic damage to the nearest enemy hero per stack. |
| 帝国指令 / Imperial Mandate (`imperial_mandate`) | support | slow,vulnerability | Damage slows the target and makes it vulnerable (+5% per stack, max 5); deal 10% bonus damage to vulnerable targets. |
| 鬼索的狂暴之刃 / Guinsoo's Rageblade (`guinsoos_rageblade`) | hybrid | on-hit,stacking | Attacks grant Attack stacks (+5 each, max 5); every 3rd attack deals bonus magic damage of 60 + 30% Attack. |
| 激励吊坠 / Innervating Locket (`innervating_locket`) | support | mana,haste,heal | Gain 2 mana charge each phase; healing or shielding an ally grants you both 2 ability-haste charge and heals you for 30 (2-turn cooldown). |
| 血红赠礼 / Sanguine Gift (`sanguine_gift`) | bruiser | lifesteal,stacking | Damage heals for 15%; kills grant Attack stacks (+5 each, max 10). |
| 残酷 / Cruelty (`cruelty`) | assassin | execute | Deal 15% bonus damage to targets below 40% HP; your damage executes units below 8% HP (item-effect damage excluded). |
| 食肉之斧 / Carnivorous Axe (`carnivorous_axe`) | bruiser | stacking,lifesteal | Damage heals for 8%; kills and assists grant growth stacks, each +3 Attack and +15 max HP (max 10). |
| 海克斯弹弓 / Hextech Boltsling (`hextech_boltsling`) | crit | chain,slow,move-speed | Every 4th attack arcs to other enemy heroes near the target, slows the main target, and grants 5 move-speed charge. |
| 破碎王后之冕 / Crown of the Shattered Queen (`crown_of_the_shattered_queen`) | mage | shield,buff | Each phase, if you have no shield, gain 150 shield; while shielded, +30 Attack. |
| 暗夜收割者 / Night Harvester (`night_harvester`) | mage | proc,heal,move-speed | On damage, if ready, deal bonus magic damage of 90 + 40% Attack, heal 50, and gain 5 move-speed charge (4-turn cooldown). |
| 峡谷制造者 / Riftmaker (`riftmaker`) | mage | stacking,lifesteal | Gain a Rift stack each phase (max 5), each +4 Attack; damage heals for 2% per stack. |
| 挺进破坏者 / Stridebreaker (`stridebreaker`) | bruiser | active,slow,move-speed | Gain 1 move-speed charge each phase; gain a Stridebreaker Sweep card every 4 phases. |
| 破舰者 / Sundered Sky (`sundered_sky`) | bruiser | proc,heal | When ready, attacks deal bonus damage equal to 80% Attack and heal for 10% of missing HP (4-turn cooldown). |
| 无终恨意 / Unending Despair (`unending_despair`) | tank | drain,aoe | Each phase drain enemy heroes within 2 cells for 3% of their max HP as magic damage, healing for 50% of the total. |
| 斯特拉克的挑战护手 / Sterak's Gage (`steraks_gage`) | bruiser | lifeline,dispel,buff | Dropping to 35% HP or below grants a shield of 25% max HP, cleanses negative statuses, and grants Attack stacks (8-turn cooldown). |
| 深红绽放 / Cryptbloom (`cryptbloom`) | mage | kill,heal,haste | Gain 2 ability-haste charge each phase; kills heal all allied heroes for 100. |
| 亵渎九头蛇 / Profane Hydra (`profane_hydra`) | assassin | splash,execute | Attacks splash to other enemy heroes near the target for 40% of the damage as physical damage; your damage executes units below 5% HP. |
| 厌恨锁链 / Anathema's Chains (`anathemas_chains`) | tank | mark,slow,vulnerability | Each phase mark the highest-Attack enemy hero, slowing it and making it 10% vulnerable for 2 turns; grants +10 physical and magic resistance. |
| 范达姆的掠夺者 / Lord Van Damm's Pillager (`lord_van_damms_pillager`) | crit | penetration,crit,gold | Attacks ignore 25% armor; critical hits grant 10 bonus gold. |
| 奥丁面纱 / Odyn's Veil (`odyns_veil`) | tank | resistance,reflect,shield | Grants +20 magic resistance; taking magic damage grants a shield equal to 25% of it; gain 50 shield each phase. |
| 海克斯清扫者 / Hextech Sweeper (`hextech_sweeper`) | support | active,dispel,slow,haste | Gain 2 ability-haste charge each phase and slow enemy heroes within 2 cells; gain a Hextech Sweep card every 4 phases. |
| 毁灭仪式 / Rite of Ruin (`rite_of_ruin`) | mage | stacking,aoe,vulnerability | Damage grants Rite stacks; at 5 stacks consume them to deal magic damage of 120 + 50% Attack to the target and nearby enemy heroes and make them vulnerable. |
| 恶魔之拥 / Demonic Embrace (`demonic_embrace`) | mage | burn,conversion | 2% of max HP is converted to Attack; damage burns the target for 3 turns. |
| 血法师头盔 / Hemomancer's Helm (`hemomancers_helm`) | mage | lifesteal,heal | Healing +15%; damage heals for 12%. |
| 天界承诺 / Empyrean Promise (`empyrean_promise`) | support | shield,heal | Each phase shield the lowest-HP ally for 80; if they are below 40% HP, also heal them for 120. |
| 回响 / Reverberation (`reverberation`) | mage | echo,proc | Every 3rd non-attack damage echoes for 25% bonus magic damage. |
| 火焰法师斗篷 / Pyromancer's Cloak (`pyromancers_cloak`) | mage | burn,aura,resistance | Grants +15 magic resistance; each phase burn enemy heroes within 2 cells for 3 turns. |
| 冥火之拥 / Deathfire Grasp (`deathfire_grasp`) | mage | active,vulnerability,haste | Gain 2 ability-haste charge each phase; gain a Deathfire Burst card every 4 phases. |
| 神圣之剑 / Sword of the Divine (`sword_of_the_divine`) | crit | on-hit,haste | Gain 2 ability-haste charge each phase; every 3rd attack deals bonus damage equal to 100% Attack. |
| 麦瑞德血爪 / Madred's Bloodrazor (`madreds_bloodrazor`) | hybrid | on-hit,haste | Gain 2 ability-haste charge each phase; attacks deal bonus magic damage equal to 3% of the target's current HP. |
| 利维坦 / Leviathan (`leviathan`) | tank | stacking | Kills and assists grant Leviathan stacks (max 10), each +3 Attack, +15 max HP and +2 Armor; death loses half. |
| 适应性头盔 / Adaptive Helm (`adaptive_helm`) | tank | adaptive,resistance | Taking physical or magic damage grants matching resistance stacks (+5 each, max 6). |
| 军团圣盾 / Aegis of the Legion (`aegis_of_the_legion`) | tank | aura,buff,resistance | Grants +10 physical and magic resistance; each phase allied heroes within 2 cells gain armor and resistance stacks for 2 turns. |
| 卢登的风暴 / Luden's Tempest (`ludens_tempest`) | mage | proc,splash,haste,mana | Gain 2 mana and 2 ability-haste charge each phase; non-attack damage, if ready, deals bonus magic damage of 70 + 30% Attack and splashes nearby enemies (3-turn cooldown). |
| 美德光辉 / Radiant Virtue (`radiant_virtue`) | tank | heal,shield,aura | Each phase heal allied heroes within 2 cells for 60 and shield yourself for 60. |
| 破舰者之心 / Hullbreaker (`hullbreaker`) | bruiser | solo,buff,building | Each phase, if no ally is within 2 cells, gain Attack and Armor stacks (max 5); deal 20% bonus damage to non-hero units. |
| 破败王者之刃 / Blade of the Ruined King (`blade_of_the_ruined_king`) | hybrid | on-hit,lifesteal,slow | Attacks deal bonus physical damage equal to 4% of the target's current HP; damage heals for 12%; attacks slow the target (3-turn cooldown). |
| 自然之力 / Force of Nature (`force_of_nature`) | tank | stacking,move-speed,resistance,regen | Grants +15 magic resistance; taking magic damage grants Nature stacks (max 5), each +3 magic resistance; each phase gain 2 move-speed charge and heal 30. |

## Unknowns to verify in-game
- Status lifetime units (assumed turns/rounds) — affects all cooldowns and buff durations.
- Property-op combiner semantics for vulnerability/resistance/healing multipliers (assumed additive fractional).
- Dispel source-value semantics and whether StatusTypes filtering works as expected.
- Whether heal/shield-target events fire for equipment-granted heals/shields (support chains rely on cooldowns to avoid loops).
- Stack/cooldown status missions are assumed to execute before the next damage event reads the layer.
- Derived-card playability/AI use (pre-existing unknown) now also covers the nine new actives; nearest-enemy targeting falls back to lowest-HP enemy beyond 3 cells.
- Fight generic damage approximation for non-attack procs (above).
- Pool rotation / AddImmediately behaviour with 93 implemented items (pre-existing unknown).
- Missing item icons and card covers (placeholder paths).
- Balance of all designed numbers; several phase-start auras (Unending Despair, Pyromancer's Cloak, Radiant Virtue) may be strong.

## Phase 7C — hero-exclusive equipment
18 owner-bound items (one per hero, 1800 gold, designed names/numbers
for Li's veto) in `ExclusiveEquipment.cs`, mirrored in
`data/exclusives.json`. Registered after the 93 pool items and added
to the default pool under the same `Equipment.AddImmediately` toggle.
Owner lock is effect-side: `HeroEquipmentSettingObject` has no owner
field and `EquipmentPosLimitTypes` is only None/OnlyFirst/OnlyLast
(ILSpy, game assemblies), so flat stats are owner-gated property
actions (not excel extras) and every effect handler verifies the
wearer is the owner hero (`AIO_HERO_<slug>` UnitSetting identity).
A non-owner who buys one gets an inert item; AI equip weights are
zero so AI never wastes gold on another hero's exclusive (MatchAI
ItemDecision already models owner-aware scoring for a future compat
hook). No ordinary-slot exemption exists in the official API, so
exclusives occupy an ordinary slot for now. Stack/cooldown counter
statuses registered alongside the 62 Hero-only items' (appended, so
existing status GUIDs are stable). Icons:
`Texture/items/exclusive_<slug>.png` (generated, crown corner marker).
Hero presentation: `Texture/heroes/<slug>.png` 512x512 generated
abstract art for all 18 heroes (`tools/generate_hero_presentation.py`,
see `docs/hero-presentation.md`).
Parent wiring: add `Blocks/Equipment/ExclusiveEquipment.cs` to
build.sh's explicit file list (EquipmentBlock/EquipmentSystems now
reference it); Texture/Localization already copy recursively.

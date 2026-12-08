# Esports Godfather AIO — Modlist Replacement Spec

Goal: one locally-controlled, source-auditable AIO mod replacing the user's current
Workshop modlist. Every referenced "block" (original mod) is independently
toggleable. Code features are reimplemented from scratch; other authors' DLLs
are not bundled. Assets/text from other mods are not republished without rights;
for personal use the user may supply assets they already have.

Decisions (2026-12-08):
- ONE merged LoL item set (Blocks 2 + 3 deduplicated into a single pool).
- Compatibility target: current game + ALL DLC, NEW SAVE ONLY.
  No obligation to load saves made with the original mods or vanilla.
  This removes legacy ID/save-migration constraints; our IDs can be clean.
- Each block independently toggleable.
- PERSONAL USE ONLY (not for Workshop publication). User-supplied downloaded
  assets may be included locally; still no bundling other authors' DLLs.
- Languages: Chinese + English, Chinese first / primary.
- Parity: match original mechanics/numbers where documented; on LoL item
  conflicts pick the more complete implementation; undocumented gaps are
  designed by us and noted in the spec for user veto.
- Default toggles: ALL blocks/features ON by default (including Rival Fans).
- Toggle behaviour: changes only need to take effect on a new run/save,
  unless on-the-go toggling is trivial for that feature.
- Anti-AI trait: a toggle (block-level; effects refund + card as original).
- Mod name: "Godfather AIO" (working/final name accepted by user).

Safety rules for our code:
- No network access, no external downloads, no process launching.
- No file access outside the mod/game config the feature genuinely needs.
- No obfuscation; source shipped alongside the DLL; reproducible build notes.
- Each block checks its toggle before registering settings/hooks, so a disabled
  block should be inert (note: content already written into a save, e.g. custom
  heroes/items/portraits, may still require the block to load that save safely).

## Blocks

### 1. No Medal Limit — 3850101481
- Removes medal-configuration slot cap: slots expand to owned/configurable
  medals + 3 spare.
- On entering battle, auto-selects all owned medals as active; player can still
  manually deselect for that match; next match auto-fills again.
- Player club only; does not grant unowned medals; intrinsic medals untouched.
- Toggle: `MedalLimit.Enabled`
  - Sub-toggles: `UnlimitedSlots`, `AutoEquipAll`
- Scope: small. Code/DLL feature. Save note: raised cap may persist in save.

### 2. Hero Battleground 5.45 — 3798453402
- 18 added heroes (2 original + many LoL-inspired: Aphelios, Yone, Ahri, Pyke,
  Kindred, Jhin, Camille, Kayn, Thresh, Zed, Evelynn, Anivia, Qiyana, Viego,
  Kai'Sa, Janna), each with bespoke mechanics/resources/forms.
- 80 LoL items in native equipment rotation (counts/quotas/version rules),
  exclusive items, item catalog, loadouts.
- Role traits: 5 roles x (3 combat + 3 development traits + 4-level skills)
  = 30 traits; 10 career personalities scaling with records.
- Match AI: draft (hero pool/mastery/counters), itemisation, card play, map
  decisions; separately toggleable AI parts; compatibility fixes stay on.
- Baron fight + Baron Power (15 map rounds); 6 dragon souls, random per match,
  unlocked after 2 dragon wins; Evelynn scouting card every 15 map rounds.
- UI: damage-type floating text aggregation, status icon grouping, mastery
  display, EN/ZH localisation.
- Toggle: `HeroBattleground.Enabled`
  - Sub-toggles: `Heroes` (per-hero ideally), `LolItems`, `IncludeVanillaItems`,
    `RoleTraits`, `CareerPersonalities`, `MatchAI` (+ Draft/Items/Cards/Map),
    `BaronAndDragons`, `UiExtras`, `Language`
- Scope: very large. This is an expansion, not a tweak. Exact replacement is
  the long pole of the whole AIO. Overlaps Block 3 (LoL equipment).

### 3. League of Legends Equipment v1.9 — 3309359288
- ~30 LoL legendary items with bespoke mechanics: grievous wounds, % pen,
  execute (Collector), revive (GA), move-speed charge -> free roam card,
  mana stacks -> skill-card cost reduction, ability haste -> extra skill draw,
  stacking/transforming items (Mejai's, Rod of Ages, Manamune->Muramana,
  Archangel's->Seraph's), support actives (Knight's Vow, Locket, Redemption,
  Shurelya's) with AI logic.
- Toggle: `LolEquipment.Enabled` (per-item toggles desirable)
- Scope: medium-large. Overlaps Block 2's 80 items. DECIDED: merge into one
  item set, one implementation per item, single pool/rotation. Where both
  mods implement the same item differently, pick the more complete/better
  integrated behaviour and note it in the item registry.

### 4. 组一辈子战队吧!!! (Team Forever) — 3404459475
- Description is minimal: enable needed options in mod settings, load a save to
  apply changes, then the mod can be disabled. Hero-pool cap option reportedly
  ineffective; must not be enabled during new-save creation (errors when no
  athletes detected).
- Options confirmed from uploaded Localization/ModOptions.json (all five
  starting-position athletes):
  - `Longage`: career lifespan +99
  - `HeroAdaption`: S adaptability to all heroes
  - `PrimeSetLimit`: prime/trait-set limit 3
  - `PotentialRank`: S+ potential/growth rank
  - `HeroPool`: hero-pool cap 13
- Toggle: `TeamForever.Enabled` + one sub-toggle per option above.
- Scope: small. Local folder received 2026-12-08.

### 5. Hell Difficulty Custom Team — 3385093446
- Allows building a custom team on Hell difficulty. Tiny file (14 KB),
  likely a rule/setting override. Achievement/save-corruption impact untested
  by author.
- Toggle: `HellCustomTeam.Enabled`
- Scope: small.

### 6. Azur Lane x Dead or Alive portraits (19P) — 3554213202
- 19 character/skin portrait illustrations. 22 MB, asset pack.
- Toggle: `Portraits.AzurLaneDoA.Enabled` (if the portrait system supports
  runtime toggling; otherwise include/exclude at packaging time)
- Scope: trivial as data, but the art is third-party IP (Azur Lane / DOA) and
  another author's pack. We will not redistribute it; user can supply their
  downloaded copy for personal inclusion, or we build the portrait-pack
  structure and they drop files in.

### 7. Anti-Cheat vs AI: 窝要验牌 (Show Your Cards) — 3660837269
- Workshop page currently shows as removed/incompatible; cached description:
  adds a player-only battle trait for all roles. When AI "cheats" (plays a
  card directly from deck / prints a card), player recovers 1 tactical point
  and (v2) adds a 智库 (think-tank/knowledge card) to hand. Detection admitted
  imperfect; effectively often triggers when AI plays a card.
- Toggle: `AntiAiCheat.Enabled`
  - Sub-toggles: `RefundTacticalPoint`, `AddThinkTankCard`, strictness of
    detection if we can detect properly.
- Scope: small-medium; depends on battle event hooks available.

### 8. Live Reactions / 现场弹幕 — 3840366469
- Atmosphere overhaul: live danmaku-style reactions during battle and
  post-match; rewritten commentary (17 commentators/personalities), audience
  comments, post-match interviews; meme/banter lines in ZH/EN/KO.
- Rival Fans mode (off by default): red/blue banter, momentum on kills,
  objective/teamfight/base reactions, 1,188 localised lines, opacity control,
  highlighted messages.
- Event effects: first blood/tower, multikills, sprees, objectives, teamfights,
  comeback; bounty >=200 portrait flames; crowd audio with separate toggle;
  click-through UI.
- Toggle: `LiveReactions.Enabled`
  - Sub-toggles: `Danmaku`, `Commentary`, `Interviews`, `RivalFans`,
    `EventEffects`, `CrowdAudio`, `Language`, `Opacity`
- Scope: large (UI injection + event system + ~thousands of lines of writing
  in 3 languages + audio). We can build the engine and write our own lines;
  copying their text/audio wholesale is not on.

## Architecture

- One C# plugin DLL, one module class per block, shared config.
- Config: in-game mod options if the API supports custom options
  (OnModInit context), mirrored to a plain JSON file for auditability.
- Registration order: settings/content first (OnSettingObjectLoaded),
  save/season rules next (OnGameEntered), battle hooks last
  (OnBattleEntered/Exited). Disabled blocks register nothing.
- Content IDs namespaced (`aio.*`) to avoid collisions; document any save
  migration implications per block.
- Logging: opt-in debug log to mod folder only.

## Phases

Phase 0 (now): inventory, spec, obtain local files.
Phase 1: project skeleton + config/toggles + Blocks 1, 5, 7 (+4 once known).
Phase 2: Block 6 portrait structure; Block 3 equipment set.
Phase 3: Block 8 engine with original lines (ZH/EN first).
Phase 4: Block 2 heroes/items/traits/AI/objectives, hero by hero.

## Needed from user to start coding for real

1. Zip of the downloaded Workshop folders:
   `steamapps/workshop/content/1278540/<id>` for the 8 IDs
   (for structure/API inspection and settings screenshots — not to copy code).
2. A blank mod project generated by the official Mod Tool (or the Mod Tool
   output folder), so references/.pubxml match the current game version.
3. Screenshots of Block 4's in-game options (and any other block's options
   the user actually uses), plus which toggles/settings they run today.
4. Game version + DLC owned (Hero Expansion Pack?) and whether existing saves
   must keep loading (drives ID/save-compat decisions).
5. Language preference for our UI/lines (EN, ZH, or both).

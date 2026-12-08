# Phase 5D — Hero cards + mastery trees

Standalone block. Parent wiring (not done here, by design): add
`Blocks/HeroCards/HeroCardDefs.cs` + `HeroCardsBlock.cs` to build.sh's
file list and call `HeroCardsBlock.OnSettingObjectLoaded(context)`
**after** `HeroesBlock.OnSettingObjectLoaded(context)` (it rewrites
`cardsRef`/`masteryTreeRef` on the already-registered AIO hero units;
called before, it registers everything but applies to 0 units and logs
a warning). Localization is already merged into
`src/GodfatherAio/Localization/{Chinese,English}/Card.json` (+20 keys)
and `MasteryItem.json` (new, 30 keys); standalone copies live in
`Blocks/HeroCards/Localization/`. Card covers are generated originals
at `Texture/cards/hero_<slug>_<slot>.png` (see
`docs/item-icons-generated.md`). No changes to GodfatherAioScript.cs /
AioOptions.cs / build.sh were made by this phase. No Harmony, network,
process, reflection, or P/Invoke.

## API findings (ILSpy, game assemblies only)

- `HeroCardTupleSettingObject { List<BattleCardDecoratorSettingObject>
  cards }`; decorator = `{ cardRef, spawnInStart, heroLevel,
  targetState }`. `UnitSettingObject.cardsRef` is the tuple-variant
  list; `RuleComponent.GetHeroCardTuple` picks the active variant
  (variant-change system only touches heroes with >1 tuple).
- Deck entry (`BattleTeam.Cards.Co_Init`): `spawnInStart` decorators
  enter the deck at battle start, duplicates count as copies; mastery
  `CardAdjust` then adds/removes copies per card setting. Non-spawn
  decorators are added on hero level-up when show level ==
  `decorator.heroLevel` exactly (`Co_AddNewCard`: `DrawPile` = random
  position, other states = top).
- `HeroMasteryTreeSettingObject { levelItems: dict<int,
  List<HeroMasteryUnitItemSettingObject>> }`; item = `{ cardAdjustRef,
  valueTable, effector, statGainGoldValueTable,
  statGainLevelValueTable }`. `UnitSetting.GetMasteryItems(level)`
  indexes `levelItems[level]` directly — only populated levels may be
  queried, so the tree contains exactly M3/M5/M7, two branches each
  (`GetBranchIndex` supports multi-item levels). Mastery items are
  embedded in the tree (resolved via `GetSettings()`), not registered
  separately. Display text: Localization block `MasteryItem`
  (Name/Description/Type) by item key; cards use block `Card`.
- `statGainLevelValueTable` adds value × hero level per property op
  (Attack/HP/Armor base ops get extra gold/level factor scaling; we
  use `*_ExtraAdded` ops, which take the plain per-level path).

## Implemented

- **20 hero skill cards** (Janna/Ahri/Pyke/Kindred/Jhin × Q/W/E/R),
  `BattleCardTypes.Hero`, costs 1/1/2/3, automatic targeting,
  `OnConfirmEffect` missions (damage/heal/shield/slow/vulnerability/
  move/draw/execute). Numbers are designed defaults for Li to veto;
  wording original, ZH first.
- **2 tuples per hero**: A = Q×2 + W×1 spawn-in-start (DrawPile),
  E at hero level 3, R at level 6 (both into Hand); B swaps the extra
  copy to W (Q×1 + W×2).
- **Mastery trees**: M3/M5/M7 × 2 branches per hero (30 items):
  A-branch = +1 starting copy of Q/W/R card (`cardAdjustRef`);
  B-branch = flat Attack (M3), HP+Armor (M5), per-level Attack+HP
  (M7) via value/stat-gain tables. Themed ZH/EN names.
- GUID block `a10a0004-...`: cards 0001–0020, tuples 0101–0110,
  mastery items 0201–0230, trees 0301–0305.
- `Validate()` + `RunSelfTests()` pure-logic checks (counts, unique
  keys/GUIDs, tuple copy/gating shape, tree tiers/branches).

## Unknowns / verify in-game

1. Whether no-target `BattleCardTypes.Hero` cards with
   `OnConfirmEffect` are directly playable by the player and played by
   AI (`battleCardAIType` Fight/Guard chosen; DerivedCards use
   Special). Same open question as derived cards.
2. Mastery persistence/selection UI for mod heroes: whether athletes
   can gain/select mastery on AIO heroes, and whether M7A's R-card
   `cardAdjust` (R at battle start) is acceptable balance.
3. `valueTable`/`statGainLevelValueTable` combiner semantics for
   `*_ExtraAdded` ops (assumed additive, per-level multiplication).
4. Whether tuple variant B is ever selected for mod heroes (variant
   change system), and card-cover path resolution for Hero cards.
5. Slow/vulnerability/move-speed statuses come from the Equipment
   block and no-op if it is disabled (damage/heal/shield still work).

## Phase 6B — remaining 11 heroes

Extended to Camille/Kayn/Thresh/Zed/Evelynn/Anivia/Qiyana/Viego/
Kai'Sa/Aphelios/Yone: **64 hero cards** (16 heroes × Q/W/E/R, same
cost/copy/level shape), **32 tuples**, **96 mastery items** (16 trees
× M3/M5/M7 × 2 branches), ZH+EN Card/MasteryItem localization merged
into the main tree (standalone copies updated too), and 44 generated
original covers at `Texture/cards/hero_<slug>_<slot>.png` (same
generator pattern as Phase 5D; `tools/` untouched). GUID ranges
extended in-place: cards 0001–0064, tuples 0101–0132, mastery items
0201–0296, trees 0301–0316 — existing Phase 5D GUIDs unchanged.
All numbers are designed defaults for Li to veto; wording original,
ZH first. Shuangjin/Essa (original heroes) still have no cards/
mastery, per design order. Parent wiring unchanged (build.sh file
list already needs the two HeroCards .cs files; no new files added).

## Phase 6C — Shuangjin/Essa (original heroes)

Cards/mastery now cover all **18 heroes**: Shuangjin （霜烬） and Essa
（厄萨） added with the same shape (Q/W/E/R, costs 1/1/2/3, tuples
A/B, M3/M5/M7 × 2 branches). Totals: **72 hero cards**, **36
tuples**, **108 mastery items**, 18 trees. Card kits follow the
Phase 6A designed abilities （守烬之盾/霜烬变身， 罪业之锋/厄刃连斩/
大赦）; Shuangjin E/R split physical+magic damage, Essa R executes
at ≤15% HP. All numbers are designed defaults for Li to veto;
wording original, ZH first. GUIDs: cards 0065–0072, tuples
0133–0136, trees 0317–0318; mastery items 97–99 keep 0297–0299
and items 100–108 use overflow block 0401–0409 (the 02xx suffix
is two digits — 02100 would not parse as a GUID; existing GUIDs
unchanged). ZH+EN Card/MasteryItem localization merged into the
main tree (Card 87 keys/language incl. derived/recon, MasteryItem
108; standalone copies 72/108, identical subset) and 8 generated
original covers at `Texture/cards/hero_{shuangjin,essa}_<slot>.png`
(frost-ember / calamity palettes, same generator pattern; `tools/`
untouched). Parent wiring unchanged — no new files. In-game
unknowns from Phase 5D still stand.

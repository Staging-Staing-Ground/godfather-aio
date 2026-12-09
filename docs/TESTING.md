# Godfather AIO — Testing Guide

Personal-use build. Compatibility target: **current game + all DLC, new
save only**. Saves made with vanilla or the original Workshop mods are not
supported and may fail to load or behave oddly — do not test on a save you
care about. Back up anything important first.

> **Phase 9 state (2026-12-10):** Harmony integrated (Li approved
> 2026-12-10). `dist/GodfatherAIO` is `mod.json` `0.9.0-phase9`, DLL
> 605,696 bytes, SHA-256
> `84de5380ffc4f916c8cae9f749f40d859bae3e90f59e59b17dc035bb7a530f9f`,
> zero compile warnings, deterministic (two builds byte-identical).
> `0Harmony.dll` (official pardeike/Harmony v2.4.3 net472 fat build,
> 2,485,248 bytes, SHA-256
> `8ac54fdf0fab257148d68bc744d67609b74554ee72a4f3452e32030eaad009c6`)
> + `LICENSE-Harmony.txt` ship in `Dll/GodfatherAio/` and load first
> via `mod.json` `dllPaths`. Patches: proof logging, MatchAI
> draft/item/card/map substitution, five HeroHooks groups — all
> toggleable, fail-soft, documented in `Blocks/Compat/PATCHES.md` +
> `HeroHooks/PATCHES-hero.md`. **First-test check:** Player.log
> should show `[GodfatherAIO][Compat] Harmony li.godfather-aio.compat:
> 7 applied, 0 skipped, 0 failed.` (proof + 5 MatchAI + hero-hooks
> group) and `[Compat][Proof] AgentAI.Co_Action entered` during a
> draft. If Harmony fails to load, patches disable themselves and
> official-API behaviour remains. Dist is 787 files / 116,618,207
> bytes. Packages still held — no Phase 9 zips.
>
> **Phase 8 state (2026-12-09):** Phase 8 is integrated and built in
> `dist/GodfatherAIO` (`mod.json` `0.8.0-phase8`, DLL 581,120 bytes,
> SHA-256
> `ca77336acc95d460584423b2fd8917020b68af79bad8ee0d5fd422392e8a394f`,
> zero compile warnings) but **packages are held at Li's request** — no
> Phase 7/8 zips exist yet. Phase 8 adds (on top of Phase 7's hero
> ability effectors, exclusive items, MatchAI adapters + default-OFF
> agent-swap experiment, Live toolbar/history): Kayn
> favoured/unfavoured form unlock (+50 extra progress or 10 phase
> ticks for the unfavoured form, explicit card choice), SVG-source
> art pipeline (180 generated pieces rasterized to PNG at build time;
> `tools/.pylibs/` excluded from any source packaging), and original
> OGG match music (~28 MB, full quality) via the single allowlisted
> `file://` UnityWebRequest call site — no ffmpeg/WAV conversion.
> Dist is 785 files / 114,106,179 bytes. The package table below
> still describes the Phase 6 zips already delivered;
> install/smoke-test steps are unchanged.
>
> **Phase 6 packaged state (2026-12-08):** the installable zips
> contain **18 fieldable heroes** (Janna, Ahri, Pyke, Kindred, Jhin,
> Camille, Kayn, Thresh, Zed, Evelynn, Anivia, Qiyana, Viego, Kai'Sa,
> Aphelios, Yone, Shuangjin 霜烬， Essa 厄萨） with Q/W/E/R cards +
> M3/M5/M7 mastery for all 18. `mod.json` version is `0.6.0-phase6`.
> (An earlier revision of this guide described the Phase 5 packages;
> the table below is the Phase 6 set.)

## Which package?

| Package | Size | Contents | Use it when |
|---|---:|---|---|
| `GodfatherAIO-phase6-core.zip` | 3,348,547 B (~3.2 MB), 211 entries | DLL, localization, textures (93 item icons, card covers), Live content JSON. **No** `Portrait/`, **no** `Assets/` (no FX frames, crowd audio, or music) | First test. Danmaku/post-match text still works; FX/audio/music cues stay inert, portraits absent |
| `GodfatherAIO-phase6-lite.zip` | 60,956,264 B (~58 MB), 688 entries | Core + Live FX frames + crowd WAVs. **No** portraits, **no** match music | Testing FX/crowd audio without the music download |
| `GodfatherAIO-phase6-full.zip` | 144,644,559 B (~138 MB), 749 entries, delivered as 7 split parts (`.001`–`.007`, each ≤24 MB) with `README.txt` + `SHA256SUMS.txt` | Lite + match music WAVs (22.05 kHz mono) + 19 portrait sets | Full personal build. Reassemble with `copy /b` per the README, verify the SHA-256, then install like core (delete-and-replace) |
| `GodfatherAIO-phase6-source-r2.zip` | ~3.6 MB, 352 entries | Source, data, docs, tools (no reference mods/game assemblies, no dist) | Auditing / rebuilding. r2 = Phase 6 source with these docs corrected to the Phase 6 packages (the first Phase 6 source zip still described Phase 5) |

DLL in the Phase 6 packages: 491,520 bytes,
SHA-256 `b9a64bc997c0a019d04fc94db2c3d9e07d63d21df79f760201580210ba22781e`
(same DLL in core, lite, and full — only the asset folders differ).
Verify with `Get-FileHash` (PowerShell) if you want to confirm you installed
the build that was audited.

## Install

1. **Disable the eight original mods** in the in-game mod manager (or
   unsubscribe) so nothing double-applies:
   - `3850101481` No Medal Limit / 勋章无限配置
   - `3798453402` Hero Battleground 5.45 / 群英战域
   - `3309359288` League of Legends Equipment v1.9
   - `3404459475` 组一辈子战队吧!!!
   - `3385093446` Hell Difficulty Custom Team / 地狱难度可以自建队伍
   - `3554213202` Azur Lane x Dead or Alive portraits (19P)
   - `3660837269` Anti-cheat vs AI: 窝要验牌
   - `3840366469` Live Reactions / 现场弹幕
2. Unzip the package. You should get a single `GodfatherAIO` folder
   containing `mod.json`, `Dll/`, `Localization/`, `Texture/`, `Data/`
   (plus `Assets/` and/or `Portrait/` in lite/full). Do not nest it inside
   another `GodfatherAIO` folder.
3. Copy that folder into the game's local Mods directory:
   `%USERPROFILE%\AppData\LocalLow\Asteroid Studio\Esport Godfather\Mods\`
   so the final path is `...\Mods\GodfatherAIO\mod.json`.
   - Upgrading from an earlier phase: delete the old `GodfatherAIO` folder
     first, then copy the new one in. Do not merge folders — stale files
     (especially old DLLs/localization) cause confusing half-old behaviour.
   - Switching core → lite/full later is the same delete-and-replace.
4. Launch the game, open the mod manager, enable **Godfather AIO**, and
   **restart the game** so options and setting objects register cleanly.
5. Check the mod options screen: all groups should be present and every
   toggle ON by default (see `docs/TOGGLES.md`). Chinese labels are
   primary; switch game language to English to spot-check the EN labels.
6. Start a **new save** with all DLC enabled. Do not load an old save for
   the first test.

## First-session smoke test (in order)

Stop and grab the log (below) at the first crash, freeze, or red error —
note exactly which step you were on.

1. **Boot/options:** game reaches main menu; options screen shows all
   groups in Chinese; no missing-text keys like `Content.Heroes.ahri`
   shown raw.
2. **New save creation:** create a club normally. Then separately try
   **Hell difficulty** and confirm custom team creation is allowed
   (HellCustomTeam). Note: achievement impact of Hell custom-team runs is
   untested — assume it may affect achievements until proven otherwise.
3. **Team Forever:** in the new save, check the five starters: career
   lifespan boosted (+99), S hero adaptability, prime/trait-set limit 3,
   S+ growth potential, hero-pool cap 13. Save, reload the save, and
   confirm the numbers did **not** stack a second time.
4. **Heroes/draft:** enter a match draft. AIO heroes should be available
   (18 in Phase 6 packages); pick one (Janna is the most exercised) and
   confirm portrait/icon, ability text, and that the game does not error.
   In battle, confirm Q/W cards start in deck, E arrives around hero
   level 3 and R around level 6, and cards are actually playable.
5. **Equipment:** open the equipment pool/shop. Merged LoL items should
   appear with icons and ZH text; buy one simple item (e.g. Infinity
   Edge) and one system item (e.g. Mortal Reminder for grievous wounds,
   Guardian Angel for revive, Manamune for mana). Confirm AI teams also
   equip items over a match (AllowAIUse).
6. **Medals:** before a battle, medal slots should cover all owned medals
   + 3, and owned medals should auto-configure on battle entry. Manually
   deselect one; it should stay off for that match and auto-fill again
   next match.
7. **Anti-AI trait:** check 窝要验牌 is available to your athletes
   (player-only, all roles). In battle, watch for the +1 tactical point /
   智库 card refund — especially in the **first turns**: early triggers
   before the AI could plausibly cheat are the known false-positive risk
   to report.
8. **Live Reactions:** during battle, danmaku should scroll in the top
   portion of the screen and never block card clicks (click-through).
   Kill/tower/objective moments should produce bursts; rival-fan
   red/blue banter should appear. After the match, the post-match panel
   (commentary/MVP/interview/chat) should appear on the settlement
   screen and fade on its own. In lite/full, also listen for crowd
   audio and check kill/event FX; in full, check match music — and
   specifically whether it **doubles** with the game's own BGM.
9. **Portraits (full only):** the 19 Azur Lane x DOA sets should be
   selectable for female athletes with correct full/head/hex images.
10. **Traits/personalities/objectives:** over a few matches, role traits
    should appear in trait drafts, career personalities should show on
    athletes, and Baron/dragon objectives should grant Baron Power /
    dragon-soul effects. If Evelynn is in a match, the opposing team
    should receive the recon-lamp card periodically.
11. **Match AI:** AI draft/equipment behaviour should look sane (no
    obviously illegal picks/buys). Note: only draft-weight retuning is
    officially applied today; draft/card/map choice substitution is
    inert pending the Compat/Harmony decision — do not expect the full
    decision models to be driving the AI yet.

## Per-block checklist (what "working" means)

- **MedalLimit** — slots = owned configurable + 3; auto-configure on
  battle entry; manual deselect respected for that match; player club
  only; no unowned medals granted. Raised cap may persist in the save.
- **HellCustomTeam** — Hell preset allows custom club creation; all other
  Hell values unchanged; applies to new runs only.
- **TeamForever** — five starters only; idempotent across reloads;
  no error if enabled before athletes exist.
- **AntiAiCheat** — trait registers only when enabled; refund is exactly
  1 tactical point + one 智库 (`SC10015`); report false positives with
  turn number and what the AI played.
- **Equipment** — 93 merged items in one pool, no duplicates of overlap
  items; transforms (Manamune→Muramana, Archangel's→Seraph's at 120 mana
  consumed); derived active cards granted every 4 phase starts and
  playable; support actives, roam card, mana cost reduction, haste draw
  all fire. Icons: 31 user-supplied + 62 generated — all 93 should show
  *some* icon.
- **Heroes** — each enabled hero draftable, disabled hero absent from
  pools on a new run; ability text present; cards/mastery present for
  the 16 packaged heroes. Ability *mechanic models* (e.g. Kayn form
  choice, Zed death-mark detonation) still await confirmed battle hooks,
  so a hero being fieldable with cards does not yet prove every passive
  number is live.
- **Traits/Personalities/Objectives** — 30 role traits learnable
  (`canLearn`), 10 personalities generating/settling, Baron Power lasts
  15 map rounds, dragon soul unlocks after 2 dragon wins, recon lamp
  every 15 rounds vs Evelynn.
- **Live Reactions** — danmaku click-through, density/opacity sliders
  respond within ~1 s, other toggles next battle; post-match panel
  appears and self-detaches; FX max ~2 concurrent; bounty aura on
  high-bounty athletes (side rails, not portrait-anchored).
- **Portraits** — packaging-time only; rename installed `Portrait` to
  `Portrait.disabled` and relaunch to turn the block off.
- **MatchAI/Compat** — draft retune applies; compat fixes stay on even
  with MatchAI off; choice substitution inert (known, not a bug report).

## Logs — what to send

Unity player log (Windows):

```
%USERPROFILE%\AppData\LocalLow\Asteroid Studio\Esport Godfather\Player.log
```

(`Player-prev.log` in the same folder is the previous session — send that
one if you already relaunched after a crash.)

Before sending, skim it for anything personal (paths contain your Windows
username). What is most useful:

- The whole log from the failing session, or at minimum every line
  containing `[GodfatherAIO]`, `Exception`, or `Error`, plus ~30 lines
  around the first error.
- Which package (core/lite/full), game version + DLC owned, language.
- Exact steps: new save or loaded, difficulty, which toggles changed
  from default, turn/match phase when it happened.
- Screenshots for UI issues (options screen, danmaku overlay, missing
  icons/text) — a picture settles layout questions logs cannot.
- For balance/mechanic reports: hero/item/trait name, expected vs
  observed numbers, and whether it repeats.

## Known unknowns (expected rough edges, not surprises)

Everything is **in-game untested**; the build is verified by compilation,
pure-logic self-tests, and static API inspection only. Specifically:

1. **Anti-AI** parameter layout / initial-hand transfer events —
   possible early false positives; base-game keys `MT00001/78/90` and
   `SC10015` assumed stable.
2. **Hell** achievement impact untested.
3. **Option hook order** — if setting-load ever ran before `OnModInit`,
   defaults (all ON) apply for that load.
4. **Equipment** — status lifetime units assumed turns/rounds (affects
   all cooldowns); property combiner semantics assumed additive
   fractional; penetration assumed fractional (Serpent's Fang flat 15 may
   need rescaling); Randuin's shields on any damage, not only crits;
   mana cost-override persistence/stacking unverified; derived-card and
   hero-card playability + AI use unverified; pool rotation with 93
   items unverified; texture path resolution for status/card covers
   unverified; Zhonya's stasis is cleanse + shield + armor, not true
   invulnerability.
5. **Heroes** — whether all draft pools derive from
   `ActiveHeroBatchSettingObject.heroKeys` (disabled-hero exclusion);
   hero presentation texture paths; mastery selection/persistence UI for
   mod heroes; ability models await battle hooks; exclusive items and
   AI profiles not done; Shuangjin/Essa are new in Phase 6 and their
   designed kits/cards/mastery are especially untested.
6. **Traits/personalities/objectives** — trait levelling semantics
   (`SkillLevel` vs series objects); effector `CurrentEntity` semantics;
   objective op parameter layouts and dragon-vs-baron attribution;
   personality generation dilution and possible `abilityMax` +
   settlement double-count; trait/personality/recon icons are placeholder
   paths (missing-icon degradation unverified); recon reveal is a status
   approximation, not true vision.
7. **Live Reactions** — overlay ordering vs modals, CJK font, edge fade,
   resize, toolbar; enemy-turn music phase has no public turn signal
   (stays Player outside fights); native BGM untouched, so double-music
   possible; bounty baseline can inflate if first poll is late;
   settings/history persistence TODO; commentary renders in our panel,
   not injected into vanilla UI.
8. **MatchAI / Compat (Phase 9)** — choice substitution now applies
   via Harmony (draft/item/card/map), all fail-soft to vanilla, but
   in-game untested: verify the `[Compat]` applied-count log line,
   proof-patch draft logging, and that AI bans/picks/purchases/card
   plays still complete (no soft-lock) with substitution on. Map patch
   is bias-only. HeroHooks active-cast is an observer seam, not a
   verified cast hook.
9. **Balance** — all designed numbers (62 Hero-only items, hero kits,
   cards/mastery, traits, objectives, support cadence) are defaults for
   veto/tuning; phase-start auras may be strong. See `docs/AUDIT.md`.

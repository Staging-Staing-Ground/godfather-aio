# Harmony patches — Godfather AIO Compat

Li approved including Harmony on 2026-12-10. Rules for this layer:

- One registry (`CompatBlock.Patches`); every patch has an id, a
  `Content.Compat.*` toggle (default ON), and a section below.
- Prefix/postfix only. **No transpilers** unless a section below
  justifies why prefix/postfix cannot do the job.
- Fail-soft: a patch that fails to apply disables only itself,
  logs `[GodfatherAIO][Compat] patch FAILED ...`, and the
  official-API behaviour remains as fallback. Patch bodies must
  never throw into game code.
- Harmony instance id: `li.godfather-aio.compat`.
- Binary provenance: `third-party/harmony/PROVENANCE.md`
  (official pardeike/Harmony v2.4.3, net472 fat build, MIT).
  The Harmony DLL bundled in any reference mod is never used.

## 1. compat.proof.draft-ai-logging

- **Toggle:** `Content.Compat.ProofPatchLogging` (default ON)
- **Target:** `GameMain.BattleSystem.Preparation.BanPick.AgentAI.Co_Action(DataAction)`
  (returns `IEnumerator<YieldCmd>`; signature verified in the
  game assembly)
- **Type:** postfix, logging only (throttled: first 5, then
  every 50th entry). No behaviour change.
- **Why official API is insufficient:** it isn't, for this patch —
  the point is validation. There is no official callback into the
  draft AI at all, and this is the exact seam future MatchAI
  draft substitution needs (see `docs/matchai-traits-objectives.md`
  §2.1). Proving Harmony loads/patches/fires here, harmlessly,
  de-risks every later patch.
- **Fallback:** if the patch fails, nothing changes; draft runs
  vanilla with our weight retuning. Toggle off to silence.

## 2. matchai.draft-substitution

- **Toggle:** `Content.MatchAI.Draft` (default ON; already registered
  by MatchAiOptions — do not re-register as a Compat toggle)
- **Target:** `AgentAI.Co_Action(DataAction)` prefix
- **Type:** prefix; on success replaces the coroutine with one that
  calls `DataAction.Done(choice)` for the `DraftAi` argmax over the
  legal target units. Any uncertainty falls through to vanilla.
- **Fallback:** vanilla draft + weight retuning.

## 3. matchai.item-loadout-order

- **Toggle:** `Content.MatchAI.Items` (default ON)
- **Target:** `Unit.GetAIEquipments(Athlete, UnitSetting)` postfix
- **Type:** postfix; stable-reorders the AI loadout by `ItemAi`
  score (purchase priority). Failure leaves vanilla order.

## 4. matchai.item-purchase-substitution

- **Toggle:** `Content.MatchAI.Items` (default ON)
- **Target:** `Unit.SelectEquipment(HeroEquipmentSetting, int,
  out HeroEquipment)` prefix
- **Type:** prefix; AI heroes only, replaces the setting argument
  with the `ItemAi` legal argmax from the default pool. Vanilla
  method still performs the grant. Player heroes untouched.

## 5. matchai.card-substitution

- **Toggle:** `Content.MatchAI.Cards` (default ON)
- **Target:** `AIHelper.UseCard(BattleCard)` prefix
- **Type:** prefix at the execution seam; replaces the card
  argument with `CardAi`'s preferred legal/affordable hand card.
  Vanilla phase machinery, targeting, energy and end-turn intact.
  End-turn plans never block UseCard.

## 6. matchai.map-bias

- **Toggle:** `Content.MatchAI.Map` (default ON)
- **Target:** `BattleTeamAgentScriptAI.Co_OnTeamPhaseAction()` prefix
- **Type:** prefix, bias only — never skips the vanilla coroutine.
  Computes `MapAi` decision and stores it to bias card substitution
  (movement is executed through cards; no direct movement seam).

Registration for 2–6: `MatchAiPatchRegistration.All` in
`Blocks/MatchAI/MatchAiHarmonyPatches.cs`, merged into
`CompatBlock`'s registry in Phase 9 (one `PatchDef` per entry,
`RegisterToggle=false` — keys already registered by
`MatchAiOptions`). Compat master toggle gates application; patch
bodies check their MatchAI submodule toggles, keeping Compat fixes
independent of MatchAI.

## 7. compat.hero-hooks

- **Toggles:** `Content.Compat.HeroHooks.Enabled` master +
  `CardCost` / `Damage` / `Geometry` / `Exclusive` / `ActiveCast`
  sub-toggles (all default ON, registered by
  `HeroHooksBlock.OnModInit`, not re-registered by CompatBlock)
- **Targets:** `BattleCard.GetCost()` postfix;
  `Unit.DataComponent.SetHpTakeDamage(...)` prefixes (both
  overloads); `Unit.DataComponent.SetCoord(...)` prefix/postfix;
  `HeroEquipment.Co_EnableEquipment(Unit)` prefix;
  `BattleCard.SetUsingCost(int)` postfix. Full table, effects, and
  honest not-yet-exact list: `HeroHooks/PATCHES-hero.md`.
- **Fallback:** toggle off / patch failure leaves the Phase 7
  approximations running.

## Planned (not yet implemented)

Each needs its own section above before landing:

- Draft-pool filter guarantee if `heroKeys` exclusion proves
  insufficient in-game (`Content.Compat.DraftPoolFilter`).
- Card-cost pipeline composition beyond the HeroHooks GetCost
  postfix (`Content.Compat.CardCostPipeline` gate).
- Verified active-cast hook replacing cooldown-gated procs
  (current `SetUsingCost` patch is an observer seam only).

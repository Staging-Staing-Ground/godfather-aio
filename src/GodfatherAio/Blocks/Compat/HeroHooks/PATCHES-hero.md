# PATCHES-hero — exact hero ability hooks (Harmony, approved by Li)

All patches toggleable, default ON (`Content.Compat.HeroHooks.*`),
each applied in its own try/catch: failure or toggle OFF leaves the
Phase 7 approximation running (fail-soft). Signatures verified via
ILSpy on the game's `Assembly-CSharp.dll` only.

| Patch | Target (verified signature) | Toggle | Effect |
|---|---|---|---|
| card-cost | `BattleCard.GetCost()` postfix | `CardCost` | Exact card-cost pipeline: registered modifiers (Janna bond, mana) adjust final cost, clamped ≥0. Replaces hand-cost override approximation. |
| damage-floor | `Unit.DataComponent.SetHpTakeDamage(int,out bool,int?)` + `(int,bool,bool,out int,int?)` prefixes | `Damage` | Zhonya stasis = true invulnerability (floor 0, damage skipped); Kindred Respite = exact HP floor clamp. Anivia egg can use floor+revive state via same registry. |
| geometry | `Unit.DataComponent.SetCoord(AxialHexGridCoord)` prefix/postfix | `Geometry` | Exact movement observer (from/to coord) for dash/pull/stealth/possession bookkeeping (Ahri/Kai'Sa dash, Pyke/Thresh pull, Evelynn stealth, Viego possession, Zed/Yone return). Observer only — displacement itself still via game movement APIs. |
| exclusive-owner | `HeroEquipment.Co_EnableEquipment(Unit)` prefix | `Exclusive` | Exact owner enforcement: `EQUIP_AIO_EXCLUSIVE_<slug>` refuses to enable for non-owner (empty enumerator), instead of effect-side inertness. Slot exemption still not expressible (no slot API found). |
| active-cast | `BattleCard.SetUsingCost(int)` postfix | `ActiveCast` | Observer seam for hero-card confirmation. Exact confirm method not yet verified — treat as experimental; actives remain cooldown procs until confirm target is confirmed in-game. |

## Not yet exact (honest list)
- Active-cast: no verified confirm/cast method signature yet.
- Stealth targeting exclusion, terrain geometry (Anivia wall, Qiyana
  terrain, Camille hookshot), possession body-swap: observer hooks
  only, no target-selection patch target identified yet.
- Kayn: form choice already exact via derived cards; unchosen-card
  removal and AI card-play still unverified.
- Exclusive slot exemption: no API/patch target found.

## Wiring (done Phase 9)
1. `Blocks/Compat/HeroHooks/HeroHooks.cs` is in build.sh; Harmony
   2.4.3 referenced from `third-party/harmony/0Harmony.dll`.
2. `CompatBlock.OnModInit` calls `HeroHooksBlock.OnModInit(context)`
   for toggles and registers `HeroHooksBlock.RegisterAll` as the
   `compat.hero-hooks` registry entry (master-toggle gated).
3. Feed registries: `HeroHookState.CostModifiers`,
   `SetStasis/SetHpFloor`, `UnitMoved`, `CardConfirmed`.

## Verification
- Standalone compile vs Harmony + game refs: clean.
- Full-tree compile (all src, excl. Live self-test harness files):
  clean, `/tmp/herohooks-full.dll` sha256
  `89e511f995524f086b5122d7b5949ca5b3c8354e01407928df40463b5ac58a9f`.
- In-game behaviour untested.

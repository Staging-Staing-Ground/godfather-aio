#!/usr/bin/env bash
# Godfather AIO build (Phase 1-9: small blocks + Equipment/Exclusives
# + Heroes/HeroAbilities/HeroCards + Traits + Live + MatchAI
# + Compat/Harmony, Li approved 2026-12-10).
# Compiles the plugin with Roslyn csc against the game's Managed assemblies
# and assembles a mod folder under dist/GodfatherAIO/.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"   # esports-godfather-aio/
SRC="$ROOT/src/GodfatherAio"
MANAGED="$ROOT/reference-game/Managed"
DOTNET="${DOTNET:-$HOME/workspace/tools/dotnet/dotnet}"
CSC="${CSC:-$HOME/workspace/tools/dotnet/sdk/8.0.428/Roslyn/bincore/csc.dll}"
OUT="$ROOT/dist/GodfatherAIO"

mkdir -p "$OUT/Dll/GodfatherAio"

"$DOTNET" "$CSC" \
  /nologo \
  /target:library \
  /langversion:8.0 \
  /optimize+ \
  /debug- \
  /deterministic+ \
  /nostdlib+ \
  /out:"$OUT/Dll/GodfatherAio/GodfatherAio.dll" \
  /reference:"$MANAGED/mscorlib.dll" \
  /reference:"$MANAGED/System.Core.dll" \
  /reference:"$MANAGED/netstandard.dll" \
  /reference:"$MANAGED/Assembly-CSharp.dll" \
  /reference:"$MANAGED/Utility.dll" \
  /reference:"$MANAGED/Utility.GameSystem.dll" \
  /reference:"$MANAGED/UnityEngine.CoreModule.dll" \
  /reference:"$MANAGED/FairyGUI.dll" \
  /reference:"$MANAGED/Newtonsoft.Json.dll" \
  /reference:"$MANAGED/UnityEngine.AudioModule.dll" \
  /reference:"$MANAGED/UnityEngine.ImageConversionModule.dll" \
  /reference:"$MANAGED/System.dll" \
  /reference:"$MANAGED/UnityEngine.UnityWebRequestModule.dll" \
  /reference:"$MANAGED/UnityEngine.UnityWebRequestAudioModule.dll" \
  /reference:"$ROOT/third-party/harmony/0Harmony.dll" \
  "$SRC/GodfatherAioScript.cs" \
  "$SRC/AioOptions.cs" \
  "$SRC/Blocks/MedalLimitBlock.cs" \
  "$SRC/Blocks/HellCustomTeamBlock.cs" \
  "$SRC/Blocks/TeamForeverBlock.cs" \
  "$SRC/Blocks/AntiAiCheatBlock.cs" \
  "$SRC/Blocks/Equipment/EquipmentRegistry.cs" \
  "$SRC/Blocks/Equipment/EquipmentSystems.cs" \
  "$SRC/Blocks/Equipment/ItemEffects.cs" \
  "$SRC/Blocks/Equipment/DerivedCards.cs" \
  "$SRC/Blocks/Equipment/ExclusiveEquipment.cs" \
  "$SRC/Blocks/Equipment/EquipmentBlock.cs" \
  "$SRC/Blocks/Live/LiveSettings.cs" \
  "$SRC/Blocks/Live/LiveEvents.cs" \
  "$SRC/Blocks/Live/SnapshotDiffTracker.cs" \
  "$SRC/Blocks/Live/ContentEngine.cs" \
  "$SRC/Blocks/Live/RivalMomentum.cs" \
  "$SRC/Blocks/Live/DanmakuDirector.cs" \
  "$SRC/Blocks/Live/SafeModFile.cs" \
  "$SRC/Blocks/Live/LiveUiAdapter.cs" \
  "$SRC/Blocks/Live/LiveContentLoader.cs" \
  "$SRC/Blocks/Live/LiveGameAdapter.cs" \
  "$SRC/Blocks/Live/LiveBlock.cs" \
  "$SRC/Blocks/Live/PostmatchEngine.cs" \
  "$SRC/Blocks/Live/LiveContentExpansion.cs" \
  "$SRC/Blocks/Live/FxManifest.cs" \
  "$SRC/Blocks/Live/FxPlayer.cs" \
  "$SRC/Blocks/Live/WavDecoder.cs" \
  "$SRC/Blocks/Live/LiveAudio.cs" \
  "$SRC/Blocks/Live/PostmatchPanel.cs" \
  "$SRC/Blocks/Live/LiveToolbar.cs" \
  "$SRC/Blocks/Live/LiveHistoryStore.cs" \
  "$SRC/Blocks/Heroes/HeroRegistry.cs" \
  "$SRC/Blocks/Heroes/RoleTraitRegistry.cs" \
  "$SRC/Blocks/Heroes/CareerPersonalities.cs" \
  "$SRC/Blocks/Heroes/Objectives.cs" \
  "$SRC/Blocks/Heroes/JannaHero.cs" \
  "$SRC/Blocks/Heroes/HeroesOptions.cs" \
  "$SRC/Blocks/Heroes/HeroBuilder.cs" \
  "$SRC/Blocks/Heroes/AhriHero.cs" \
  "$SRC/Blocks/Heroes/PykeHero.cs" \
  "$SRC/Blocks/Heroes/KindredHero.cs" \
  "$SRC/Blocks/Heroes/JhinHero.cs" \
  "$SRC/Blocks/Heroes/CamilleHero.cs" \
  "$SRC/Blocks/Heroes/KaynHero.cs" \
  "$SRC/Blocks/Heroes/ThreshHero.cs" \
  "$SRC/Blocks/Heroes/ZedHero.cs" \
  "$SRC/Blocks/Heroes/EvelynnHero.cs" \
  "$SRC/Blocks/Heroes/AniviaHero.cs" \
  "$SRC/Blocks/Heroes/QiyanaHero.cs" \
  "$SRC/Blocks/Heroes/ViegoHero.cs" \
  "$SRC/Blocks/Heroes/KaisaHero.cs" \
  "$SRC/Blocks/Heroes/ApheliosHero.cs" \
  "$SRC/Blocks/Heroes/YoneHero.cs" \
  "$SRC/Blocks/Heroes/ShuangjinHero.cs" \
  "$SRC/Blocks/Heroes/EssaHero.cs" \
  "$SRC/Blocks/Heroes/HeroesBlock.cs" \
  "$SRC/Blocks/HeroCards/HeroCardDefs.cs" \
  "$SRC/Blocks/HeroCards/HeroCardsBlock.cs" \
  "$SRC/Blocks/Traits/TraitsCommon.cs" \
  "$SRC/Blocks/Traits/TraitsOptions.cs" \
  "$SRC/Blocks/Traits/TraitEffectors.cs" \
  "$SRC/Blocks/Traits/PersonalityEffectors.cs" \
  "$SRC/Blocks/Traits/ObjectiveEffectors.cs" \
  "$SRC/Blocks/Traits/TraitsBlock.cs" \
  "$SRC/Blocks/MatchAI/MatchAiOptions.cs" \
  "$SRC/Blocks/MatchAI/AiProfiles.cs" \
  "$SRC/Blocks/MatchAI/DraftDecision.cs" \
  "$SRC/Blocks/MatchAI/ItemDecision.cs" \
  "$SRC/Blocks/MatchAI/CardDecision.cs" \
  "$SRC/Blocks/MatchAI/MapDecision.cs" \
  "$SRC/Blocks/MatchAI/CompatFixes.cs" \
  "$SRC/Blocks/MatchAI/MatchAiSelfTests.cs" \
  "$SRC/Blocks/MatchAI/MatchAiAdapters.cs" \
  "$SRC/Blocks/MatchAI/AgentSwapExperiment.cs" \
  "$SRC/Blocks/HeroAbilities/HeroAbilityCommon.cs" \
  "$SRC/Blocks/HeroAbilities/HeroAbilityEffects.cs" \
  "$SRC/Blocks/HeroAbilities/HeroAbilityEffectsB.cs" \
  "$SRC/Blocks/HeroAbilities/HeroAbilitiesBlock.cs" \
  "$SRC/Blocks/MatchAI/MatchAiBlock.cs" \
  "$SRC/Blocks/MatchAI/MatchAiHarmonyPatches.cs" \
  "$SRC/Blocks/Compat/ProofPatch.cs" \
  "$SRC/Blocks/Compat/HeroHooks/HeroHooks.cs" \
  "$SRC/Blocks/Compat/CompatBlock.cs"

cp "$SRC/mod.json" "$OUT/mod.json"
# Harmony (Phase 9): official pardeike/Harmony v2.4.3 net472 fat
# build, MIT; provenance third-party/harmony/PROVENANCE.md. Ships
# beside GodfatherAio.dll and loads first via mod.json dllPaths.
cp "$ROOT/third-party/harmony/0Harmony.dll" "$OUT/Dll/GodfatherAio/0Harmony.dll"
cp "$ROOT/third-party/harmony/LICENSE-Harmony.txt" "$OUT/Dll/GodfatherAio/LICENSE-Harmony.txt"
# SVG-source art pipeline (Phase 8, docs/svg-pipeline.md): regenerate
# SVG sources for our generated art and rasterize to PNG at build time.
# Manifest-only writes; user-supplied art is never overwritten.
# tools/.pylibs is a vendored build-machine dependency (CairoSVG) and
# must be excluded from any source packaging; PIL fallback covers
# machines without it.
python3 "$ROOT/tools/generate_svg_art.py"
python3 "$ROOT/tools/rasterize_svg.py" --force
rm -rf "$OUT/Localization" "$OUT/Texture"
cp -r "$SRC/Localization" "$OUT/Localization"
cp -r "$SRC/Texture" "$OUT/Texture"
# Live Reactions content (original ZH+EN lines). Loaded at runtime via
# SafeModFile from Data/Live/content.zh-en.json inside the mod folder.
rm -rf "$OUT/Data"
mkdir -p "$OUT/Data/Live"
cp "$ROOT/data/live/content.zh-en.json" "$OUT/Data/Live/content.zh-en.json"


# Live Reactions binary assets (Phase 4C): user-supplied personal-use
# assets from Li's own copy of reference mod 3840366469, per
# Blocks/Live/ASSETS-PROVENANCE.md. Code/text are original; these assets
# must be replaced before any sharing. Missing source => that cue inert.
LIVE_SRC="$ROOT/reference-mods/3840366469"
LIVE_OUT="$OUT/Assets/Live"
rm -rf "$OUT/Assets"
if [ -d "$LIVE_SRC" ]; then
  mkdir -p "$LIVE_OUT/Fx/H3" "$LIVE_OUT/Fx/KillFx" \
           "$LIVE_OUT/Fx/Celebrations" "$LIVE_OUT/Fx/BountyAura" \
           "$LIVE_OUT/Audio" "$LIVE_OUT/Music"
  cp -r "$LIVE_SRC/Atmosphere/H3/." "$LIVE_OUT/Fx/H3/"
  for n in 2 3 4 5; do cp -r "$LIVE_SRC/KillFx/$n" "$LIVE_OUT/Fx/KillFx/$n"; done
  cp -r "$LIVE_SRC/KillFx/Celebrations/." "$LIVE_OUT/Fx/Celebrations/"
  cp -r "$LIVE_SRC/BountyAura/blue_master" "$LIVE_OUT/Fx/BountyAura/blue_master"
  cp "$LIVE_SRC"/Atmosphere/*.wav "$LIVE_OUT/Audio/"
  cp "$LIVE_SRC/Atmosphere/CREDITS.txt" "$LIVE_OUT/Audio/CREDITS.txt"
  # Music (Phase 8): copy original OGGs as-is (~28 MB total, full
  # quality). Playback uses the single allowlisted file://
  # UnityWebRequestMultimedia call site in LiveAudio (URI only from
  # SafeModFile.TryGetFileUri, .ogg + mod-folder containment enforced);
  # a same-named .wav, if present, remains a runtime fallback.
  # No ffmpeg conversion anymore (was OGG->WAV 22050 Hz mono, ~64 MB).
  for n in BP Player Enemy Inner; do
    cp "$LIVE_SRC/Music/$n.ogg" "$LIVE_OUT/Music/$n.ogg"
  done
else
  echo "WARNING: $LIVE_SRC not found; Live FX/audio/music inert" >&2
fi

echo "Built: $OUT"
find "$OUT" -type f | sort

# Live Reactions assets — provenance & packaging (Phase 4C)

Personal-use build only. All **code and text** in this block are original
clean-room work. The **binary assets** below are user-supplied from Li's own
download of reference mod `3840366469` (现场弹幕 / Mouth Kings v1.13.6) and
are packaged only into Li's personal build — never redistributed, never
published to Workshop. If this mod is ever shared, these assets must be
replaced with original/licensed ones first.

## Runtime layout expected by the code

```
<mod folder>/Assets/Live/
  Fx/H3/{firstblood,tower,dragon,crimson_blades,cyan_blades,ivory_wings,climax}/0001..0031.png
  Fx/KillFx/{2,3,4,5}/0001..0031.png
  Fx/Celebrations/{3,4,5}/f_00001,f_00003,...,f_00061.png   (31 frames, step 2)
  Fx/BountyAura/blue_master/f_00001,f_00003,...,f_00061.png (31 frames, step 2)
  Audio/{murmur,applause,gasp,sigh}.wav
  Audio/{cheer_big,cheer_soft}_{0,1,2}.wav
  Music/{BP,Player,Enemy,Inner}.ogg   (.wav same name = optional fallback)
```

All reads go through `SafeModFile` (mod-folder containment + extension
allowlist). Missing assets make only that clip/cue/phase inert.

## Copy mapping (reference-mods/3840366469 → dist/GodfatherAIO/)

| Source | Destination |
|---|---|
| `Atmosphere/H3/<clip>/` | `Assets/Live/Fx/H3/<clip>/` |
| `KillFx/<2..5>/` | `Assets/Live/Fx/KillFx/<2..5>/` |
| `KillFx/Celebrations/<3..5>/` | `Assets/Live/Fx/Celebrations/<3..5>/` |
| `BountyAura/blue_master/` | `Assets/Live/Fx/BountyAura/blue_master/` |
| `Atmosphere/*.wav` | `Assets/Live/Audio/` |
| `Music/{BP,Player,Enemy,Inner}.ogg` | copy as-is → `Assets/Live/Music/{BP,Player,Enemy,Inner}.ogg` (~27.7 MB total) |
| `Atmosphere/CREDITS.txt` | `Assets/Live/Audio/CREDITS.txt` (keep with audio) |

Do **not** copy: the reference DLL, its danmaku/dialogue JSON, or its
localization files. Our lines are original (`LiveContentExpansion.cs` +
`data/live/content.zh-en.json`).

## Music: original OGG, allowlisted file:// load (approved 2026-12-09)

Ship the four original `.ogg` files as-is (~27.7 MB total: BP 14.0 MB,
Enemy 8.5 MB, Inner 2.8 MB, Player 2.4 MB) instead of WAV conversion
(257 MB at 44.1 kHz stereo, ~64 MB resampled mono). At runtime the
single allowlisted `UnityWebRequestMultimedia.GetAudioClip` call site in
`LiveAudio.cs` loads them via a `file://` URI obtained only from
`SafeModFile.TryGetFileUri`, which enforces mod-folder containment,
`.ogg`-only, and rejects http/https, absolute paths and `..` escapes.
No other UnityWebRequest use exists in the mod. Crowd audio remains
WAV decoded by our own `WavDecoder`.

Fallback: if an OGG is missing or fails to load, the same phase tries
`Assets/Live/Music/<phase>.wav` (packaging may include resampled WAVs
as belt-and-braces, at size cost); if neither works the phase is inert
and logged. Build integration (parent): copy the OGGs, drop the ffmpeg
conversion step, and add `UnityEngine.UnityWebRequestModule.dll` +
`UnityEngine.UnityWebRequestAudioModule.dll` references.

## Audio credits (from the reference package's CREDITS.txt)

- Crowd cheering — Gregor Quendel, CC BY 4.0
  (opengameart.org/content/free-crowd-cheering-sounds)
- Crowd gasp — Alexander / Orange Free Sounds, CC BY 4.0
  (orangefreesounds.com/crowd-gasp-sound-effect)
- Crowd sigh — Shane Vincent (ShangusBurger), CC0
  (freesound.org/people/ShangusBurger/sounds/764106)

Keep `CREDITS.txt` alongside the audio to honour CC BY attribution.
Music tracks have no credits in the reference package — personal use only,
replace before any sharing. FX frames likewise have no stated licence —
personal use only.

## Parent build integration checklist (build.sh not modified by Phase 4C)

1. Add to csc sources: `Blocks/Live/PostmatchEngine.cs`,
   `LiveContentExpansion.cs`, `FxManifest.cs`, `FxPlayer.cs`,
   `WavDecoder.cs`, `LiveAudio.cs`, `PostmatchPanel.cs`.
   (`LivePhase4SelfTests.cs` is test-only, like `LiveSelfTests.cs`.)
2. Add references: `UnityEngine.AudioModule.dll`,
   `UnityEngine.ImageConversionModule.dll`
   (FairyGUI + Newtonsoft.Json already referenced).
3. Copy assets per mapping above into `dist/GodfatherAIO/Assets/Live/`,
   copying music OGGs as-is (see above) + UnityWebRequest module references.

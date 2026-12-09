# Harmony — provenance

Approved by Li on 2026-12-10. Obtained from the official source
only; the Harmony DLL bundled in any reference mod was **not**
used or copied.

- **Project:** Harmony by Andreas Pardeike
  (https://github.com/pardeike/Harmony)
- **Pinned version:** v2.4.3 (release 2026-10-11)
- **Source checkout:** `src/` at tag `v2.4.3`,
  commit `b79f2f1ac971e5bc224cda3efedbbb4084efbfb6`
  (kept for audit; not shipped in the mod)
- **License:** MIT (`LICENSE-Harmony.txt` here; must ship with
  the DLL in the mod package)
- **Build from source:** not feasible in this environment — only
  a .NET runtime + Roslyn csc are available, no .NET SDK, and
  Harmony multi-targets with NuGet MonoMod dependencies. Official
  release DLL used instead, per task fallback.
- **Release asset:** `Harmony-Fat.2.4.3.0.zip`
  SHA-256 `2aad201cc048899e3e0d558cc08173d91cfa4b8a2d6d9a5231fca5c295081880`
  (Thin asset also fetched for comparison:
  `Harmony-Thin.2.4.3.0.zip`
  SHA-256 `4ab9e3b66586db1ca365c84eaba672b1ae2ae8aa8ff060d9aee939a0a1441f2f`;
  Thin requires external MonoMod assemblies, so Fat — MonoMod/
  Cecil merged into one DLL — is the right shape for a Unity mod.)
- **Chosen DLL:** `net472/0Harmony.dll` from the Fat asset,
  copied to `0Harmony.dll` here.
  - Size: 2,485,248 bytes
  - SHA-256: `8ac54fdf0fab257148d68bc744d67609b74554ee72a4f3452e32030eaad009c6`
  - net472 chosen for Unity Mono compatibility (game assemblies
    are .NET Framework-profile Unity Mono).
- **Network audit:** Harmony source (`src/Harmony`) contains no
  HttpClient/WebRequest/Socket/WebClient usage. The shipped DLL
  contains no HttpClient/Socket strings; the only URLs present
  are metadata (`RepositoryUrl`, a linker banner). One
  `WebRequest` string exists inside merged MonoMod/Cecil code;
  no network call site is reachable from Harmony's patching API
  as used here. Harmony does use reflection and runtime code
  generation — that is its purpose, quarantined to
  `Blocks/Compat/` in our code.

## Parent wiring (build.sh / script — not done here)

1. Compile reference: `/reference:$ROOT/third-party/harmony/0Harmony.dll`
2. Add sources: `Blocks/Compat/CompatBlock.cs`,
   `Blocks/Compat/ProofPatch.cs`
3. Package: copy `third-party/harmony/0Harmony.dll` and
   `LICENSE-Harmony.txt` to `dist/GodfatherAIO/Dll/GodfatherAio/`
   alongside `GodfatherAio.dll`, and add
   `"GodfatherAio\\0Harmony.dll"` to `mod.json` `dllPaths`
   **before** `GodfatherAio.dll` so Harmony loads first.
   (If the mod loader resolves same-folder dependencies
   automatically, the dllPaths entry may be unnecessary — verify
   in-game via the `[GodfatherAIO][Compat]` log lines; a missing
   Harmony assembly surfaces as a load failure, not a crash of
   other blocks, only if Compat is initialised last and guarded —
   parent should confirm load-order behaviour on first test.)
4. Script: `using GodfatherAio.Blocks.Compat;` and call
   `CompatBlock.OnModInit(context);` **after**
   `MatchAiBlock.OnModInit(context);` (Compat options register
   into the `Content.Compat` group MatchAI creates).
5. Source packaging: include `third-party/harmony/PROVENANCE.md`
   + `LICENSE-Harmony.txt`; exclude `src/` checkout and zips.

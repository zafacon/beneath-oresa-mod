# MelonLoader smoke test — 2026-12-05

Installed MelonLoader 0.7.3 x64 from the existing local package into the Steam game directory. Copied the existing Windows .NET 6.0.36 runtime from the Tower Dominion Proton prefix into Oresa's prefix (no game assemblies copied from Tower Dominion). Added an app-specific Wine version.dll native,builtin override to Oresa's prefix user.reg; original backed up under research/local/loader-backup. No Steam launch options or Proton version changed. This smoke test uses the actual Steam installation, not an isolated copy.

Runtime confirmed game version 1.1.5, Unity 2022.3.7f1, Proton 8.0, net6, metadata 29.1. First launch generated interop assemblies successfully. Build initially attempted before generation finished and failed; subsequent build succeeded with zero warnings/errors. Deployed only BeneathOresaMod.dll with game closed, then launched via Steam.

Mod v0.1.0: Harmony postfix on VersionNumber.Start appends a version suffix to the native TextMeshProUGUI field without replacing vanilla version. Idempotent suffix, exception logging. Runtime log:
- 07:08:38.771 1 Mod loaded.
- 07:08:43.114 Beneath Oresa Mod v0.1.0 initialized.
- 07:08:52.915 Version label verified: 1.1.5 | Oresa Mod v0.1.0

Visual legibility not independently verified; game left running for user inspection. Loader emits Class::Init substitute warning but the patch executed. No animation changes yet. No manual save/profile edits.

Build: dotnet build src/BeneathOresa.Mod/BeneathOresa.Mod.csproj -c Release
Deploy with game closed: copy bin/Release/net6.0/BeneathOresaMod.dll from project into game Mods. Remove this DLL with game closed to disable the mod; rename/remove installed version.dll with game closed to disable loader. Do not delete the Proton prefix.

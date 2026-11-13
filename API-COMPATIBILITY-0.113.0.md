# 0.113.0 API compatibility

This branch targets Slay the Spire 2 `0.113.0` and RitsuLib `0.6.11`.

The `beta/0.111.0` branch remains unchanged and is the preserved build for the
previous beta API. Do not install the two builds into the same mod directory.

## Build

Pass `Sts2Dir` to the `0.113.0` game directory and keep `RitsuLibAutoCopy=false`
when a shared RitsuLib installation is already present. The project exports the
PCK separately from the DLL so the old beta package is never overwritten.

## Verified changes

- Updated the NuGet reference and manifest dependency to RitsuLib `0.6.11`.
- Updated API calls for damage, death, max-health loss, character selection,
  deterministic shuffling, multiplayer scaling, and merchant card generation.
- Replaced the removed `SmithCount` path with the native 0.113.0 card selector,
  retaining Cun Guang Yin's two-card smith effect and native smith VFX state.
- Updated Qi Wall redirection to the 0.113.0 `DamageTargetData` route.
- Kept all 0.111.0 source/build artifacts in their separate worktree and
  preserved release binaries under `release-artifacts/preserved-0.111.0-*`.

The API checker resolves all registered RitsuLib patch targets against the
0.113.0 game assembly. It is a load-time check, not a substitute for an actual
single-player or multiplayer run.

```powershell
dotnet build -c Release -p:Sts2Dir="<0.113.0 game directory>" `
  -p:ModDeployDir="<separate output directory>" -p:RitsuLibAutoCopy=false
dotnet run --project tools/ApiCompatibilityCheck `
  -p:Sts2Dir="<0.113.0 game directory>" -- `
  .godot/mono/temp/bin/Release/GuZhenRen.dll `
  "<0.113.0 game directory>/data_sts2_windows_x86_64" `
  "$env:USERPROFILE/.nuget/packages/sts2.ritsulib/0.6.11/lib/net9.0"
```

Run the checker with .NET 9, or set `DOTNET_ROLL_FORWARD=Major` when only a
newer runtime is installed. `tools/check_pack.gd` additionally checks the
exported PCK's localizations and representative imported textures.

Manual regression testing remains required: single-player and host/client
opening choices; Cun Guang Yin with 0/1/2+ upgradeable cards and cancellation;
Xian Gu Can Hai smith charges; merchant pools; Love Gu max-health loss;
Qi Wall damage/debuff/kill redirection; Duke Long's transition and victory;
and Chun Qiu Chan save rewind.

# 0.114.0 API compatibility

This branch targets Slay the Spire 2 `0.114.0` while keeping the mod version at
`0.8.2`.

## Migrated APIs

- Updated every `CardModel.UpgradeInternal()` call to pass the new `silent`
  argument explicitly.
- Replaced the Ben Ming Gu rank-floor downgrade with
  `RemoveAllUpgradesInternal()` so it retains the old clear-all-upgrades
  behavior before restoring the aperture rank floor.
- Updated the game-version manifest and update-check route to `0.114.0`.

## Validation

The project builds against the `0.114.0` game assembly with RitsuLib `0.6.16`
and its `0.114.0` compatibility runtime. The API migration scan found no use of the
other removed high-risk APIs documented for the `0.113.0` to `0.114.0`
transition.

# Bundled reference data

These are offline snapshots shipped beside the application. The application does not fetch updates or make network connections at runtime. Refresh the snapshots manually during development when updating the app.

## Joystick Gobloon

- Source: https://github.com/h0useRus/JoystickGobloon/tree/main/plugins/devices
- Source commit: `cb1a9059d5387257d1fe6e29b6122d8080e6134a`
- Snapshot date: 2026-11-30
- Contents: `src/DeviceInspector/Assets/DeviceCatalog/index.gob` and every profile file beneath that directory (64 device records, 135 files, 22,080,921 bytes packaged).
- The profile's `credit` field is retained and shown in the application. Product imagery may have rights and permissions stated by the individual credit; those credits are not replaced by the repository license.
- Repository license: see [JoystickGobloon-LICENSE.txt](JoystickGobloon-LICENSE.txt).

## SDL_GameControllerDB

- Source: https://github.com/mdqinc/SDL_GameControllerDB
- Source commit: `01af257a606ebec9b932f274129c383873bbda67`
- Snapshot date: 2026-11-30
- Contents: `src/DeviceInspector/Assets/ReferenceData/gamecontrollerdb.txt` (2,299 non-empty mapping rows; 618,377 bytes at snapshot time).
- License: zlib; see [SDL-GameControllerDB-LICENSE.txt](SDL-GameControllerDB-LICENSE.txt).

These snapshots cover records present in their respective upstream catalogs, not every device in existence. A later application release can include newer snapshots.

The device layouts are community references and may not match a device's firmware or configuration. Product-image credits are preserved in each profile and shown by the app. Credits do not themselves grant image redistribution rights; see the root [`THIRD_PARTY_NOTICES.md`](../../../../THIRD_PARTY_NOTICES.md) for the current image-rights review and release guidance.

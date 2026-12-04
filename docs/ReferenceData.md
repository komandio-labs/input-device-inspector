# Reference data and image rights

The app ships offline snapshots of Joystick Gobloon and SDL_GameControllerDB. Their source commits, snapshot dates, license notices, and credits are listed in the root [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md). The per-source notices are also shipped beside the app under `src/DeviceInspector/Assets/ReferenceData/`.

The generated [bundled device reference list](SupportedDevices.md) enumerates Joystick Gobloon catalog records, marks which records currently load as built-in profiles, and lists SDL gamepad mapping names. After updating either snapshot, regenerate the list with `pwsh -NoProfile -File scripts/Update-SupportedDevices.ps1` from the repository root and commit the updated output with the data.

Joystick Gobloon profile metadata carries a credit for each device image; the app keeps and displays that credit. A credit is attribution, not by itself a redistribution license. The current catalog explicitly says its VKB-Sim product images are used with permission. For Logitech, Honeycomb, VIRPIL, and MOZA images, the metadata names the copyright owner but does not record an explicit permission grant. Confirm their redistribution rights before publishing a release containing the full image catalog, or remove/replace images whose rights are not confirmed.

The profiles are community-maintained and may not match a device's firmware or configuration. They are not manufacturer-approved specifications, and the app makes no accuracy guarantee or endorsement claim.

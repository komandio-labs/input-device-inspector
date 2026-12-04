# Reference data and image rights

The app ships offline snapshots of Joystick Gobloon and SDL_GameControllerDB. Their source commits, snapshot dates, license notices, and credits are listed in the root [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md). The per-source notices are also shipped beside the app under `src/DeviceInspector/Assets/ReferenceData/`.

The generated [bundled device reference list](SupportedDevices.md) enumerates Joystick Gobloon catalog records, marks which records currently load as built-in profiles, and lists SDL gamepad mapping names. After updating either snapshot, regenerate the list with `pwsh -NoProfile -File scripts/Update-SupportedDevices.ps1` from the repository root and commit the updated output with the data.

Joystick Gobloon profile metadata carries a credit for each device image; the app keeps and displays that credit. The complete catalog snapshot is redistributed from the MIT-licensed upstream repository, and its MIT license notice is included with the app. The catalog explicitly credits VKB-Sim images as used with permission; Logitech, Honeycomb, VIRPIL, and MOZA images retain their copyright credits. Product names and credits do not imply manufacturer approval or endorsement.

The profiles are community-maintained and may not match a device's firmware or configuration. They are not manufacturer-approved specifications, and the app makes no accuracy guarantee or endorsement claim.

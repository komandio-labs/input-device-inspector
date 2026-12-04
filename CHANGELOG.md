# Changelog

Notable changes to Input Device Inspector are recorded here.

## [0.1.0] - 2026-12-04

Initial public release.

### Included

- Standalone Windows WPF diagnostics for DirectInput and Windows.Gaming.Input controllers, with local HID and Plug and Play inventory.
- Offline bundled Joystick Gobloon model references and SDL gamepad labels; 4 Gobloon records contain mapped controls in this snapshot, and the application makes no internet connections at runtime.
- Live button, axis, axis-pair, and POV monitoring, with axis channels matched by HID usage and per-axis display inversion saved in custom profiles and diagnostic reports.
- Guided verification and discovery tour for buttons, axes, and POV controls.
- Local custom profiles with recorded button, axis, and hat mappings, plus support-package export for review and sharing.
- Plug-and-play device detection, singleton application behavior, a Kontrol-styled interface with larger text, and shortcuts to local profiles and rolling technical logs.
- Locally retained technical logs for startup, scans, profile/report operations, and runtime errors; log files rotate at 2 MB and retain the 10 newest files.
- Disconnect handling that clears lost DirectInput selections and removes disconnected devices from the list; device scans keep an existing live session active unless Windows reports a removal.
- Single-file, self-contained Windows x64 release packaging through GitHub Actions when a version tag on `main` is pushed.

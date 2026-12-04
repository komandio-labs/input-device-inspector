# Changelog

Notable changes to Input Device Inspector are recorded here.

## [0.1.0] - 2026-12-04

Initial public release.

### Included

- Standalone Windows WPF diagnostics for DirectInput and Windows.Gaming.Input controllers, with local HID and Plug and Play inventory.
- Offline bundled reference data for supported joystick layouts and gamepad labels; the application makes no internet connections at runtime.
- Live button, axis, axis-pair, and POV monitoring, with a guided verification and discovery tour.
- Local custom profiles with recorded button, axis, and hat mappings, plus support-package export for review and sharing.
- Plug-and-play device detection, singleton application behavior, and a Kontrol-styled interface.
- Windows x64 release packaging through GitHub Actions when a version tag on `main` is pushed.

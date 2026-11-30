# Kontrol Device Inspector

Kontrol Device Inspector is a read-only Windows utility for collecting controller diagnostics. It uses the same SharpDX DirectInput family as Kontrol and adds Windows HID Plug and Play inventory so maintainers can compare the API layers.

The interface follows Kontrol's dark color palette, Inter typography, spacing, and control styling while keeping the diagnostic tool standalone.

## Device layout references

The Overview lists the buttons, axes, and POV/hat objects that Windows DirectInput actually enumerates for the selected device, including axis names/usages where available. It uses a bundled snapshot of [Joystick Gobloon](https://github.com/h0useRus/JoystickGobloon) community joystick pictures and layout callouts, matched against USB vendor/product IDs and the reported device name. The app checks bundled profile files against their published SHA-256 hashes. Profile credits appear in the Overview.

The layout picture and input labels are reference data. Custom firmware, device modes, and user configuration can change how controls are routed. Markers light up with current input activity; the guided check records catalog-mapped inputs observed during that session. Neither the profile nor an idle DirectInput button slot proves the exact physical controls present on a unit. If no profile matches, the tool falls back to the live Windows inventory.

The separate [SDL_GameControllerDB](https://github.com/mdqinc/SDL_GameControllerDB) remains a bundled reference for standard gamepad labels. It is not used to infer joystick physical layouts. Since SDL and DirectInput can enumerate controls in different orders, its labels are also shown as a reference only. Both reference catalogs ship with the app; it makes no internet connections at runtime. Their snapshots and licenses are documented in [Assets/ReferenceData/README.md](Assets/ReferenceData/README.md).

## Run

From this repository root:

```powershell
dotnet run
```

Or build a Debug executable with:

```powershell
dotnet build
```

The executable is written under `bin/Debug/net10.0-windows/`.

For repeatable local collection, the app accepts `--report-out <path>`. It keeps the window visible, writes a report after the initial scan, then updates that archive when a guided check is stopped. For example:

```powershell
dotnet run -- --report-out VKB-report.zip
```

The automatic report starts with a baseline snapshot. Complete and stop the guided check to add observed axis ranges and button/hat transitions to that same archive.

## Collect a report

1. Connect the controller, open the tool, and select it in **Connected Controllers**.
2. Check the API slot counts and live state. Button slots are not assumed to be physical buttons; press a control and watch which index changes.
3. Release controls, select **Start guided check**, then press each button once, move every axis to both ends and back, and rotate each selector through all positions. A control already active at the start is saved as baseline state.
4. Select **Stop check**, then **Review and save report…**. Review the summary and choose a location for the ZIP.
5. Attach the ZIP to the support conversation. The tool does not upload it.

## Report contents

- `diagnostic-report.json`: Windows/runtime and DirectInput library versions; inventory of all attached DirectInput device classes; selected game controller identity, every readable device property and capability, every enumerated object and its readable properties (including axis ranges, granularity, dead zone and saturation), supported force-feedback effects and state, latest joystick state fields, HID PnP inventory, parsed HID report capability summaries, errors, and capture baseline.
- `input-events.csv`: timestamped button press/release, axis movement, POV changes, and DirectInput buffered events.
- `directinput-buffered-events.csv`: DirectInput's buffered offset/value changes with object names, timestamps and sequence numbers. This catches short presses and changes to custom objects that can happen between current-state polls.
- `input-snapshots.jsonl`: periodic DirectInput state samples, including the standard button/axis/POV arrays and all values exposed by SharpDX's joystick-state type.
- `README.txt`: archive index and collection notes.

The JSON also summarizes each standard axis's baseline, final value, observed minimum and maximum, midpoint of the observed span, configured-range position percentage, observed-range coverage percentage, DirectInput range and usage. Move each axis slowly through both extremes during the guided check for useful observed ranges. The report records numeric values; it cannot label a numeric direction as physical left/right/up/down without an explicitly labeled movement step. Extra DirectInput objects are fully listed even if the standard joystick-state structure has no corresponding live value field for them.

When a controller is selected, the tool requests a 512-event DirectInput buffer for its own application instance. It is temporary and is not saved as a device setting. If the driver refuses the buffer or buffered reads fail, the report records that and the ordinary state samples remain available.

Keyboard and pointer devices are inventoried but never acquired and their input is never captured. For each enumerated game controller, the report includes all objects DirectInput exposes, regardless of whether they are buttons, axes, POVs, or other object types. Property queries that a driver does not support are recorded with the error instead of being silently skipped.

Windows HID and DirectInput interface paths have instance-specific portions redacted. The archive includes connected device names, user-assigned DirectInput aliases, and hardware IDs, which can identify a device or user setup; review the report before sharing it.

This version parses HID report capabilities through Windows `HidP_GetCaps` and records usage, report lengths, and input button/value capability counts. It does not include raw descriptor bytes or individual raw HID input reports. This is separate from DirectInput's richer object/property inventory and live state capture.



# Input Device Inspector

Kontrol Device Inspector is a read-only Windows utility for collecting controller diagnostics. It uses the same SharpDX DirectInput family as Kontrol and adds Windows HID Plug and Play inventory so maintainers can compare the API layers.

The interface follows Kontrol's dark color palette, Inter typography, spacing, and control styling while keeping the diagnostic tool standalone.

## Device layout references

The Overview lists the buttons, axes, and POV/hat objects that Windows DirectInput actually enumerates for the selected device, including axis names/usages where available. It uses a bundled snapshot of [Joystick Gobloon](https://github.com/h0useRus/JoystickGobloon) community joystick references, matched against USB vendor/product IDs and the reported device name. Only catalog entries with control callouts are loaded as built-in profiles; reference-only entries fall back to the live Windows inventory. The app checks bundled profile files against their published SHA-256 hashes. Profile credits appear in the Overview. See the [bundled device reference list](docs/SupportedDevices.md) for the per-model status.

The layout picture and input labels are reference data. Custom firmware, device modes, and user configuration can change how controls are routed. Markers light up with current input activity; the guided check records catalog-mapped inputs observed during that session. Neither the profile nor an idle DirectInput button slot proves the exact physical controls present on a unit. If no profile matches, the tool falls back to the live Windows inventory.

The separate [SDL_GameControllerDB](https://github.com/mdqinc/SDL_GameControllerDB) remains a bundled reference for standard gamepad labels. It is not used to infer joystick physical layouts. Since SDL and DirectInput can enumerate controls in different orders, its labels are also shown as a reference only. Both reference catalogs ship inside the app; it makes no internet connections at runtime. See the generated [bundled device reference list](docs/SupportedDevices.md), [third-party notices](THIRD_PARTY_NOTICES.md), and the [reference-data guide](docs/ReferenceData.md) for inventory, licenses, credits, and limitations.

## Create a profile for an unsupported device

When no bundled or local profile matches, select **Create profile**. Counts are optional: by default, the guided tour discovers unique button, axis, and POV inputs as the user operates each physical control. Users who already know the counts can enter them and get a checklist with one task per expected control. A discovered count is based on unique input mappings and becomes a confirmed inventory only after the user says the tour covered every physical control. A POV hat is discovered as one switch; a hat implemented as directional buttons appears as button inputs and needs review in the profile editor.

The guided tour presents observed inputs and evidence. Press and release each button, move each analog control from neutral/rest to both ends and back, and visit every hat position. New mappings appear in the checklist. In discovery mode, finish every listed mapping and select **Finish control discovery** to review and confirm the detected totals. Stop and resume without losing the checklist. Select **Save profile draft** to name and review the controls. You can save an incomplete profile, but its gaps and coverage status remain explicit.

Saving creates a version 1 JSON profile in `%LOCALAPPDATA%\DeviceInspector\profiles`; it is used locally on later scans and never sent over the network. Per-axis **Invert** choices are saved in custom profiles and restored on later launches. A matched custom profile is shown in the Overview and its mapped inputs replace the generic button matrix. Use **Export support** to create a `.kprofile` package with the custom profile, per-control evidence, and diagnostic report. Review the package and share it yourself; the app does not upload it.

For a recognized device, select **Start optional verification** to check the controls listed by its matched bundled profile. Leave sticks centered and triggers at rest before recording. The report records each DirectInput axis range when available, starting position, sampled minimum and maximum, coverage percentage, and an evidence-based candidate classification: centered/bipolar, one-sided/rest near minimum or maximum, or inconclusive. Windows.Gaming.Input axes use its normalized 0–1 scale. These classifications are estimates from the starting position and observed sweep, not hardware-declared semantics. The tour is optional and does not change the joystick or profile.

All app prompts, confirmations, and save dialogs use centered WPF-UI windows. The report save window lets users pick Documents or Desktop, or enter an existing folder path; no native file picker or message box is opened.

Select **Export support** to create a `.kprofile` package containing the custom profile and a diagnostic report. Review the package before sharing it. `profile.json` is a portable versioned data file intended for later import by Kontrol; the inspector does not upload profiles or reports. To add a profile to the bundled catalog for all users, review the exported profile and integrate it into a future offline catalog release.

## Run

From this repository root:

```powershell
dotnet run --project src/DeviceInspector/DeviceInspector.csproj
```

Or build a Debug executable with:

```powershell
dotnet build src/InputDeviceInspector.slnx
```

The executable is written under `src/DeviceInspector/bin/Debug/net10.0-windows/`.

For repeatable local collection, the app accepts `--report-out <path>`. It keeps the window visible, writes a report after the initial scan, then updates that archive when a guided check is stopped. For example:

```powershell
dotnet run --project src/DeviceInspector/DeviceInspector.csproj -- --report-out VKB-report.zip
```

The automatic report starts with a baseline snapshot. Complete and stop the guided check to add observed axis ranges and button/hat transitions to that same archive.

## Releases

The app version is set in the project file and mirrored in [CHANGELOG.md](CHANGELOG.md). GitHub Actions builds pull requests and `main`, and publishes one self-contained Windows x64 executable when an annotated `v*` tag pointing to `main` is pushed. Users download the `.exe` and double-click it without installing the .NET runtime. See [the release instructions](docs/RELEASING.md) for the initial `v0.1.0` release and future version tags.

## Local technical logs

The app stores its local data under `%LOCALAPPDATA%\DeviceInspector`. Rolling diagnostic logs are in the `logs` subfolder; custom profiles are in `profiles`. Select the document icon beside the profile-folder shortcut to open the logs folder. Logs rotate at 2 MB and keep the 10 most recent files. They record startup, device scan, profile, report, and runtime errors, but do not record live button or axis values. Logs remain local; review them before sharing. On first launch after this change, existing data is moved from `%LOCALAPPDATA%\Kontrol\device-inspector` when present.

## Repository layout

- `src/DeviceInspector/Views` — WPF windows and their XAML.
- `src/DeviceInspector/Models` — profile and guided-input models.
- `src/DeviceInspector/Services` — device enumeration, bundled catalogs, and profile persistence.
- `src/DeviceInspector/Assets` — offline reference data and fonts.
- `src/DeviceInspector/Themes` — shared Kontrol theme resources.
- `docs` — design notes and project documentation.

See [the architecture and development guide](docs/Architecture.md) and [the profile format guide](docs/ProfileFormat.md).

## Collect a report

1. Connect the controller and open the tool. New and removed controllers are detected automatically; select the device in **Connected Controllers**.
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

The JSON also summarizes each axis's baseline, final value, observed minimum and maximum, midpoint of the observed span, configured-range position percentage, observed-range coverage, range source, and estimated centered/one-sided behavior. Move each axis slowly through both extremes during the guided check. The report records numeric direction only; it cannot label it physical left/right/up/down without an explicitly labeled movement step. Extra DirectInput objects are fully listed even if the standard joystick-state structure has no corresponding live value field for them.

When a controller is selected, the tool requests a 512-event DirectInput buffer for its own application instance. It is temporary and is not saved as a device setting. If the driver refuses the buffer or buffered reads fail, the report records that and the ordinary state samples remain available.

Keyboard and pointer devices are inventoried but never acquired and their input is never captured. For each enumerated game controller, the report includes all objects DirectInput exposes, regardless of whether they are buttons, axes, POVs, or other object types. Property queries that a driver does not support are recorded with the error instead of being silently skipped.

Windows HID and DirectInput interface paths have instance-specific portions redacted. The archive includes connected device names, user-assigned DirectInput aliases, and hardware IDs, which can identify a device or user setup; review the report before sharing it.

This version parses HID report capabilities through Windows `HidP_GetCaps` and records usage, report lengths, and input button/value capability counts. It does not include raw descriptor bytes or individual raw HID input reports. This is separate from DirectInput's richer object/property inventory and live state capture.



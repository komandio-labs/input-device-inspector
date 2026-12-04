# Architecture and development

## Project structure

`src/InputDeviceInspector.slnx` is the solution. The standalone Windows WPF app lives in `src/DeviceInspector`.

- `Views/` contains WPF windows and XAML, including `App.xaml` and the main window.
- `Models/` contains guided discovery models.
- `Services/` contains DirectInput and HID enumeration, offline catalogs, and local profile storage.
- `Assets/` contains bundled offline controller references and fonts.
- `Themes/` contains shared WPF resource dictionaries.
- `docs/` contains user and contributor documentation; design sketches are under `docs/design/`.

## Build and launch

Use the .NET 10 SDK on Windows with the Windows desktop targeting pack installed.

```powershell
dotnet build src/InputDeviceInspector.slnx
dotnet run --project src/DeviceInspector/DeviceInspector.csproj
```

The app is offline at runtime. Device scans and input sampling run outside the WPF UI thread. Device arrival and removal notifications schedule a debounced rescan.

## Data boundaries

Bundled model references are read from `Assets/`; user-created profiles are saved under `%LOCALAPPDATA%/DeviceInspector/profiles`, with rolling logs under `%LOCALAPPDATA%/DeviceInspector/logs`. The Profiles and Logs buttons open their respective directories. On startup, data from the former `%LOCALAPPDATA%/Kontrol/device-inspector` location is moved to the standalone app-data root. The app does not upload diagnostics or profile data. Users explicitly export a support package when they choose to share it.

The technical details and support report retain API-level information such as DirectInput objects and state values. The overview focuses on mapped or user-recorded physical controls.

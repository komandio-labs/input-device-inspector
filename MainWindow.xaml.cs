using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Collections;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using SharpDX.DirectInput;
using Windows.Gaming.Input;

namespace Kontrol.DeviceInspector;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private const int DirectInputBufferSize = 512;
    private readonly ObservableCollection<DeviceEntry> _devices = [];
    private readonly ObservableCollection<ButtonIndicator> _buttonIndicators = [];
    private readonly ObservableCollection<AxisMonitorViewModel> _axisMonitors = [];
    private readonly ObservableCollection<PovMonitorViewModel> _povMonitors = [];
    private string? _povMonitorKind;
    private readonly ObservableCollection<string> _visibleEvents = [];
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly SemaphoreSlim _deviceIoGate = new(1, 1);
    private DirectInput? _directInput;
    private Joystick? _joystick;
    private RawGameController? _rawGameController;
    private DeviceEntry? _selectedDevice;
    private DeviceEntry? _sessionDevice;
    private CaptureSession? _capture;
    private InputSnapshot? _lastSnapshot;
    private List<DirectInputDeviceInventory> _directInputInventory = [];
    private bool _isRefreshing;
    private bool _bufferReadErrorReported;
    private int _activeBackgroundOperations;
    private int _activityHideVersion;
    private DateTime _backgroundActivityStartedUtc;
    private string? _reportOutputPath;
    private ControllerCatalogSnapshot _controllerCatalog = new([], null, "Not loaded; opens when Technical details is selected");
    private Task<ControllerCatalogSnapshot>? _controllerCatalogTask;
    private DateTime _startupWorkDeferredUntilUtc;
    private JoystickLayoutProfile? _joystickLayoutProfile;
    private readonly List<(JoystickLayoutControl Control, Border Marker)> _layoutMarkers = [];
    private readonly HashSet<string> _observedLayoutInputs = new(StringComparer.OrdinalIgnoreCase);
    private InputSnapshot? _deviceBaseline;

    public MainWindow()
    {
        InitializeComponent();
        _reportOutputPath = GetReportOutputPath(Environment.GetCommandLineArgs());
        DeviceList.ItemsSource = _devices;
        ButtonGrid.ItemsSource = _buttonIndicators;
        AxisMonitorList.ItemsSource = _axisMonitors;
        PovMonitorList.ItemsSource = _povMonitors;
        EventList.ItemsSource = _visibleEvents;
        _pollTimer.Tick += PollTimer_Tick;
        Loaded += async (_, _) =>
        {
            _startupWorkDeferredUntilUtc = DateTime.UtcNow.AddSeconds(2);
            await RefreshDevicesAsync();
        };
        Closed += async (_, _) => await DisposeSelectedDeviceAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshDevicesAsync();

    private async Task RefreshDevicesAsync()
    {
        if (_isRefreshing) return;
        _isRefreshing = true;
        int selectionVersion = Volatile.Read(ref _selectionVersion);
        DateTime scanIndicatorStartedUtc = DateTime.UtcNow;
        _pollTimer.Stop();
        BeginBackgroundActivity("Starting device scan…");
        RefreshButton.IsEnabled = false;
        DeviceCountText.Text = "Scanning…";
        FooterStatusText.Text = "Reading attached controller information…";
        try
        {
            // Let WPF lay out and paint the busy state before enumeration starts.
            await Dispatcher.Yield(DispatcherPriority.Render);
            IProgress<string> progress = new Progress<string>(ReportBackgroundActivity);
            var result = await Task.Run(() =>
            {
                ThreadPriority originalPriority = Thread.CurrentThread.Priority;
                try
                {
                    Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
                    return EnumerateDevices(progress);
                }
                finally { Thread.CurrentThread.Priority = originalPriority; }
            });
            ReportBackgroundActivity("Updating controller list…");
            _directInputInventory = result.DirectInputDevices;
            _devices.Clear();
            foreach (var device in result.Devices) _devices.Add(device);
            DeviceCountText.Text = _devices.Count == 0 ? "0 found" : $"{_devices.Count} found";
            FooterStatusText.Text = result.Errors.Count == 0
                ? $"Scan finished at {DateTime.Now:T}. Select a controller to see its live state."
                : $"Scan finished with {result.Errors.Count} collection warning(s). See technical details.";
            if (_devices.Count > 0) DeviceList.SelectedIndex = 0;
            else await ClearDeviceViewAsync();
            await SaveAutomaticReportIfRequestedAsync();
        }
        catch (Exception ex)
        {
            DeviceCountText.Text = "Device scan failed";
            FooterStatusText.Text = $"Could not enumerate devices: {ex.Message}";
            MessageBox.Show(this, $"Kontrol Device Inspector could not enumerate the attached controllers.\n\n{ex.Message}", "Device scan failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            TimeSpan indicatorRemainder = TimeSpan.FromMilliseconds(1200) - (DateTime.UtcNow - scanIndicatorStartedUtc);
            if (indicatorRemainder > TimeSpan.Zero) await Task.Delay(indicatorRemainder);
            EndBackgroundActivity();
            RefreshButton.IsEnabled = true;
            _isRefreshing = false;
            if (ReferenceEquals(_sessionDevice, _selectedDevice))
                StartPollingForSelectedDevice();
        }
    }

    private void StartPollingForSelectedDevice()
    {
        if (!_isRefreshing && ReferenceEquals(_sessionDevice, _selectedDevice) &&
            _selectedDevice is not null && (_joystick is not null || _rawGameController is not null))
        {
            _pollTimer.Start();
            PollingStatusText.Text = "●  60 HZ · RUNNING";
            PollingStatusText.ToolTip = "Live input sampling continues at approximately 60 Hz while this device is selected, including when the window is unfocused. Samples stay local and are saved only if you export a diagnostic report.";
        }
    }

    private void BeginBackgroundActivity(string status)
    {
        if (_activeBackgroundOperations == 0) _backgroundActivityStartedUtc = DateTime.UtcNow;
        _activeBackgroundOperations++;
        _activityHideVersion++;
        ReportBackgroundActivity(status);
    }

    private void ReportBackgroundActivity(string status)
    {
        if (_activeBackgroundOperations == 0) return;
        ScanStageText.Text = status;
        ScanStageText.Visibility = Visibility.Visible;
        ScanProgressBar.Visibility = Visibility.Visible;
    }

    private void EndBackgroundActivity()
    {
        _activeBackgroundOperations = Math.Max(0, _activeBackgroundOperations - 1);
        if (_activeBackgroundOperations != 0) return;
        int hideVersion = ++_activityHideVersion;
        ScanStageText.Text = "Scan complete.";
        TimeSpan minimumVisible = TimeSpan.FromMilliseconds(1200);
        TimeSpan remaining = minimumVisible - (DateTime.UtcNow - _backgroundActivityStartedUtc);
        _ = HideBackgroundActivityAsync(hideVersion, remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
    }

    private async Task HideBackgroundActivityAsync(int hideVersion, TimeSpan delay)
    {
        await Task.Delay(delay);
        if (_activeBackgroundOperations != 0 || hideVersion != _activityHideVersion) return;
        ScanStageText.Visibility = Visibility.Collapsed;
        ScanProgressBar.Visibility = Visibility.Collapsed;
    }

    private static EnumerationResult EnumerateDevices(IProgress<string>? progress = null)
    {
        var devices = new List<DeviceEntry>();
        var errors = new List<string>();
        progress?.Report("Reading connected HID device names…");
        List<PnpDeviceInfo> hidDevices;
        try { hidDevices = ReadHidDevices(); }
        catch (Exception ex) { hidDevices = []; errors.Add($"Windows HID device enumeration failed: {ex.GetType().Name}: {ex.Message}"); }
        List<HidReportInfo> hidInterfaces = [];

        progress?.Report("Enumerating DirectInput devices…");
        using var directInput = new DirectInput();
        var directInputInventory = new List<DirectInputDeviceInventory>();
        foreach (var instance in directInput.GetDevices(DeviceClass.All, DeviceEnumerationFlags.AttachedOnly))
        {
            try
            {
                directInputInventory.Add(new DirectInputDeviceInventory
                {
                    Name = instance.InstanceName,
                    ProductName = instance.ProductName,
                    InstanceGuid = instance.InstanceGuid.ToString(),
                    ProductGuid = instance.ProductGuid.ToString(),
                    DeviceClass = instance.Type.ToString(),
                    DeviceSubtype = instance.Subtype,
                    IsHidDevice = instance.IsHumanInterfaceDevice
                });
            }
            catch (Exception ex) { errors.Add($"Could not read DirectInput enumeration details for {instance.InstanceName}: {ex.GetType().Name}: {ex.Message}"); }
        }

        var gameControllers = directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly).ToList();
        progress?.Report($"Inspecting {gameControllers.Count} DirectInput controller(s)…");
        foreach (var instance in gameControllers)
        {
            try
            {
                using var joystick = new Joystick(directInput, instance.InstanceGuid);
                var caps = joystick.Capabilities;
                var detailedInventory = InspectDirectInputDevice(joystick, instance, includeExtendedProperties: false);
                int buttonObjectCount = detailedInventory.Objects.Count(item => item.InputCategory == "Button");
                int axisObjectCount = detailedInventory.Objects.Count(item => item.InputCategory == "Axis");
                int hatObjectCount = detailedInventory.Objects.Count(item => item.InputCategory == "POV");
                int inventoryIndex = directInputInventory.FindIndex(item => string.Equals(item.InstanceGuid, instance.InstanceGuid.ToString(), StringComparison.OrdinalIgnoreCase));
                if (inventoryIndex >= 0) directInputInventory[inventoryIndex] = detailedInventory;
                else directInputInventory.Add(detailedInventory);
                var entry = new DeviceEntry
                {
                    Name = string.IsNullOrWhiteSpace(instance.InstanceName) ? "Unnamed controller" : instance.InstanceName,
                    ApiLabel = "DirectInput · " + ShortGuid(instance.InstanceGuid),
                    InstanceGuid = instance.InstanceGuid.ToString(),
                    ProductGuid = instance.ProductGuid.ToString(),
                    DirectInputVendorId = ProductGuidVendorId(instance.ProductGuid),
                    DirectInputProductId = ProductGuidProductId(instance.ProductGuid),
                    HardwareVendorId = ProductGuidVendorId(instance.ProductGuid),
                    HardwareProductId = ProductGuidProductId(instance.ProductGuid),
                    ProductName = instance.ProductName,
                    RawCapabilityButtonCount = caps.ButtonCount,
                    ReportedButtonCount = caps.ButtonCount,
                    ReportedAxisCount = caps.AxeCount,
                    ReportedSwitchCount = caps.PovCount,
                    CapabilityFlags = caps.Flags.ToString(),
                    CapabilityDeviceType = caps.Type.ToString(),
                    CapabilitySubtype = caps.Subtype,
                    IsHidDevice = caps.IsHumanInterfaceDevice,
                    CapabilityValues = detailedInventory.Capabilities,
                    DeviceInformation = detailedInventory.DeviceInformation,
                    DeviceProperties = detailedInventory.DeviceProperties,
                    ForceFeedbackEffects = detailedInventory.ForceFeedbackEffects,
                    ForceFeedbackEffectError = detailedInventory.ForceFeedbackEffectError,
                    ButtonObjectCount = buttonObjectCount,
                    AxisCount = caps.AxeCount,
                    AxisObjectCount = axisObjectCount,
                    PovCount = caps.PovCount,
                    HatObjectCount = hatObjectCount,
                    Objects = detailedInventory.Objects,
                    HidDevices = MatchingHidDevices(hidDevices, ProductGuidVendorId(instance.ProductGuid), ProductGuidProductId(instance.ProductGuid)),
                    EnumerationErrors = errors,
                    ButtonCountDetail = $"DirectInput capability: {caps.ButtonCount}; enumerated button objects: {buttonObjectCount}",
                    AxisCountDetail = $"Capabilities: {caps.AxeCount}; enumerated axis objects: {axisObjectCount}",
                    HatCountDetail = $"Capabilities: {caps.PovCount}; enumerated POV objects: {hatObjectCount}"
                };
                devices.Add(entry);
            }
            catch (Exception ex)
            {
                errors.Add($"Could not inspect {instance.InstanceName} ({instance.InstanceGuid}): {ex.GetType().Name}: {ex.Message}");
            }
        }
        try
        {
            progress?.Report("Checking Windows generic controller devices…");
            var rawControllerOccurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var controller in RawGameController.RawGameControllers)
            {
                string id = controller.NonRoamableId;
                if (devices.Any(device => device.Provider == "Windows.Gaming.Input" && device.RawGameControllerId == id)) continue;
                string vendorId = controller.HardwareVendorId.ToString("X4");
                string productId = controller.HardwareProductId.ToString("X4");
                string displayName = string.IsNullOrWhiteSpace(controller.DisplayName) ? "Unnamed controller" : controller.DisplayName;
                string hardwareKey = $"{vendorId}:{productId}";
                int rawOccurrence = rawControllerOccurrences.GetValueOrDefault(hardwareKey) + 1;
                rawControllerOccurrences[hardwareKey] = rawOccurrence;
                int directInputOccurrenceCount = devices.Count(device => device.Provider == "DirectInput" &&
                    device.HardwareVendorId.Equals(vendorId, StringComparison.OrdinalIgnoreCase) &&
                    device.HardwareProductId.Equals(productId, StringComparison.OrdinalIgnoreCase));
                if (rawOccurrence <= directInputOccurrenceCount) continue;
                devices.Add(new DeviceEntry
                {
                    Name = displayName,
                    ProductName = controller.DisplayName,
                    ApiLabel = "Windows.Gaming.Input · raw controller",
                    Provider = "Windows.Gaming.Input",
                    RawGameControllerId = id,
                    HardwareVendorId = vendorId,
                    HardwareProductId = productId,
                    ReportedButtonCount = (int)controller.ButtonCount,
                    ReportedAxisCount = (int)controller.AxisCount,
                    ReportedSwitchCount = (int)controller.SwitchCount,
                    ButtonCountDetail = $"Windows.Gaming.Input reports {controller.ButtonCount} buttons",
                    AxisCountDetail = $"Windows.Gaming.Input reports {controller.AxisCount} axes",
                    HatCountDetail = $"Windows.Gaming.Input reports {controller.SwitchCount} switches",
                    HidDevices = MatchingHidDevices(hidDevices, vendorId, productId),
                    EnumerationErrors = errors
                });
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Windows.Gaming.Input enumeration unavailable: {ex.GetType().Name}: {ex.Message}");
        }
        var controllerHardwareIds = devices
            .Where(device => !string.IsNullOrWhiteSpace(device.HardwareVendorId) && !string.IsNullOrWhiteSpace(device.HardwareProductId))
            .Select(device => $"{device.HardwareVendorId}:{device.HardwareProductId}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        progress?.Report("Reading controller HID metadata…");
        hidInterfaces = WindowsHidEnumerator.Enumerate(errors, controllerHardwareIds,
            checkedCount => progress?.Report($"Reading controller HID interfaces… {checkedCount} checked"));
        foreach (var device in devices)
        {
            device.HidInterfaces = MatchingControllerHidInterfaces(hidInterfaces, device.HardwareVendorId, device.HardwareProductId);
            device.EnumerationErrors = errors;
        }
        progress?.Report("Device scan complete.");
        return new EnumerationResult(devices, errors, directInputInventory);
    }

    private static DirectInputDeviceInventory InspectDirectInputDevice(Device device, DeviceInstance instance, bool includeExtendedProperties = true)
    {
        var inventory = new DirectInputDeviceInventory
        {
            Name = instance.InstanceName,
            ProductName = instance.ProductName,
            InstanceGuid = instance.InstanceGuid.ToString(),
            ProductGuid = instance.ProductGuid.ToString(),
            DeviceClass = instance.Type.ToString(),
            DeviceSubtype = instance.Subtype,
            IsHidDevice = instance.IsHumanInterfaceDevice,
            DeviceInformation = includeExtendedProperties ? ReadApiValues(device.Information, redactInterfacePath: true) : [],
            DeviceProperties = includeExtendedProperties ? ReadApiValues(device.Properties, redactInterfacePath: true) : []
        };

        try { if (includeExtendedProperties) inventory.Capabilities = ReadApiValues(device.Capabilities); }
        catch (Exception ex) { inventory.CapabilityError = $"{ex.GetType().Name}: {ex.Message}"; }

        try
        {
            var allObjects = device.GetObjects(DeviceObjectTypeFlags.All).ToArray();
            var buttonObjects = device.GetObjects(DeviceObjectTypeFlags.Button).ToArray();
            var axisObjects = device.GetObjects(DeviceObjectTypeFlags.Axis).ToArray();
            var hatObjects = device.GetObjects(DeviceObjectTypeFlags.PointOfViewController).ToArray();
            inventory.Objects = allObjects.Select((obj, index) =>
            {
                string category = GetInputCategory(obj.ObjectId.Flags.ToString());
                int stateIndex = GetStateIndex(obj, buttonObjects, axisObjects, hatObjects);
                string? propertyError = null;
                List<DirectInputValue> properties = includeExtendedProperties ? ReadObjectProperties(device, obj, out propertyError) : [];
                return new DirectInputObjectInfo
                {
                    EnumerationIndex = index,
                    Name = obj.Name,
                    Offset = obj.Offset,
                    Usage = obj.Usage,
                    UsagePage = obj.UsagePage,
                    ObjectGuid = obj.ObjectType.ToString(),
                    ObjectType = obj.ObjectId.Flags.ToString(),
                    InputCategory = category,
                    StateIndex = stateIndex,
                    ObjectInstanceNumber = obj.ObjectId.InstanceNumber,
                    CollectionNumber = obj.CollectionNumber,
                    DesignatorIndex = obj.DesignatorIndex,
                    ReportId = obj.ReportId,
                    Dimension = obj.Dimension,
                    Exponent = obj.Exponent,
                    Aspect = obj.Aspect.ToString(),
                    StateValueKey = GetStateValueKey(category, stateIndex, obj.Offset),
                    MaximumForceFeedback = obj.MaximumForceFeedback,
                    ForceFeedbackResolution = obj.ForceFeedbackResolution,
                    Properties = properties,
                    PropertyReadError = propertyError
                };
            }).ToList();
        }
        catch (Exception ex) { inventory.ObjectEnumerationError = $"{ex.GetType().Name}: {ex.Message}"; }

        if (includeExtendedProperties)
        {
            try { inventory.ForceFeedbackEffects = ReadForceFeedbackEffects(device, out string? effectError); inventory.ForceFeedbackEffectError = effectError; }
            catch (Exception ex) { inventory.ForceFeedbackEffectError = $"{ex.GetType().Name}: {ex.Message}"; }
        }
        return inventory;
    }

    private static List<DirectInputDeviceInventory> EnumerateDetailedDirectInputInventory()
    {
        using var directInput = new DirectInput();
        var gameControllerIds = directInput.GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AttachedOnly)
            .Select(instance => instance.InstanceGuid).ToHashSet();
        var inventory = new List<DirectInputDeviceInventory>();
        foreach (var instance in directInput.GetDevices(DeviceClass.All, DeviceEnumerationFlags.AttachedOnly))
        {
            try
            {
                if (gameControllerIds.Contains(instance.InstanceGuid))
                {
                    using var device = new Joystick(directInput, instance.InstanceGuid);
                    inventory.Add(InspectDirectInputDevice(device, instance));
                }
                else
                {
                    inventory.Add(new DirectInputDeviceInventory
                    {
                        Name = instance.InstanceName,
                        ProductName = instance.ProductName,
                        InstanceGuid = instance.InstanceGuid.ToString(),
                        ProductGuid = instance.ProductGuid.ToString(),
                        DeviceClass = instance.Type.ToString(),
                        DeviceSubtype = instance.Subtype,
                        IsHidDevice = instance.IsHumanInterfaceDevice,
                        DeviceInformation = ReadApiValues(instance, redactInterfacePath: true)
                    });
                }
            }
            catch (Exception ex)
            {
                inventory.Add(new DirectInputDeviceInventory
                {
                    Name = instance.InstanceName,
                    ProductName = instance.ProductName,
                    InstanceGuid = instance.InstanceGuid.ToString(),
                    ProductGuid = instance.ProductGuid.ToString(),
                    DeviceClass = instance.Type.ToString(),
                    DeviceSubtype = instance.Subtype,
                    IsHidDevice = instance.IsHumanInterfaceDevice,
                    InspectionError = $"{ex.GetType().Name}: {ex.Message}"
                });
            }
        }
        return inventory;
    }

    private static List<DirectInputValue> ReadObjectProperties(Device device, DeviceObjectInstance obj, out string? error)
    {
        try
        {
            error = null;
            return ReadApiValues(device.GetObjectPropertiesById(obj.ObjectId));
        }
        catch (Exception ex)
        {
            error = $"{ex.GetType().Name}: {ex.Message}";
            return [];
        }
    }

    private static List<DirectInputEffectInfo> ReadForceFeedbackEffects(Device device, out string? error)
    {
        try
        {
            error = null;
            return device.GetEffects().Select(effect => new DirectInputEffectInfo
            {
                Name = effect.Name,
                Guid = effect.Guid.ToString(),
                Type = effect.Type.ToString(),
                StaticParameters = effect.StaticParameters.ToString(),
                DynamicParameters = effect.DynamicParameters.ToString()
            }).ToList();
        }
        catch (Exception ex)
        {
            error = $"{ex.GetType().Name}: {ex.Message}";
            return [];
        }
    }

    private static List<DirectInputValue> ReadApiValues(object source, bool redactInterfacePath = false)
    {
        var values = new List<DirectInputValue>();
        var type = source.GetType();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
        foreach (var property in type.GetProperties(flags).Where(property => property.CanRead && property.GetIndexParameters().Length == 0))
        {
            try
            {
                string value = FormatApiValue(property.GetValue(source));
                if (redactInterfacePath && property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase))
                    value = RedactDirectInputPath(value);
                values.Add(new DirectInputValue { Name = property.Name, Value = value });
            }
            catch (Exception ex) { values.Add(new DirectInputValue { Name = property.Name, Error = $"{ex.GetType().Name}: {ex.Message}" }); }
        }
        foreach (var field in type.GetFields(flags))
        {
            try { values.Add(new DirectInputValue { Name = field.Name, Value = FormatApiValue(field.GetValue(source)) }); }
            catch (Exception ex) { values.Add(new DirectInputValue { Name = field.Name, Error = $"{ex.GetType().Name}: {ex.Message}" }); }
        }
        return values;
    }

    private static string FormatApiValue(object? value)
    {
        if (value is null) return "null";
        if (value is string text) return text;
        if (value is Guid guid) return guid.ToString();
        if (value is Enum) return value.ToString() ?? "";
        if (value is IEnumerable enumerable)
            return string.Join(", ", enumerable.Cast<object?>().Select(FormatApiValue));
        Type type = value.GetType();
        if (type.IsPrimitive || value is decimal) return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
        var components = new List<string>();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
        foreach (var property in type.GetProperties(flags).Where(property => property.CanRead && property.GetIndexParameters().Length == 0))
        {
            try { components.Add($"{property.Name}={FormatApiValue(property.GetValue(value))}"); } catch { }
        }
        foreach (var field in type.GetFields(flags))
        {
            try { components.Add($"{field.Name}={FormatApiValue(field.GetValue(value))}"); } catch { }
        }
        return components.Count == 0 ? value.ToString() ?? type.Name : string.Join("; ", components);
    }

    private static List<PnpDeviceInfo> ReadHidDevices()
    {
        var result = new List<PnpDeviceInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT Name, Manufacturer, PNPDeviceID, ClassGuid, Service, Status FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'HID%'");
        using var collection = searcher.Get();
        foreach (ManagementObject item in collection)
        {
            string deviceId = Convert.ToString(item["PNPDeviceID"]) ?? "";
            result.Add(new PnpDeviceInfo
            {
                Name = Convert.ToString(item["Name"]) ?? "",
                Manufacturer = Convert.ToString(item["Manufacturer"]) ?? "",
                DeviceId = RedactDevicePath(deviceId),
                VendorId = ExtractPnpId(deviceId, "VID_"),
                ProductId = ExtractPnpId(deviceId, "PID_"),
                ClassGuid = Convert.ToString(item["ClassGuid"]) ?? "",
                Service = Convert.ToString(item["Service"]) ?? "",
                Status = Convert.ToString(item["Status"]) ?? ""
            });
        }
        return result.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string ExtractPnpId(string value, string prefix)
    {
        int index = value.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        return index >= 0 && value.Length >= index + 8 ? value.Substring(index + 4, 4).ToUpperInvariant() : "";
    }

    private static string GetInputCategory(string flags)
    {
        if (flags.Contains("Button", StringComparison.OrdinalIgnoreCase)) return "Button";
        if (flags.Contains("PointOfView", StringComparison.OrdinalIgnoreCase)) return "POV";
        if (flags.Contains("Axis", StringComparison.OrdinalIgnoreCase)) return "Axis";
        return "Other";
    }

    private static int GetStateIndex(DeviceObjectInstance target, DeviceObjectInstance[] buttons, DeviceObjectInstance[] axes, DeviceObjectInstance[] hats)
    {
        DeviceObjectInstance[]? candidates = GetInputCategory(target.ObjectId.Flags.ToString()) switch
        {
            "Button" => buttons,
            "Axis" => axes,
            "POV" => hats,
            _ => null
        };
        return candidates is null ? -1 : Array.FindIndex(candidates, obj =>
            obj.Offset == target.Offset && obj.ObjectType == target.ObjectType && obj.ObjectId.InstanceNumber == target.ObjectId.InstanceNumber);
    }

    private static string? GetStateValueKey(string category, int index, int offset)
    {
        if (index < 0) return null;
        if (category == "Button") return $"Buttons[{index}]";
        if (category == "POV") return $"PointOfViewControllers[{index}]";
        if (category != "Axis") return null;
        string[] standardAxisKeys = ["X", "Y", "Z", "RotationX", "RotationY", "RotationZ", "Slider1", "Slider2"];
        int standardSlot = offset / sizeof(int);
        return offset >= 0 && offset % sizeof(int) == 0 && standardSlot < standardAxisKeys.Length
            ? standardAxisKeys[standardSlot]
            : null;
    }

    private static string RedactDevicePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        string normalized = value.Replace('/', '\\');
        int finalSlash = normalized.LastIndexOf('\\');
        if (finalSlash >= 0 && finalSlash < normalized.Length - 1)
            normalized = normalized[..(finalSlash + 1)] + "<instance-redacted>";
        return normalized;
    }

    private static string RedactDirectInputPath(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        string normalized = value.Replace('/', '\\');
        int firstHash = normalized.IndexOf('#');
        int secondHash = firstHash < 0 ? -1 : normalized.IndexOf('#', firstHash + 1);
        return secondHash < 0 ? "<interface-path-redacted>" : normalized[..secondHash] + "#<instance-redacted>";
    }

    private static string ShortGuid(Guid guid) => guid.ToString("D")[..8];
    private static string ProductGuidVendorId(Guid guid) => guid.ToString("N")[4..8].ToUpperInvariant();
    private static string ProductGuidProductId(Guid guid) => guid.ToString("N")[..4].ToUpperInvariant();
    private static List<PnpDeviceInfo> MatchingHidDevices(IEnumerable<PnpDeviceInfo> devices, string vendorId, string productId) =>
        string.IsNullOrWhiteSpace(vendorId) || string.IsNullOrWhiteSpace(productId) ? [] : devices.Where(device =>
            device.VendorId.Equals(vendorId, StringComparison.OrdinalIgnoreCase) &&
            device.ProductId.Equals(productId, StringComparison.OrdinalIgnoreCase)).ToList();
    private static List<HidReportInfo> MatchingControllerHidInterfaces(IEnumerable<HidReportInfo> interfaces, string vendorId, string productId) =>
        string.IsNullOrWhiteSpace(vendorId) || string.IsNullOrWhiteSpace(productId) ? [] : interfaces.Where(device =>
            device.VendorId.Equals(vendorId, StringComparison.OrdinalIgnoreCase) &&
            device.ProductId.Equals(productId, StringComparison.OrdinalIgnoreCase) &&
            device.UsagePage == 0x01 && device.Usage is 0x04 or 0x05 or 0x08).ToList();

    private int _selectionVersion;

    private async void DeviceList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DeviceList.SelectedItem is not DeviceEntry entry) return;
        int selectionVersion = Interlocked.Increment(ref _selectionVersion);
        StopCapture();
        _pollTimer.Stop();
        _selectedDevice = entry;
        _bufferReadErrorReported = false;
        LastCapture = null;
        _visibleEvents.Clear();
        _lastSnapshot = null;
        _deviceBaseline = null;
        _observedLayoutInputs.Clear();
        _joystickLayoutProfile = null;
        ResetProfileView("Opening the selected controller session…");
        try
        {
            await _deviceIoGate.WaitAsync();
            try
            {
                var previous = DetachDeviceSession();
                if (previous is not null) await Task.Run(() => DisposeDeviceSession(previous));
                IntPtr windowHandle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                var session = await Task.Run(() => OpenDeviceSession(entry, windowHandle));
                if (selectionVersion != Volatile.Read(ref _selectionVersion))
                {
                    await Task.Run(() => DisposeDeviceSession(session));
                    return;
                }
                _directInput = session.DirectInput;
                _joystick = session.Joystick;
                _rawGameController = session.RawGameController;
                _lastSnapshot = session.Snapshot;
                _sessionDevice = entry;
            }
            finally { _deviceIoGate.Release(); }

            if (selectionVersion != Volatile.Read(ref _selectionVersion)) return;
            StartCaptureButton.IsEnabled = true;
            SaveReportButton.IsEnabled = true;
            DisplayDevice(entry);
            _deviceBaseline = _lastSnapshot;
            StartPollingForSelectedDevice();
            if (entry.Provider == "Windows.Gaming.Input")
                ResetProfileView("Windows reports generic control indices for this device; no model-specific layout is used.");
            else
                _ = LoadJoystickLayoutAsync(entry);
        }
        catch (Exception ex)
        {
            if (selectionVersion != Volatile.Read(ref _selectionVersion)) return;
            await DisposeSelectedDeviceAsync();
            StartCaptureButton.IsEnabled = false;
            FooterStatusText.Text = $"Device is listed, but live polling failed: {ex.Message}";
            entry.EnumerationErrors = entry.EnumerationErrors.Append($"Live {entry.Provider} acquisition failed for {entry.Name}: {ex.GetType().Name}: {ex.Message}").ToList();
            DisplayDevice(entry);
            if (entry.Provider == "DirectInput") _ = LoadJoystickLayoutAsync(entry);
            else ResetProfileView("Windows could not open this controller for live input.");
        }
    }

    private static OpenedDeviceSession OpenDeviceSession(DeviceEntry entry, IntPtr windowHandle)
    {
        if (entry.Provider == "Windows.Gaming.Input")
        {
            var controller = RawGameController.RawGameControllers.First(item => item.NonRoamableId == entry.RawGameControllerId);
            return new OpenedDeviceSession(null, null, controller, ReadSnapshot(controller));
        }

        var directInput = new DirectInput();
        Joystick? joystick = null;
        try
        {
            joystick = new Joystick(directInput, Guid.Parse(entry.InstanceGuid));
            joystick.SetCooperativeLevel(windowHandle, CooperativeLevel.Background | CooperativeLevel.NonExclusive);
            entry.BufferedInputBufferSizeRequested = DirectInputBufferSize;
            try
            {
                joystick.Properties.BufferSize = DirectInputBufferSize;
                entry.BufferedInputBufferSizeConfigured = true;
                entry.BufferedInputBufferSizeActual = joystick.Properties.BufferSize;
                entry.RuntimeDeviceProperties = ReadApiValues(joystick.Properties, redactInterfacePath: true);
            }
            catch (Exception ex)
            {
                entry.BufferedInputBufferSizeError = $"{ex.GetType().Name}: {ex.Message}";
            }
            joystick.Acquire();
            try { _ = joystick.GetBufferedData(); } catch { }
            int povCount = entry.PovCount > 0 ? entry.PovCount : entry.HatObjectCount;
            return new OpenedDeviceSession(directInput, joystick, null, ReadSnapshot(joystick, povCount));
        }
        catch
        {
            if (joystick is not null) { try { joystick.Dispose(); } catch { } }
            directInput.Dispose();
            throw;
        }
    }

    private OpenedDeviceSession? DetachDeviceSession()
    {
        if (_directInput is null && _joystick is null && _rawGameController is null) return null;
        var session = new OpenedDeviceSession(_directInput, _joystick, _rawGameController, _lastSnapshot);
        _directInput = null;
        _joystick = null;
        _rawGameController = null;
        _lastSnapshot = null;
        _sessionDevice = null;
        return session;
    }

    private static void DisposeDeviceSession(OpenedDeviceSession session)
    {
        if (session.Joystick is not null)
        {
            try { session.Joystick.Unacquire(); } catch { }
            session.Joystick.Dispose();
        }
        session.DirectInput?.Dispose();
    }

    private void DisplayDevice(DeviceEntry entry)
    {
        SelectedDeviceName.Text = entry.Name;
        SelectedDeviceSubtitle.Text = entry.Provider == "Windows.Gaming.Input"
            ? $"Windows.Gaming.Input · VID {entry.HardwareVendorId} · PID {entry.HardwareProductId}"
            : $"DirectInput instance {entry.InstanceGuid} · product {entry.ProductGuid}";
        AxisCountHeading.Text = entry.Provider == "DirectInput" ? "REPORTED AXES" : "WINDOWS AXES";
        AxisCountText.Text = entry.Provider == "DirectInput" ? $"{entry.AxisCount}/{entry.AxisObjectCount}" : entry.ReportedAxisCount.ToString();
        AxisCountDescription.Text = entry.Provider == "DirectInput" ? "DirectInput capability / objects" : "Windows-reported axis channels";
        ButtonCountHeading.Text = entry.Provider == "DirectInput" ? "BUTTON SLOTS" : "WINDOWS BUTTONS";
        ButtonCountText.Text = entry.Provider == "DirectInput" ? $"{entry.RawCapabilityButtonCount}/{entry.ButtonObjectCount}" : entry.ReportedButtonCount.ToString();
        ButtonCountDescription.Text = entry.Provider == "DirectInput" ? "API slots ≠ physical switches" : "Windows-reported button count";
        HatCountText.Text = entry.Provider == "DirectInput" ? $"{entry.PovCount}/{entry.HatObjectCount}" : entry.ReportedSwitchCount.ToString();
        HatCountDescription.Text = entry.Provider == "DirectInput" ? "DirectInput POV objects" : "Windows-reported switches";
        HatCountHeading.Text = entry.Provider == "DirectInput" ? "POV / HATS" : "SWITCHES";
        LiveAxisTitle.Text = entry.Provider == "DirectInput" ? "LIVE AXES & POV HATS" : "LIVE AXES & SWITCHES";
        LiveAxisSubtitle.Text = entry.Provider == "DirectInput" ? "Raw DirectInput values and normalized positions" : "Anonymous Windows-reported values and normalized positions";
        StateCountText.Text = "Waiting";
        HeldCountText.Text = "Reading controller…";
        if (entry.Provider == "DirectInput")
        {
            _buttonIndicators.Clear();
            ButtonMatrixTitle.Text = "CHECKING MODEL PROFILE";
            ButtonMatrixDescription.Text = "The matrix will show mapped controls when a bundled profile matches, or raw API slots when no mapping is available.";
        }
        else ApplyRawButtonMatrix(entry);
        BuildLiveMonitorRows(entry);
        TechnicalDetailsText.Text = "Select this tab to load the detailed device report.";
        if (InspectorTabs.SelectedIndex == 3) _ = LoadTechnicalDetailsAsync(entry);
    }

    private async Task LoadTechnicalDetailsAsync(DeviceEntry entry)
    {
        TechnicalDetailsText.Text = "Preparing device details in the background…";
        _controllerCatalogTask ??= Task.Run(ControllerCatalog.LoadAsync);
        _controllerCatalog = await _controllerCatalogTask;
        string details = await Task.Run(() => BuildTechnicalDetails(entry));
        if (ReferenceEquals(_selectedDevice, entry) && InspectorTabs.SelectedIndex == 3)
            TechnicalDetailsText.Text = details;
    }

    private void InspectorTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source == InspectorTabs && InspectorTabs.SelectedIndex == 3 && _selectedDevice is not null)
            _ = LoadTechnicalDetailsAsync(_selectedDevice);
    }

    private async Task ClearDeviceViewAsync()
    {
        StopCapture();
        _pollTimer.Stop();
        _selectedDevice = null;
        await _deviceIoGate.WaitAsync();
        try
        {
            var previous = DetachDeviceSession();
            if (previous is not null) await Task.Run(() => DisposeDeviceSession(previous));
        }
        finally { _deviceIoGate.Release(); }
        SelectedDeviceName.Text = "No DirectInput controller found";
        SelectedDeviceSubtitle.Text = "Connect a controller, then choose Refresh devices.";
        AxisCountText.Text = ButtonCountText.Text = HatCountText.Text = StateCountText.Text = "—";
        HeldCountText.Text = "No device selected";
        StartCaptureButton.IsEnabled = SaveReportButton.IsEnabled = false;
        _buttonIndicators.Clear();
        _deviceBaseline = null;
        _joystickLayoutProfile = null;
        _observedLayoutInputs.Clear();
        ResetProfileView("Select a controller to look for a model profile.");
        TechnicalDetailsText.Text = "No device selected.";
        _axisMonitors.Clear();
        _povMonitors.Clear();
        _povMonitorKind = null;
        Canvas.SetLeft(GimbalDot, 57.5);
        Canvas.SetTop(GimbalDot, 57.5);
    }

    private void BuildLiveMonitorRows(DeviceEntry entry)
    {
        _axisMonitors.Clear();
        _povMonitors.Clear();
        _povMonitorKind = entry.Provider == "DirectInput" ? "POV" : "Switch";
        var axisObjects = entry.Objects.Where(item => item.InputCategory == "Axis" && item.StateValueKey is not null)
            .GroupBy(item => item.StateValueKey!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var keys = _lastSnapshot?.Axes.Keys.ToList() ?? axisObjects.Keys.ToList();
        foreach (string key in keys)
        {
            axisObjects.TryGetValue(key, out var axisObject);
            string rangeText = axisObject?.Properties.FirstOrDefault(property => property.Name.Equals("Range", StringComparison.OrdinalIgnoreCase))?.Value ?? "";
            var (minimum, maximum) = ParseInputRange(rangeText);
            int min = minimum ?? 0;
            int max = maximum is int configuredMaximum && configuredMaximum > min ? configuredMaximum : 65535;
            string axisName = axisObject is null ? AxisName(key) : DisplayObjectName(axisObject);
            string? catalogName = FindCatalogAxisLabel(key);
            _axisMonitors.Add(new AxisMonitorViewModel(key, axisName,
                string.IsNullOrWhiteSpace(catalogName) ? $"{entry.Provider} state" : $"Catalog: {catalogName}",
                min, max, IsSignedAxis(key)));
        }
        foreach (var pov in _lastSnapshot?.Pov ?? [])
            _povMonitors.Add(new PovMonitorViewModel(pov.Index, pov.RawValue, pov.Direction, entry.Provider == "DirectInput" ? "POV" : "Switch"));
        UpdateGimbalDot(_lastSnapshot);
    }

    private string? FindCatalogAxisLabel(string key)
    {
        string token = key switch
        {
            "RotationX" => "rx", "RotationY" => "ry", "RotationZ" => "rz",
            "Slider1" => "slider", "Slider2" => "slider2", _ => key.ToLowerInvariant()
        };
        return _joystickLayoutProfile?.Controls.FirstOrDefault(control => control.Inputs.Any(input =>
            input.Value.Equals($"axis:{token}", StringComparison.OrdinalIgnoreCase)))?.Name;
    }

    private static string AxisName(string key) => key switch
    {
        "X" => "X Axis", "Y" => "Y Axis", "Z" => "Z Axis",
        "RotationX" => "X Rotation", "RotationY" => "Y Rotation", "RotationZ" => "Z Rotation",
        "Slider1" => "Slider 1", "Slider2" => "Slider 2", _ => key
    };

    private static bool IsSignedAxis(string key) => key is "X" or "Y" or "RotationX" or "RotationY" or "RotationZ";

    private async Task LoadJoystickLayoutAsync(DeviceEntry entry)
    {
        TimeSpan startupDelay = _startupWorkDeferredUntilUtc - DateTime.UtcNow;
        if (startupDelay > TimeSpan.Zero) await Task.Delay(startupDelay);
        if (!ReferenceEquals(_selectedDevice, entry)) return;
        DeviceProfileStatusText.Text = "Loading bundled model reference…";
        try
        {
            var result = await Task.Run(() => JoystickLayoutCatalog.FindAsync(entry));
            if (!ReferenceEquals(_selectedDevice, entry)) return;
            _joystickLayoutProfile = result.Profile;
            if (result.Profile is not null)
            {
                ApplyModelControlCounts(result.Profile);
                if (entry.Provider == "DirectInput" && !ApplyProfileButtonMatrix(result.Profile)) ApplyRawButtonMatrix(entry);
            }
            else ApplyRawButtonMatrix(entry);
            DeviceProfileStatusText.Text = result.Profile is null ? result.Status : $"{result.Profile.Brand} · model reference matched by hardware ID and reported name.";
            DeviceProfileBadgeText.Text = result.Profile?.Name ?? "Live inventory";
            LayoutCoverageText.Text = result.Profile is null ? "LIVE INPUT" : $"{result.Profile.MappedControlCount}/{result.Profile.Controls.Count} MAPPED";
            CatalogCreditText.Text = result.Profile is null
                ? "Model pictures and labels are community reference data. Firmware changes may alter input routing."
                : $"{result.Profile.Credit} · Joystick Gobloon community profile. Mapping is a reference until verified by your guided check.";
            DeviceProfileFallback.Visibility = result.Profile?.ImagePath is null ? Visibility.Visible : Visibility.Collapsed;
            DeviceProfileViewport.Visibility = result.Profile?.ImagePath is null ? Visibility.Collapsed : Visibility.Visible;
            DeviceProfileFallback.Text = result.Profile is null ? result.Status + " Live inventory and the guided input check remain available." : "This catalog profile has no usable reference image. Live inventory remains available.";
            if (result.Profile?.ImagePath is string imagePath)
            {
                var bitmap = await Task.Run(() => LoadFrozenProfileImage(imagePath));
                if (!ReferenceEquals(_selectedDevice, entry)) return;
                DeviceProfileImage.Source = bitmap;
                double imageScale = Math.Min(1, Math.Min(470d / Math.Max(1, bitmap.PixelWidth), 340d / Math.Max(1, bitmap.PixelHeight)));
                DeviceProfileCanvas.Width = Math.Max(1, bitmap.PixelWidth * imageScale);
                DeviceProfileCanvas.Height = Math.Max(1, bitmap.PixelHeight * imageScale);
                DeviceProfileImage.Width = DeviceProfileCanvas.Width;
                DeviceProfileImage.Height = DeviceProfileCanvas.Height;
                foreach (var (control, marker) in _layoutMarkers) DeviceProfileCanvas.Children.Remove(marker);
                _layoutMarkers.Clear();
                foreach (var control in result.Profile.Controls)
                {
                    var marker = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = MarkerIdle, BorderBrush = MarkerOutline, BorderThickness = new Thickness(1.5), ToolTip = MarkerDescription(control), Child = new System.Windows.Shapes.Ellipse { Width = 4, Height = 4, Fill = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                    Canvas.SetLeft(marker, Math.Clamp(control.X * imageScale - 9, 0, Math.Max(0, DeviceProfileCanvas.Width - 18)));
                    Canvas.SetTop(marker, Math.Clamp(control.Y * imageScale - 9, 0, Math.Max(0, DeviceProfileCanvas.Height - 18)));
                    DeviceProfileCanvas.Children.Add(marker);
                    _layoutMarkers.Add((control, marker));
                }
            }
            for (int index = 0; index < _buttonIndicators.Count; index++)
                _buttonIndicators[index].SetCatalogLabel(CatalogLabelForButton(index + 1));
            if (_lastSnapshot is not null) UpdateLiveState(_lastSnapshot);
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(_selectedDevice, entry)) return;
            _joystickLayoutProfile = null;
            ResetProfileView($"The model catalog could not be read ({ex.GetType().Name}). Live inventory remains available.");
            ApplyRawButtonMatrix(entry);
        }
    }

    private void ApplyModelControlCounts(JoystickLayoutProfile profile)
    {
        int buttons = profile.Controls.Count(control => control.Kind.Equals("button", StringComparison.OrdinalIgnoreCase));
        int hats = profile.Controls.Count(control => control.Kind.Equals("hat", StringComparison.OrdinalIgnoreCase));
        int axes = profile.Controls.SelectMany(control => control.Inputs)
            .Select(input => input.Value)
            .Where(value => value.StartsWith("axis:", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        AxisCountHeading.Text = "PROFILE AXES";
        AxisCountText.Text = axes > 0 ? axes.ToString() : "—";
        AxisCountDescription.Text = "Analog channels documented by model profile";
        ButtonCountHeading.Text = "PROFILE BUTTONS";
        ButtonCountText.Text = buttons.ToString();
        ButtonCountDescription.Text = "Physical button controls documented by profile";
        HatCountHeading.Text = "PROFILE HATS";
        HatCountText.Text = hats.ToString();
        HatCountDescription.Text = "Hat controls documented by model profile";
    }

    private bool ApplyProfileButtonMatrix(JoystickLayoutProfile profile)
    {
        int[] mappedButtons = profile.Controls
            .SelectMany(control => control.Inputs)
            .Select(input => TryReadButton(input.Value, out int index) ? index : 0)
            .Where(index => index > 0)
            .Distinct()
            .Order()
            .ToArray();
        if (mappedButtons.Length == 0) return false;

        _buttonIndicators.Clear();
        foreach (int index in mappedButtons)
            _buttonIndicators.Add(new ButtonIndicator(index, CatalogLabelForButton(index)));
        ButtonMatrixTitle.Text = "PROFILE-MAPPED BUTTON SLOTS";
        ButtonMatrixDescription.Text = $"Showing {mappedButtons.Length} mapped DirectInput slots, including button-like hat inputs. Unmapped API slots remain in Technical details.";
        return true;
    }

    private void ApplyRawButtonMatrix(DeviceEntry entry)
    {
        _buttonIndicators.Clear();
        int count = entry.Provider == "DirectInput" ? Math.Max(entry.RawCapabilityButtonCount, entry.ButtonObjectCount) : entry.ReportedButtonCount;
        for (int index = 0; index < count; index++)
        {
            string label = entry.Provider == "Windows.Gaming.Input" && _rawGameController is not null
                ? _rawGameController.GetButtonLabel(index).ToString()
                : CatalogLabelForButton(index + 1);
            if (string.IsNullOrWhiteSpace(label) || label.Equals("None", StringComparison.OrdinalIgnoreCase) || label.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                label = $"Button {index + 1}";
            _buttonIndicators.Add(new ButtonIndicator(index + 1, label));
        }
        ButtonMatrixTitle.Text = entry.Provider == "DirectInput" ? "DIRECTINPUT BUTTON SLOTS" : "WINDOWS BUTTONS";
        ButtonMatrixDescription.Text = "No profile mapping is available. These are API state slots, not a count of physical switches.";
    }

    private static BitmapImage LoadFrozenProfileImage(string imagePath)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(imagePath);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private static readonly Brush MarkerIdle = FrozenBrush("#CC111827");
    private static readonly Brush MarkerOutline = FrozenBrush("#FF818CF8");
    private static readonly Brush MarkerActive = FrozenBrush("#FFF59E0B");
    private static readonly Brush MarkerObserved = FrozenBrush("#FF34D399");

    private static Brush FrozenBrush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }

    private void ResetProfileView(string status)
    {
        DeviceProfileStatusText.Text = status;
        DeviceProfileBadgeText.Text = "Live inventory";
        LayoutCoverageText.Text = "LIVE INPUT";
        DeviceProfileFallback.Text = status;
        DeviceProfileFallback.Visibility = Visibility.Visible;
        DeviceProfileViewport.Visibility = Visibility.Collapsed;
        DeviceProfileImage.Source = null;
        foreach (var (_, marker) in _layoutMarkers) DeviceProfileCanvas.Children.Remove(marker);
        _layoutMarkers.Clear();
        CatalogCreditText.Text = "Model pictures and labels are community reference data. Firmware changes may alter input routing.";
    }

    private string CatalogLabelForButton(int index)
    {
        var inputs = _joystickLayoutProfile?.Controls
            .SelectMany(control => control.Inputs.Select(input => (Control: control, Input: input)))
            ;
        if (inputs is null) return "";
        var match = inputs.FirstOrDefault(pair => TryReadButton(pair.Input.Value, out int button) && button == index);
        if (match.Control is null || match.Input is null) return "";
        string suffix = match.Input.Key.StartsWith(match.Control.Id + ".", StringComparison.OrdinalIgnoreCase)
            ? match.Input.Key[(match.Control.Id.Length + 1)..].Replace('_', ' ')
            : "";
        return string.IsNullOrWhiteSpace(suffix) ? match.Control.Name : $"{match.Control.Name} {suffix}";
    }

    private static bool TryReadButton(string value, out int button)
    {
        button = 0;
        var match = System.Text.RegularExpressions.Regex.Match(value, @"^button\s*:?\s*(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success && int.TryParse(match.Groups[1].Value, out button);
    }

    private static string MarkerDescription(JoystickLayoutControl control) =>
        $"{control.Name} · {control.Kind}" + (control.Inputs.Count == 0 ? " · no catalog input mapping" : " · catalog mapping reference");

    private void UpdateLayoutMarkers(InputSnapshot snapshot)
    {
        foreach (var (control, marker) in _layoutMarkers)
        {
            bool active = control.Inputs.Any(input => IsInputActive(input.Value, snapshot));
            bool observed = control.Inputs.Any(input => _observedLayoutInputs.Contains(input.Value));
            marker.Background = active ? MarkerActive : observed ? MarkerObserved : MarkerIdle;
            marker.BorderBrush = active ? MarkerActive : observed ? MarkerObserved : MarkerOutline;
            marker.ToolTip = MarkerDescription(control) + (observed ? " · observed in this guided check" : "");
        }
    }

    private bool IsInputActive(string value, InputSnapshot snapshot)
    {
        if (TryReadButton(value, out int button)) return button > 0 && button <= snapshot.Buttons.Length && snapshot.Buttons[button - 1];
        var match = System.Text.RegularExpressions.Regex.Match(value, @"^axis\s*:?\s*([a-z0-9]+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success)
        {
            string key = match.Groups[1].Value.ToUpperInvariant() switch { "RX" => "RotationX", "RY" => "RotationY", "RZ" => "RotationZ", "SLIDER1" => "Slider1", "SLIDER2" => "Slider2", var axis => axis };
            if (snapshot.Axes.TryGetValue(key, out int current))
            {
                int baseline = (_capture?.Baseline ?? _deviceBaseline)?.Axes.GetValueOrDefault(key) ?? 0;
                return Math.Abs((long)current - baseline) > 3000;
            }
        }
        var hat = System.Text.RegularExpressions.Regex.Match(value, @"^(?:hat|pov)\s*:?\s*(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return hat.Success && int.TryParse(hat.Groups[1].Value, out int number) && number > 0 && number <= snapshot.Pov.Length && snapshot.Pov[number - 1].RawValue >= 0;
    }

    private void UpdateTourProgress(bool completed = false)
    {
        int mapped = _joystickLayoutProfile?.Controls.Sum(control => control.Inputs.Select(input => input.Value).Distinct(StringComparer.OrdinalIgnoreCase).Count()) ?? 0;
        int observed = _observedLayoutInputs.Count;
        TourProgressText.Text = completed
            ? $"{observed} catalog inputs observed · session only"
            : $"{observed} profile inputs observed";
        TourProgressBar.Value = mapped == 0 ? 0 : Math.Min(100, observed * 100d / mapped);
    }

    private string BuildDeviceLayout(DeviceEntry device)
    {
        var axes = device.Objects.Where(item => item.InputCategory == "Axis")
            .Select(DisplayObjectName)
            .Distinct().ToList();
        var buttons = device.Objects.Where(item => item.InputCategory == "Button").ToList();
        var hats = device.Objects.Where(item => item.InputCategory == "POV").ToList();
        var text = new StringBuilder();
        text.AppendLine($"DirectInput objects: {buttons.Count} button slots (not a physical switch count) · {axes.Count} axis objects · {hats.Count} POV/hat objects.");
        text.AppendLine("Axis objects: " + (axes.Count == 0 ? "none enumerated" : string.Join("; ", axes.Take(10))));
        if (_lastSnapshot is not null)
            text.AppendLine("Live state channels: " + string.Join(", ", _lastSnapshot.Axes.Keys) + ". These are reported value fields, not guaranteed physical control labels.");
        text.Append("Buttons: ").Append(buttons.Count == 0 ? "none enumerated" : string.Join(", ", buttons.Take(12).Select(item => DisplayObjectName(item))));
        if (buttons.Count > 12) text.Append($" … and {buttons.Count - 12} more");
        text.AppendLine();
        text.AppendLine($"Reference database: {_controllerCatalog.Status}.");
        text.AppendLine("Joystick physical-layout profiles: Joystick Gobloon community references; firmware can change mappings.");
        var mapping = _controllerCatalog.Mappings.FirstOrDefault(item =>
            item.VendorId.Equals(device.DirectInputVendorId, StringComparison.OrdinalIgnoreCase) &&
            item.ProductId.Equals(device.DirectInputProductId, StringComparison.OrdinalIgnoreCase));
        if (mapping is null)
        {
            text.Append("No matching SDL standard-gamepad mapping; live DirectInput data above remains available.");
            return text.ToString();
        }
        text.AppendLine($"SDL reference match: {mapping.Name} (VID/PID {mapping.VendorId}:{mapping.ProductId}).");
        text.Append("Standard gamepad labels: ").Append(mapping.Bindings.Count == 0 ? "no standard labels" : string.Join("; ", mapping.Bindings.Take(12)));
        if (mapping.Bindings.Count > 12) text.Append($" … and {mapping.Bindings.Count - 12} more");
        text.AppendLine();
        text.Append("Reference only: SDL ordering can differ from DirectInput; verify every physical control in the guided check.");
        return text.ToString();
    }

    private static string DisplayObjectName(DirectInputObjectInfo item)
    {
        if (item.InputCategory == "Button") return $"Button {item.StateIndex + 1}";
        if (item.InputCategory == "POV") return $"POV {item.StateIndex + 1}";
        if (!string.IsNullOrWhiteSpace(item.Name) && !item.Name.Equals("Unknown", StringComparison.OrdinalIgnoreCase)) return item.Name;
        if (item.UsagePage == 0x01)
        {
            string? usage = item.Usage switch
            {
                0x30 => "X", 0x31 => "Y", 0x32 => "Z", 0x33 => "Rotation X", 0x34 => "Rotation Y", 0x35 => "Rotation Z",
                0x36 => "Slider", 0x37 => "Dial", 0x38 => "Wheel", 0x39 => "Hat switch", _ => null
            };
            if (usage is not null) return $"{usage} axis";
        }
        return item.InputCategory switch
        {
            "Axis" => $"Axis {item.StateIndex + 1}",
            "Button" => $"Button {item.StateIndex + 1}",
            "POV" => $"POV {item.StateIndex + 1}",
            _ => item.ObjectType
        };
    }


    private static string BuildTechnicalDetails(DeviceEntry device)
    {
        var text = new StringBuilder();
        text.AppendLine($"INPUT PROVIDER: {device.Provider}");
        if (device.Provider == "Windows.Gaming.Input")
        {
            text.AppendLine($"Name: {device.Name}");
            text.AppendLine($"Windows device ID: {device.RawGameControllerId}");
            text.AppendLine($"Hardware VID/PID: {device.HardwareVendorId}/{device.HardwareProductId}");
            text.AppendLine(device.ButtonCountDetail);
            text.AppendLine(device.AxisCountDetail);
            text.AppendLine(device.HatCountDetail);
            text.AppendLine("Controls are anonymous indices supplied by Windows; physical labels are not inferred.");
            text.AppendLine("DirectInput inventory remains separately included in the report.");
            return text.ToString();
        }
        text.AppendLine($"Instance name: {device.Name}");
        text.AppendLine($"Product name: {device.ProductName}");
        text.AppendLine($"Instance GUID: {device.InstanceGuid}");
        text.AppendLine($"Product GUID: {device.ProductGuid}");
        text.AppendLine($"VID/PID inferred from DirectInput product GUID: {device.DirectInputVendorId}/{device.DirectInputProductId}");
        text.AppendLine($"DirectInput device type: {device.CapabilityDeviceType}; subtype: {device.CapabilitySubtype}; HID: {device.IsHidDevice}; flags: {device.CapabilityFlags}");
        text.AppendLine(device.ButtonCountDetail);
        text.AppendLine(device.AxisCountDetail);
        text.AppendLine(device.HatCountDetail);
        text.AppendLine();
        text.AppendLine("ENUMERATED DIRECTINPUT OBJECTS");
        text.AppendLine("All index | Input type | State index | Type flags | Name | Offset | Usage page | Usage | Object GUID | Instance | Collection | Designator | Report | Dimension | Exponent | Aspect | Force feedback");
        foreach (var item in device.Objects)
            text.AppendLine($"{item.EnumerationIndex} | {item.InputCategory} | {item.StateIndex} | {item.ObjectType} | {item.Name} | {item.Offset} | 0x{item.UsagePage:X4} | 0x{item.Usage:X4} | {item.ObjectGuid} | {item.ObjectInstanceNumber} | {item.CollectionNumber} | {item.DesignatorIndex} | {item.ReportId} | {item.Dimension} | {item.Exponent} | {item.Aspect} | max {item.MaximumForceFeedback}, resolution {item.ForceFeedbackResolution}");
        text.AppendLine();
        text.AppendLine($"WINDOWS HID PNP DEVICES ({device.HidDevices.Count})");
        text.AppendLine("Names and hardware identifiers are included to help correlate the DirectInput device. Instance-specific suffixes are redacted.");
        foreach (var hid in device.HidDevices)
            text.AppendLine($"{hid.Name} | {hid.Manufacturer} | VID={hid.VendorId} PID={hid.ProductId} | {hid.DeviceId} | service={hid.Service} | status={hid.Status}");
        text.AppendLine();
        text.AppendLine($"PARSED WINDOWS HID REPORT CAPABILITIES ({device.HidInterfaces.Count} interfaces)");
        text.AppendLine("These values come from HidP_GetCaps over each present HID interface; report lengths include the report ID byte where applicable.");
        foreach (var hid in device.HidInterfaces)
        {
            string relation = string.Equals(hid.VendorId, device.DirectInputVendorId, StringComparison.OrdinalIgnoreCase) && string.Equals(hid.ProductId, device.DirectInputProductId, StringComparison.OrdinalIgnoreCase) ? "MATCH" : "other interface";
            text.AppendLine($"[{relation}] VID={hid.VendorId} PID={hid.ProductId} version={hid.VersionNumber} usagePage=0x{hid.UsagePage:X4} usage=0x{hid.Usage:X4} inputBytes={hid.InputReportByteLength} inputButtonCaps={hid.InputButtonCapabilityCount} inputValueCaps={hid.InputValueCapabilityCount} inputDataIndices={hid.InputDataIndexCount} outputBytes={hid.OutputReportByteLength} featureBytes={hid.FeatureReportByteLength} outputButtonCaps={hid.OutputButtonCapabilityCount} outputValueCaps={hid.OutputValueCapabilityCount} featureButtonCaps={hid.FeatureButtonCapabilityCount} featureValueCaps={hid.FeatureValueCapabilityCount} path={hid.InterfacePath}");
        }
        if (device.EnumerationErrors.Count > 0)
        {
            text.AppendLine(); text.AppendLine("COLLECTION WARNINGS");
            foreach (var error in device.EnumerationErrors) text.AppendLine(error);
        }
        text.AppendLine();
        text.AppendLine("Data sources: SharpDX DirectInput, Windows Win32_PnPEntity, and the Windows HID parser HidP_GetCaps.");
        text.AppendLine("Individual HID input report bytes and the raw HID report descriptor bytes are not captured by this version.");
        return text.ToString();
    }

    private async void PollTimer_Tick(object? sender, EventArgs e)
    {
        var selected = _selectedDevice;
        var joystick = _joystick;
        var rawController = _rawGameController;
        if (selected is null || (joystick is null && rawController is null)) return;
        if (!await _deviceIoGate.WaitAsync(0)) return;
        try
        {
            var result = await Task.Run(() =>
            {
                if (rawController is not null) return new PollResult(ReadSnapshot(rawController), [], null);
                joystick!.Poll();
                JoystickUpdate[] buffered = [];
                string? bufferedError = null;
                try { buffered = joystick.GetBufferedData(); }
                catch (Exception ex) { bufferedError = $"{ex.GetType().Name}: {ex.Message}"; }
                int povCount = selected.PovCount > 0 ? selected.PovCount : selected.HatObjectCount;
                return new PollResult(ReadSnapshot(joystick, povCount), buffered, bufferedError);
            });
            if (!ReferenceEquals(selected, _selectedDevice)) return;
            if (result.BufferedError is not null && !_bufferReadErrorReported)
            {
                _bufferReadErrorReported = true;
                selected.EnumerationErrors = selected.EnumerationErrors.Append($"DirectInput buffered input could not be read: {result.BufferedError}").ToList();
            }
            if (_capture is null && InputStatesEqual(_lastSnapshot, result.Snapshot))
            {
                _lastSnapshot = result.Snapshot;
                return;
            }
            var snapshot = result.Snapshot;
            UpdateLiveState(snapshot);
            if (_capture is not null)
            {
                RecordBufferedUpdates(result.BufferedUpdates, snapshot.TimestampUtc);
                RecordSnapshot(snapshot);
            }
            else _lastSnapshot = snapshot;
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(selected, _selectedDevice)) return;
            FooterStatusText.Text = $"Input polling error: {ex.GetType().Name}: {ex.Message}. Try Refresh devices.";
            selected.EnumerationErrors = selected.EnumerationErrors.Append($"Live input polling failed: {ex.GetType().Name}: {ex.Message}").ToList();
            StopCapture();
            _pollTimer.Stop();
        }
        finally { _deviceIoGate.Release(); }
    }

    private static bool InputStatesEqual(InputSnapshot? previous, InputSnapshot current) =>
        previous is not null && previous.Buttons.AsSpan().SequenceEqual(current.Buttons) &&
        previous.Axes.Count == current.Axes.Count && previous.Axes.All(pair => current.Axes.GetValueOrDefault(pair.Key, int.MinValue) == pair.Value) &&
        previous.Pov.Length == current.Pov.Length && previous.Pov.Zip(current.Pov).All(pair => pair.First.RawValue == pair.Second.RawValue);

    private static InputSnapshot ReadSnapshot(Joystick joystick, int povCount)
    {
        var state = joystick.GetCurrentState();
        var sliders = state.Sliders ?? [];
        var pov = state.PointOfViewControllers ?? [];
        return new InputSnapshot
        {
            TimestampUtc = DateTime.UtcNow,
            InputProvider = "DirectInput",
            Buttons = (state.Buttons ?? []).Select(value => value).ToArray(),
            Axes = new Dictionary<string, int>
            {
                ["X"] = state.X, ["Y"] = state.Y, ["Z"] = state.Z,
                ["RotationX"] = state.RotationX, ["RotationY"] = state.RotationY, ["RotationZ"] = state.RotationZ
            }.Concat(sliders.Select((value, index) => new KeyValuePair<string, int>($"Slider{index + 1}", value))).ToDictionary(p => p.Key, p => p.Value),
            Pov = pov.Take(Math.Clamp(povCount, 0, pov.Length))
                .Select((value, index) => new PovState { Index = index + 1, RawValue = value, Direction = PovDirection(value) }).ToArray(),
            ExtendedState = ReadApiValues(state)
        };
    }

    private static InputSnapshot ReadSnapshot(RawGameController controller)
    {
        bool[] buttons = new bool[controller.ButtonCount];
        GameControllerSwitchPosition[] switches = new GameControllerSwitchPosition[controller.SwitchCount];
        double[] axes = new double[controller.AxisCount];
        controller.GetCurrentReading(buttons, switches, axes);
        return new InputSnapshot
        {
            TimestampUtc = DateTime.UtcNow,
            InputProvider = "Windows.Gaming.Input RawGameController",
            Buttons = buttons,
            Axes = axes.Select((value, index) => new KeyValuePair<string, int>($"Axis{index + 1}", (int)Math.Round(Math.Clamp(value, 0d, 1d) * 65535d))).ToDictionary(item => item.Key, item => item.Value),
            Pov = switches.Select((value, index) =>
            {
                string direction = value.ToString();
                int rawValue = direction switch
                {
                    "Up" => 0, "UpRight" => 4500, "Right" => 9000, "DownRight" => 13500,
                    "Down" => 18000, "DownLeft" => 22500, "Left" => 27000, "UpLeft" => 31500,
                    _ => -1
                };
                return new PovState { Index = index + 1, RawValue = rawValue, Direction = direction };
            }).ToArray(),
            ExtendedState =
            [
                new DirectInputValue { Name = "Input provider", Value = "Windows.Gaming.Input RawGameController" },
                new DirectInputValue { Name = "Switch kinds", Value = string.Join(", ", Enumerable.Range(0, (int)controller.SwitchCount).Select(index => controller.GetSwitchKind(index).ToString())) },
                new DirectInputValue { Name = "Button labels", Value = string.Join(", ", Enumerable.Range(0, (int)controller.ButtonCount).Select(index => controller.GetButtonLabel(index).ToString())) }
            ]
        };
    }

    private static string PovDirection(int value)
    {
        if (value < 0) return "Centered";
        string[] directions = ["Up", "Up-Right", "Right", "Down-Right", "Down", "Down-Left", "Left", "Up-Left"];
        int sector = (int)Math.Round(value / 4500d, MidpointRounding.AwayFromZero) % directions.Length;
        int degrees = (int)Math.Round(value / 100d, MidpointRounding.AwayFromZero) % 360;
        return $"{directions[sector]} ({degrees}°)";
    }

    private void UpdateLiveState(InputSnapshot snapshot)
    {
        foreach (var indicator in _buttonIndicators)
        {
            int index = indicator.ButtonIndex - 1;
            bool pressed = index >= 0 && index < snapshot.Buttons.Length && snapshot.Buttons[index];
            indicator.SetPressed(pressed);
        }
        int pressedCount = snapshot.Buttons.Count(button => button);
        if (_joystickLayoutProfile is null || !_joystickLayoutProfile.Controls.SelectMany(control => control.Inputs).Any(input => TryReadButton(input.Value, out _)))
        {
            while (_buttonIndicators.Count < snapshot.Buttons.Length)
            {
                int index = _buttonIndicators.Count + 1;
                var indicator = new ButtonIndicator(index, CatalogLabelForButton(index));
                indicator.SetPressed(snapshot.Buttons[index - 1]);
                _buttonIndicators.Add(indicator);
            }
        }
        string heldText = $"{pressedCount} held · state array has {snapshot.Buttons.Length} entries";
        if (HeldCountText.Text != heldText) HeldCountText.Text = heldText;
        string stateCount = snapshot.Buttons.Length.ToString();
        if (StateCountText.Text != stateCount) StateCountText.Text = stateCount;
        foreach (var axis in _axisMonitors)
            if (snapshot.Axes.TryGetValue(axis.Key, out int value)) axis.Update(value);
        string switchKind = snapshot.InputProvider == "DirectInput" ? "POV" : "Switch";
        if (_povMonitors.Count != snapshot.Pov.Length || _povMonitorKind != switchKind)
        {
            _povMonitors.Clear();
            _povMonitorKind = switchKind;
            foreach (var pov in snapshot.Pov)
                _povMonitors.Add(new PovMonitorViewModel(pov.Index, pov.RawValue, pov.Direction, switchKind));
        }
        else
        {
            for (int i = 0; i < snapshot.Pov.Length; i++)
                _povMonitors[i].Update(snapshot.Pov[i].RawValue, snapshot.Pov[i].Direction);
        }
        UpdateGimbalDot(snapshot);
        UpdateLayoutMarkers(snapshot);
        if (_capture is not null) UpdateTourProgress();
        if (_capture is not null)
        {
            foreach (var control in _joystickLayoutProfile?.Controls ?? [])
                foreach (var input in control.Inputs)
                    if (IsInputActive(input.Value, snapshot)) _observedLayoutInputs.Add(input.Value);
            CaptureStatusText.Text = $"Recording · {_capture.Snapshots.Count} samples · {_capture.Events.Count} changes";
            EventCountText.Text = $"{_capture.Events.Count} captured";
        }
    }

    private void UpdateGimbalDot(InputSnapshot? snapshot)
    {
        if (snapshot is null) return;
        double x = _axisMonitors.FirstOrDefault(axis => axis.Key.Equals("X", StringComparison.OrdinalIgnoreCase))?.SignedDeflection ?? 0;
        double y = _axisMonitors.FirstOrDefault(axis => axis.Key.Equals("Y", StringComparison.OrdinalIgnoreCase))?.SignedDeflection ?? 0;
        double left = 62 + Math.Clamp(x, -100, 100) * 0.44 - 4.5;
        double top = 62 - Math.Clamp(y, -100, 100) * 0.44 - 4.5;
        if (Math.Abs(Canvas.GetLeft(GimbalDot) - left) > 0.01) Canvas.SetLeft(GimbalDot, left);
        if (Math.Abs(Canvas.GetTop(GimbalDot) - top) > 0.01) Canvas.SetTop(GimbalDot, top);
    }

    private void StartCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDevice is null || _lastSnapshot is null) return;
        try { _ = _joystick?.GetBufferedData(); } catch { }
        _capture = new CaptureSession
        {
            StartedUtc = DateTime.UtcNow,
            DeviceInstanceGuid = _selectedDevice.InstanceGuid,
            DeviceName = _selectedDevice.Name,
            Baseline = _lastSnapshot,
            DirectInputBufferSize = _selectedDevice.BufferedInputBufferSizeActual
        };
        _observedLayoutInputs.Clear();
        TourProgressText.Text = "0 profile inputs observed";
        TourProgressBar.Value = 0;
        _capture.Events.Add(new InputEvent
        {
            TimestampUtc = _capture.StartedUtc,
            Control = "Baseline",
            Value = DescribeSnapshot(_lastSnapshot),
            Kind = "baseline"
        });
        _capture.Snapshots.Add(_lastSnapshot);
        LastCapture = _capture;
        _visibleEvents.Clear();
        AddVisibleEvent($"Baseline recorded: {DescribeSnapshot(_lastSnapshot)}");
        CaptureInstruction.Text = "Tour each control one at a time: press and release every button; move each analog control (sticks, triggers, throttle levers, sliders, and rotary controls) through its range and back; then cycle each hat or selector through every position. Only observed input changes can be included in the capture. Buttons held in the baseline need to be released and pressed to verify them. Stop the check when finished.";
        StartCaptureButton.IsEnabled = false;
        StopCaptureButton.IsEnabled = true;
        CaptureStatusText.Text = "Recording input changes";
        FooterStatusText.Text = "Guided check started. Test the controls now; the window records changes locally in memory.";
        EventCountText.Text = "1 captured";
    }

    private async void StopCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        StopCapture();
        await SaveAutomaticReportIfRequestedAsync();
    }

    private void StopCapture()
    {
        if (_capture is not null)
        {
            _capture.EndedUtc = DateTime.UtcNow;
            _capture.AxisSummaries = BuildAxisSummaries(_selectedDevice, _capture.Snapshots);
            LastCapture = _capture;
            UpdateTourProgress(completed: true);
            _capture = null;
            CaptureStatusText.Text = "Check stopped · results kept in memory";
            FooterStatusText.Text = $"Guided check stopped at {DateTime.Now:T}. Review the event list, then save a report.";
        }
        StopCaptureButton.IsEnabled = false;
        StartCaptureButton.IsEnabled = _selectedDevice is not null && (_joystick is not null || _rawGameController is not null);
        if (_selectedDevice is null) CaptureStatusText.Text = "Not recording";
    }

    private void RecordSnapshot(InputSnapshot current)
    {
        if (_capture is null || _lastSnapshot is null) return;
        var previous = _lastSnapshot;
        for (int i = 0; i < current.Buttons.Length; i++)
        {
            bool wasPressed = i < previous.Buttons.Length && previous.Buttons[i];
            bool isPressed = current.Buttons[i];
            if (wasPressed != isPressed) AddEvent(new InputEvent { TimestampUtc = current.TimestampUtc, Control = $"Button {i + 1}", Value = isPressed ? "pressed" : "released", Kind = "button" });
        }
        foreach (var axis in current.Axes)
        {
            int before = previous.Axes.GetValueOrDefault(axis.Key, axis.Value);
            if (Math.Abs(axis.Value - before) >= 900) AddEvent(new InputEvent { TimestampUtc = current.TimestampUtc, Control = axis.Key, Value = axis.Value.ToString(), Kind = "axis" });
        }
        for (int i = 0; i < current.Pov.Length; i++)
        {
            int before = i < previous.Pov.Length ? previous.Pov[i].RawValue : -1;
            if (current.Pov[i].RawValue != before) AddEvent(new InputEvent { TimestampUtc = current.TimestampUtc, Control = $"POV {i + 1}", Value = $"{current.Pov[i].Direction} (raw {current.Pov[i].RawValue})", Kind = "pov" });
        }
        if (_capture.Snapshots.Count < 1800 && (current.TimestampUtc - _capture.Snapshots[^1].TimestampUtc).TotalMilliseconds >= 250)
            _capture.Snapshots.Add(current);
        _lastSnapshot = current;
    }

    private void RecordBufferedUpdates(IEnumerable<JoystickUpdate> updates, DateTime polledAtUtc)
    {
        if (_capture is null || _selectedDevice is null) return;
        foreach (var update in updates)
        {
            var obj = _selectedDevice.Objects.FirstOrDefault(item => item.Offset == update.RawOffset);
            var bufferedEvent = new DirectInputBufferedEvent
            {
                TimestampUtc = polledAtUtc,
                DeviceTimestamp = update.Timestamp,
                Sequence = update.Sequence,
                Offset = update.RawOffset,
                ObjectName = obj?.Name ?? "Unmapped DirectInput object",
                ObjectCategory = obj?.InputCategory ?? "Unknown",
                Value = update.Value
            };
            _capture.BufferedEvents.Add(bufferedEvent);
            AddEvent(new InputEvent
            {
                TimestampUtc = polledAtUtc,
                Kind = "directinput-buffer",
                Control = $"{bufferedEvent.ObjectCategory} {bufferedEvent.ObjectName} (offset {bufferedEvent.Offset})",
                Value = bufferedEvent.Value.ToString()
            });
        }
    }

    private void AddEvent(InputEvent inputEvent)
    {
        if (_capture is null) return;
        _capture.Events.Add(inputEvent);
        AddVisibleEvent($"{inputEvent.TimestampUtc.ToLocalTime():HH:mm:ss.fff}  {inputEvent.Control}: {inputEvent.Value}");
    }

    private void AddVisibleEvent(string text)
    {
        _visibleEvents.Insert(0, text);
        while (_visibleEvents.Count > 30) _visibleEvents.RemoveAt(_visibleEvents.Count - 1);
    }

    private static string DescribeSnapshot(InputSnapshot snapshot)
    {
        string held = string.Join(", ", snapshot.Buttons.Select((pressed, index) => (pressed, index)).Where(x => x.pressed).Select(x => $"Button {x.index + 1}"));
        string hats = string.Join(", ", snapshot.Pov.Select(p => $"POV {p.Index}={p.Direction}"));
        return $"{snapshot.Buttons.Length} button-state entries; held at start: {(held.Length == 0 ? "none" : held)}; {hats}";
    }

    private static string? GetReportOutputPath(string[] arguments)
    {
        for (int index = 0; index < arguments.Length; index++)
        {
            if (arguments[index].Equals("--report-out", StringComparison.OrdinalIgnoreCase) && index + 1 < arguments.Length)
                return arguments[index + 1];
            if (arguments[index].StartsWith("--report-out=", StringComparison.OrdinalIgnoreCase))
                return arguments[index]["--report-out=".Length..].Trim('"');
        }
        return null;
    }

    private async Task SaveAutomaticReportIfRequestedAsync()
    {
        if (string.IsNullOrWhiteSpace(_reportOutputPath) || _selectedDevice is null) return;
        try
        {
            _directInputInventory = await Task.Run(EnumerateDetailedDirectInputInventory);
            var report = BuildReport();
            string path = Path.GetFullPath(_reportOutputPath);
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            await Task.Run(() => WriteArchive(path, report));
            FooterStatusText.Text = $"Diagnostic report written to {path}";
        }
        catch (Exception ex)
        {
            FooterStatusText.Text = $"Automatic report save failed: {ex.GetType().Name}: {ex.Message}";
        }
    }

    private static List<AxisObservation> BuildAxisSummaries(DeviceEntry? device, IEnumerable<InputSnapshot> snapshots)
    {
        var samples = snapshots.ToArray();
        if (device is null || samples.Length == 0) return [];
        var summaries = new List<AxisObservation>();
        foreach (var axis in device.Objects.Where(item => item.InputCategory == "Axis" && item.StateValueKey is not null))
        {
            string key = axis.StateValueKey!;
            int[] values = samples.Where(sample => sample.Axes.ContainsKey(key)).Select(sample => sample.Axes[key]).ToArray();
            if (values.Length == 0) continue;
            string? rangeText = axis.Properties.FirstOrDefault(property => property.Name == "Range")?.Value;
            var (rangeMinimum, rangeMaximum) = ParseInputRange(rangeText);
            double? baselinePositionPercent = null;
            double? observedRangeCoveragePercent = null;
            if (rangeMinimum is int minimum && rangeMaximum is int maximum && maximum > minimum)
            {
                baselinePositionPercent = (values[0] - minimum) * 100d / (maximum - minimum);
                observedRangeCoveragePercent = (values.Max() - (double)values.Min()) * 100d / (maximum - minimum);
            }
            summaries.Add(new AxisObservation
            {
                ObjectName = axis.Name,
                StateValueKey = key,
                UsagePage = axis.UsagePage,
                Usage = axis.Usage,
                ExpectedDirectInputRange = rangeText,
                ConfiguredMinimum = rangeMinimum,
                ConfiguredMaximum = rangeMaximum,
                SampleCount = values.Length,
                BaselineValue = values[0],
                BaselinePositionPercent = baselinePositionPercent,
                MinimumObserved = values.Min(),
                MaximumObserved = values.Max(),
                ObservedSpanMidpoint = values.Min() + ((long)values.Max() - values.Min()) / 2,
                ObservedRangeCoveragePercent = observedRangeCoveragePercent,
                FinalValue = values[^1]
            });
        }
        return summaries;
    }

    private static (int? Minimum, int? Maximum) ParseInputRange(string? value)
    {
        int? minimum = null;
        int? maximum = null;
        if (string.IsNullOrWhiteSpace(value)) return (minimum, maximum);
        foreach (string part in value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || !int.TryParse(pair[1], out int number)) continue;
            if (pair[0].Equals("Minimum", StringComparison.OrdinalIgnoreCase)) minimum = number;
            if (pair[0].Equals("Maximum", StringComparison.OrdinalIgnoreCase)) maximum = number;
        }
        return (minimum, maximum);
    }

    private async void SaveReportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDevice is null) return;
        if (_capture is not null) StopCapture();
        string summary = $"Device: {_selectedDevice.Name}\nSelected input provider: {_selectedDevice.Provider}.\nReported controls: {_selectedDevice.ReportedButtonCount} buttons, {_selectedDevice.ReportedAxisCount} axes, {_selectedDevice.ReportedSwitchCount} switches/POVs.\nDirectInput button objects: {_selectedDevice.ButtonObjectCount}.\nAttached DirectInput devices inventoried: {_directInputInventory.Count}.\nWindows HID devices listed: {_selectedDevice.HidDevices.Count}; HID interfaces with parsed descriptor capabilities: {_selectedDevice.HidInterfaces.Count}.\nCaptured events: {_capture?.Events.Count ?? LastCapture?.Events.Count ?? 0}; DirectInput buffered events: {_capture?.BufferedEvents.Count ?? LastCapture?.BufferedEvents.Count ?? 0}; snapshots: {_capture?.Snapshots.Count ?? LastCapture?.Snapshots.Count ?? 0}.\n\nThe archive preserves the full attached DirectInput inventory and its device/object properties. Live snapshots identify their input provider. DirectInput buffered changes and force-feedback details are included when available from the selected DirectInput device. Keyboard and pointer devices are inventoried but their input is not recorded. Raw HID input report bytes are not included.\n\nNothing is uploaded. Choose where to save the archive. Review this summary before continuing.";
        if (MessageBox.Show(this, summary, "Review diagnostic report", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;

        var dialog = new SaveFileDialog
        {
            Title = "Save Kontrol Device Inspector report",
            FileName = $"Kontrol-Device-Report-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
            Filter = "Diagnostic archive (*.zip)|*.zip",
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            BeginBackgroundActivity("Collecting detailed DirectInput diagnostics…");
            SaveReportButton.IsEnabled = false;
            List<DirectInputDeviceInventory> fullInventory;
            try { fullInventory = await Task.Run(EnumerateDetailedDirectInputInventory); }
            finally
            {
                EndBackgroundActivity();
                SaveReportButton.IsEnabled = true;
            }
            _directInputInventory = fullInventory;
            var report = BuildReport();
            await Task.Run(() => WriteArchive(dialog.FileName, report));
            MessageBox.Show(this, $"Report saved locally:\n{dialog.FileName}\n\nAttach this ZIP to your support reply. It has not been sent anywhere.", "Report saved", MessageBoxButton.OK, MessageBoxImage.Information);
            FooterStatusText.Text = "Diagnostic archive saved locally. Attach the ZIP to your support reply.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"The report could not be saved.\n\n{ex.GetType().Name}: {ex.Message}", "Save failed", MessageBoxButton.OK, MessageBoxImage.Error);
            FooterStatusText.Text = $"Report save failed: {ex.Message}";
        }
    }

    private DeviceDiagnosticReport BuildReport()
    {
        var device = _selectedDevice!;
        var capture = _capture ?? LastCapture;
        if (capture is not null) capture.AxisSummaries = BuildAxisSummaries(device, capture.Snapshots);
        string? forceFeedbackState = null;
        string? forceFeedbackStateError = null;
        try { forceFeedbackState = _joystick?.GetForceFeedbackState().ToString(); }
        catch (Exception ex) { forceFeedbackStateError = $"{ex.GetType().Name}: {ex.Message}"; }
        return new DeviceDiagnosticReport
        {
            SchemaVersion = "1.0",
            CreatedUtc = DateTime.UtcNow,
            Tool = new ToolInfo
            {
                Name = "Kontrol Device Inspector",
                Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown",
                Runtime = RuntimeInformation.FrameworkDescription,
                OperatingSystem = RuntimeInformation.OSDescription,
                OperatingSystemArchitecture = RuntimeInformation.OSArchitecture.ToString(),
                ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
                DirectInputAssemblyVersion = typeof(DirectInput).Assembly.GetName().Version?.ToString() ?? "unknown",
                SharpDxAssemblyVersion = typeof(SharpDX.ComObject).Assembly.GetName().Version?.ToString() ?? "unknown"
            },
            Device = device,
            LatestState = _lastSnapshot,
            Capture = capture,
            DirectInputDevices = _directInputInventory,
            ForceFeedbackState = forceFeedbackState,
            ForceFeedbackStateError = forceFeedbackStateError,
            Notes = [
                "Collection is local. A temporary DirectInput event buffer is set on this application's device instance only; it is not saved as device configuration and no data is uploaded.",
                "Instance-specific suffixes in Windows HID PnP device paths are redacted.",
                "The report inventories all attached DirectInput device classes and records device properties, capabilities, object properties, supported force-feedback effects, and available joystick-state fields.",
                "DirectInput device and object property getters are read individually. Unsupported or unavailable properties include an error instead of being omitted silently.",
                "Keyboard and pointer devices are inventoried only; their input is not recorded.",
                "Parsed HID report capability summaries are included. Individual HID input report bytes and the raw HID report descriptor bytes are not captured.",
                "Button and axis indices reflect the order exposed by the DirectInput object enumeration in this report.",
                "Axis observations summarize samples from the guided check. They show numeric increase/decrease; physical direction (left/right/up/down) is not inferred without a labeled movement step.",
                device.Provider == "DirectInput"
                    ? "The live sample uses DirectInput's standard joystick state format. Extra/custom DirectInput objects are fully inventoried, but may not have a dedicated value in this standard state structure."
                    : "Windows.Gaming.Input provides a supplemental generic live sample when the selected controller is not represented by the DirectInput live path. It is sampled every 100 ms, so very brief state changes may be missed. The complete DirectInput inventory remains included separately."
            ]
        };
    }

    private CaptureSession? LastCapture { get; set; }

    private static void WriteArchive(string path, DeviceDiagnosticReport report)
    {
        string json = JsonSerializer.Serialize(report, ReportJsonOptions);
        using var file = File.Create(path);
        using var zip = new ZipArchive(file, ZipArchiveMode.Create);
        WriteEntry(zip, "diagnostic-report.json", json);
        string events = report.Capture is null
            ? "timestamp_utc,kind,control,value\r\n"
            : "timestamp_utc,kind,control,value\r\n" + string.Join("\r\n", report.Capture.Events.Select(e => $"{Csv(e.TimestampUtc.ToString("O"))},{Csv(e.Kind)},{Csv(e.Control)},{Csv(e.Value)}"));
        WriteEntry(zip, "input-events.csv", events);
        string snapshots = report.Capture is null
            ? ""
            : string.Join("\n", report.Capture.Snapshots.Select(s => JsonSerializer.Serialize(s, ReportJsonOptions)));
        WriteEntry(zip, "input-snapshots.jsonl", snapshots);
        string bufferedEvents = report.Capture is null
            ? "timestamp_utc,device_timestamp,sequence,offset,category,object_name,value\r\n"
            : "timestamp_utc,device_timestamp,sequence,offset,category,object_name,value\r\n" + string.Join("\r\n", report.Capture.BufferedEvents.Select(e => $"{Csv(e.TimestampUtc.ToString("O"))},{e.DeviceTimestamp},{e.Sequence},{e.Offset},{Csv(e.ObjectCategory)},{Csv(e.ObjectName)},{e.Value}"));
        WriteEntry(zip, "directinput-buffered-events.csv", bufferedEvents);
        WriteEntry(zip, "README.txt", "Kontrol Device Inspector diagnostic archive\r\n\r\nStart with diagnostic-report.json for Windows/runtime data, all attached DirectInput device classes, device and object properties, capabilities, force-feedback support, and HID metadata. input-events.csv lists button, axis, and POV changes during the guided check. directinput-buffered-events.csv contains DirectInput's buffered object offset/value events, which can preserve brief presses and extra-object changes between state samples. input-snapshots.jsonl contains periodic DirectInput joystick-state samples. Axis summaries include configured range, baseline position, observed minimum/maximum, observed span midpoint, and observed range coverage.\r\n\r\nKeyboard and pointer devices are inventoried only; their input is not captured. Review this archive before sharing. Device instance-specific suffixes are redacted. The archive is created locally and is never uploaded by this tool. Raw HID descriptor bytes and individual HID input reports are not included.\r\n");
    }

    private static readonly JsonSerializerOptions ReportJsonOptions = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private async Task DisposeSelectedDeviceAsync()
    {
        _pollTimer.Stop();
        await _deviceIoGate.WaitAsync();
        try
        {
            var previous = DetachDeviceSession();
            if (previous is not null) await Task.Run(() => DisposeDeviceSession(previous));
        }
        finally { _deviceIoGate.Release(); }
    }

    private sealed record EnumerationResult(List<DeviceEntry> Devices, List<string> Errors, List<DirectInputDeviceInventory> DirectInputDevices);
    private sealed record OpenedDeviceSession(DirectInput? DirectInput, Joystick? Joystick, RawGameController? RawGameController, InputSnapshot? Snapshot);
    private sealed record PollResult(InputSnapshot Snapshot, JoystickUpdate[] BufferedUpdates, string? BufferedError);
}

public sealed class DeviceEntry
{
    public string Provider { get; init; } = "DirectInput";
    [JsonIgnore]
    public string RawGameControllerId { get; init; } = "";
    public string Name { get; init; } = "";
    public string ApiLabel { get; init; } = "";
    public string InstanceGuid { get; init; } = "";
    public string ProductGuid { get; init; } = "";
    public string DirectInputVendorId { get; init; } = "";
    public string DirectInputProductId { get; init; } = "";
    public string HardwareVendorId { get; init; } = "";
    public string HardwareProductId { get; init; } = "";
    public string ProductName { get; init; } = "";
    public int RawCapabilityButtonCount { get; init; }
    public string CapabilityFlags { get; init; } = "";
    public string CapabilityDeviceType { get; init; } = "";
    public int CapabilitySubtype { get; init; }
    public bool IsHidDevice { get; init; }
    public List<DirectInputValue> CapabilityValues { get; init; } = [];
    public List<DirectInputValue> DeviceInformation { get; init; } = [];
    public List<DirectInputValue> DeviceProperties { get; init; } = [];
    public List<DirectInputEffectInfo> ForceFeedbackEffects { get; init; } = [];
    public string? ForceFeedbackEffectError { get; init; }
    public int ReportedButtonCount { get; init; }
    public int ReportedAxisCount { get; init; }
    public int ReportedSwitchCount { get; init; }
    public int BufferedInputBufferSizeRequested { get; set; }
    public int? BufferedInputBufferSizeActual { get; set; }
    public bool BufferedInputBufferSizeConfigured { get; set; }
    public string? BufferedInputBufferSizeError { get; set; }
    public List<DirectInputValue> RuntimeDeviceProperties { get; set; } = [];
    public int ButtonObjectCount { get; init; }
    public int AxisCount { get; init; }
    public int AxisObjectCount { get; init; }
    public int PovCount { get; init; }
    public int HatObjectCount { get; init; }
    public string ButtonCountDetail { get; init; } = "";
    public string AxisCountDetail { get; init; } = "";
    public string HatCountDetail { get; init; } = "";
    public List<DirectInputObjectInfo> Objects { get; init; } = [];
    public List<PnpDeviceInfo> HidDevices { get; init; } = [];
    public List<HidReportInfo> HidInterfaces { get; set; } = [];
    public List<string> EnumerationErrors { get; set; } = [];
}

public sealed class AxisMonitorViewModel(string key, string name, string semanticLabel, int minimum, int maximum, bool isSigned) : System.ComponentModel.INotifyPropertyChanged
{
    private double _positionPercent = 50;
    private int _rawValue;
    private string _detail = "";
    private string _positionLabel = "—";
    private bool _hasValue;

    public string Key { get; } = key;
    public string Name { get; } = name;
    public bool IsSigned { get; } = isSigned;
    public double PositionPercent => _positionPercent;
    public double SignedDeflection => (_positionPercent * 2) - 100;
    public string Detail => _detail;
    public string PositionLabel => _positionLabel;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void Update(int value)
    {
        if (_hasValue && _rawValue == value) return;
        _hasValue = true;
        _rawValue = value;
        _positionPercent = Math.Clamp((value - (double)minimum) * 100d / Math.Max(1, (double)maximum - minimum), 0, 100);
        _detail = $"{semanticLabel} · {_rawValue}";
        double roundedDeflection = Math.Round(SignedDeflection);
        _positionLabel = IsSigned
            ? roundedDeflection == 0 ? "0%" : $"{(roundedDeflection > 0 ? "+" : "−")}{Math.Abs(roundedDeflection):00}%"
            : $"{_positionPercent:00}%";
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(PositionPercent)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(SignedDeflection)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Detail)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(PositionLabel)));
    }
}

public sealed class PovMonitorViewModel(int index, int rawValue, string direction, string kind = "POV") : System.ComponentModel.INotifyPropertyChanged
{
    public string Name { get; } = $"{kind} {index}";
    private int _rawValue = rawValue;
    private string _direction = direction;
    public int RawValue => _rawValue;
    public string Direction => _direction;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void Update(int rawValue, string direction)
    {
        if (_rawValue != rawValue)
        {
            _rawValue = rawValue;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(RawValue)));
        }
        if (_direction != direction)
        {
            _direction = direction;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Direction)));
        }
    }
}

public sealed class AxisTrack : FrameworkElement
{
    private static readonly Brush TrackBrush = CreateBrush(30, 41, 59);
    private static readonly Brush CenterBrush = CreateBrush(100, 116, 139);
    private static readonly Brush FillBrush = CreateBrush(94, 92, 230);

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(AxisTrack), new FrameworkPropertyMetadata(50d, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty IsSignedProperty = DependencyProperty.Register(
        nameof(IsSigned), typeof(bool), typeof(AxisTrack), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public bool IsSigned { get => (bool)GetValue(IsSignedProperty); set => SetValue(IsSignedProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0) return;
        var track = new Rect(0, (height - 6) / 2, width, 6);
        drawingContext.DrawRoundedRectangle(TrackBrush, null, track, 3, 3);
        double position = width * Math.Clamp(Progress, 0, 100) / 100d;
        if (IsSigned)
        {
            double center = width / 2;
            double start = Math.Min(center, position);
            double fillWidth = Math.Abs(position - center);
            if (fillWidth > 0) drawingContext.DrawRoundedRectangle(FillBrush, null, new Rect(start, track.Y, fillWidth, track.Height), 3, 3);
            drawingContext.DrawRectangle(CenterBrush, null, new Rect(center - 0.5, track.Y - 1, 1, track.Height + 2));
        }
        else if (position > 0)
        {
            drawingContext.DrawRoundedRectangle(FillBrush, null, new Rect(0, track.Y, position, track.Height), 3, 3);
        }
    }

    private static Brush CreateBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class PovCompass : FrameworkElement
{
    private static readonly Brush BackgroundBrush = CreateBrush(11, 16, 27);
    private static readonly Brush BorderBrush = CreateBrush(51, 65, 85);
    private static readonly Brush CenterBrush = CreateBrush(71, 85, 105);
    private static readonly Brush ActiveBrush = CreateBrush(52, 211, 153);

    public static readonly DependencyProperty RawValueProperty = DependencyProperty.Register(
        nameof(RawValue), typeof(int), typeof(PovCompass), new FrameworkPropertyMetadata(-1, FrameworkPropertyMetadataOptions.AffectsRender));

    public int RawValue { get => (int)GetValue(RawValueProperty); set => SetValue(RawValueProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        double center = size / 2;
        double radius = center - 1;
        drawingContext.DrawEllipse(BackgroundBrush, new Pen(BorderBrush, 1), new Point(center, center), radius, radius);
        double dotX = center;
        double dotY = center;
        Brush dotBrush = CenterBrush;
        if (RawValue >= 0)
        {
            double angle = RawValue / 100d * Math.PI / 180d;
            double dotRadius = Math.Max(0, radius - 5);
            dotX += Math.Sin(angle) * dotRadius;
            dotY -= Math.Cos(angle) * dotRadius;
            dotBrush = ActiveBrush;
        }
        drawingContext.DrawEllipse(dotBrush, null, new Point(dotX, dotY), 3, 3);
    }

    private static Brush CreateBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class ButtonIndicator(int number, string catalogLabel = "") : System.ComponentModel.INotifyPropertyChanged
{
    private bool _pressed;
    private string _catalogLabel = catalogLabel;
    private static readonly Brush PressedBackground = ButtonBrush("#664F3210");
    private static readonly Brush PressedBorder = ButtonBrush("#FFF59E0B");
    private static readonly Brush MappedBackground = ButtonBrush("#332D2A67");
    private static readonly Brush IdleBackground = ButtonBrush("#FF121622");
    private static readonly Brush IdleBorder = ButtonBrush("#FF263149");
    private static readonly Brush MappedBorder = ButtonBrush("#FF5E5CE6");
    private static readonly Brush TextActive = ButtonBrush("#FFF8FAFC");
    private static readonly Brush TextMuted = ButtonBrush("#FF94A3B8");
    public int ButtonIndex => number;
    public string Label => number.ToString();
    public string CatalogLabel => _catalogLabel;
    public Brush TileBackground => _pressed ? PressedBackground : _catalogLabel.Length > 0 ? MappedBackground : IdleBackground;
    public Brush TileBorder => _pressed ? PressedBorder : _catalogLabel.Length > 0 ? MappedBorder : IdleBorder;
    public Brush LabelForeground => _pressed ? TextActive : TextMuted;
    public Wpf.Ui.Controls.ControlAppearance Appearance => _pressed
        ? Wpf.Ui.Controls.ControlAppearance.Primary
        : Wpf.Ui.Controls.ControlAppearance.Secondary;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    public void SetCatalogLabel(string value)
    {
        if (_catalogLabel == value) return;
        _catalogLabel = value;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(CatalogLabel)));
        if (_pressed) return;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(TileBackground)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(TileBorder)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(LabelForeground)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Appearance)));
    }
    public void SetPressed(bool value)
    {
        if (_pressed == value) return;
        _pressed = value;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Appearance)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(TileBackground)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(TileBorder)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(LabelForeground)));
    }

    private static Brush ButtonBrush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }
}

public sealed class DirectInputObjectInfo
{
    public int EnumerationIndex { get; init; }
    public string Name { get; init; } = "";
    public int Offset { get; init; }
    public int Usage { get; init; }
    public int UsagePage { get; init; }
    public string ObjectGuid { get; init; } = "";
    public string ObjectType { get; init; } = "";
    public string InputCategory { get; init; } = "";
    public int StateIndex { get; init; } = -1;
    public int ObjectInstanceNumber { get; init; }
    public int CollectionNumber { get; init; }
    public int DesignatorIndex { get; init; }
    public int ReportId { get; init; }
    public int Dimension { get; init; }
    public int Exponent { get; init; }
    public string Aspect { get; init; } = "";
    public int MaximumForceFeedback { get; init; }
    public int ForceFeedbackResolution { get; init; }
    public string? StateValueKey { get; init; }
    public List<DirectInputValue> Properties { get; init; } = [];
    public string? PropertyReadError { get; init; }
}

public sealed class DirectInputDeviceInventory
{
    public string Name { get; init; } = "";
    public string ProductName { get; init; } = "";
    public string InstanceGuid { get; init; } = "";
    public string ProductGuid { get; init; } = "";
    public string DeviceClass { get; init; } = "";
    public int DeviceSubtype { get; init; }
    public bool IsHidDevice { get; init; }
    public List<DirectInputValue> DeviceInformation { get; init; } = [];
    public List<DirectInputValue> DeviceProperties { get; init; } = [];
    public List<DirectInputValue> Capabilities { get; set; } = [];
    public string? CapabilityError { get; set; }
    public List<DirectInputObjectInfo> Objects { get; set; } = [];
    public string? ObjectEnumerationError { get; set; }
    public List<DirectInputEffectInfo> ForceFeedbackEffects { get; set; } = [];
    public string? ForceFeedbackEffectError { get; set; }
    public string? InspectionError { get; init; }
}

public sealed class DirectInputEffectInfo
{
    public string Name { get; init; } = "";
    public string Guid { get; init; } = "";
    public string Type { get; init; } = "";
    public string StaticParameters { get; init; } = "";
    public string DynamicParameters { get; init; } = "";
}

public sealed class DirectInputValue
{
    public string Name { get; init; } = "";
    public string? Value { get; init; }
    public string? Error { get; init; }
}

public sealed class PnpDeviceInfo
{
    public string Name { get; init; } = "";
    public string Manufacturer { get; init; } = "";
    public string DeviceId { get; init; } = "";
    public string VendorId { get; init; } = "";
    public string ProductId { get; init; } = "";
    public string ClassGuid { get; init; } = "";
    public string Service { get; init; } = "";
    public string Status { get; init; } = "";
}

public sealed class HidReportInfo
{
    public string VendorId { get; init; } = "";
    public string ProductId { get; init; } = "";
    public string VersionNumber { get; init; } = "";
    public int Usage { get; init; }
    public int UsagePage { get; init; }
    public int InputReportByteLength { get; init; }
    public int OutputReportByteLength { get; init; }
    public int FeatureReportByteLength { get; init; }
    public int LinkCollectionCount { get; init; }
    public int InputButtonCapabilityCount { get; init; }
    public int InputValueCapabilityCount { get; init; }
    public int InputDataIndexCount { get; init; }
    public int OutputButtonCapabilityCount { get; init; }
    public int OutputValueCapabilityCount { get; init; }
    public int FeatureButtonCapabilityCount { get; init; }
    public int FeatureValueCapabilityCount { get; init; }
    public string InterfacePath { get; init; } = "";
    public string MetadataStatus { get; init; } = "";
}

public sealed class ToolInfo
{
    public string Name { get; init; } = "";
    public string Version { get; init; } = "";
    public string Runtime { get; init; } = "";
    public string OperatingSystem { get; init; } = "";
    public string OperatingSystemArchitecture { get; init; } = "";
    public string ProcessArchitecture { get; init; } = "";
    public string DirectInputAssemblyVersion { get; init; } = "";
    public string SharpDxAssemblyVersion { get; init; } = "";
}

public sealed class InputSnapshot
{
    public DateTime TimestampUtc { get; init; }
    public string InputProvider { get; init; } = "DirectInput";
    public bool[] Buttons { get; init; } = [];
    public Dictionary<string, int> Axes { get; init; } = [];
    public PovState[] Pov { get; init; } = [];
    public List<DirectInputValue> ExtendedState { get; init; } = [];
}

public sealed class PovState
{
    public int Index { get; init; }
    public int RawValue { get; init; }
    public string Direction { get; init; } = "";
}

public sealed class InputEvent
{
    public DateTime TimestampUtc { get; init; }
    public string Kind { get; init; } = "";
    public string Control { get; init; } = "";
    public string Value { get; init; } = "";
}

public sealed class CaptureSession
{
    public DateTime StartedUtc { get; init; }
    public DateTime? EndedUtc { get; set; }
    public string DeviceInstanceGuid { get; init; } = "";
    public string DeviceName { get; init; } = "";
    public int? DirectInputBufferSize { get; init; }
    public InputSnapshot? Baseline { get; init; }
    public List<InputEvent> Events { get; } = [];
    public List<InputSnapshot> Snapshots { get; } = [];
    public List<DirectInputBufferedEvent> BufferedEvents { get; } = [];
    public List<AxisObservation> AxisSummaries { get; set; } = [];
}

public sealed class DirectInputBufferedEvent
{
    public DateTime TimestampUtc { get; init; }
    public int DeviceTimestamp { get; init; }
    public int Sequence { get; init; }
    public int Offset { get; init; }
    public string ObjectName { get; init; } = "";
    public string ObjectCategory { get; init; } = "";
    public int Value { get; init; }
}

public sealed class AxisObservation
{
    public string ObjectName { get; init; } = "";
    public string StateValueKey { get; init; } = "";
    public int UsagePage { get; init; }
    public int Usage { get; init; }
    public string? ExpectedDirectInputRange { get; init; }
    public int? ConfiguredMinimum { get; init; }
    public int? ConfiguredMaximum { get; init; }
    public int SampleCount { get; init; }
    public int BaselineValue { get; init; }
    public double? BaselinePositionPercent { get; init; }
    public int MinimumObserved { get; init; }
    public int MaximumObserved { get; init; }
    public long ObservedSpanMidpoint { get; init; }
    public double? ObservedRangeCoveragePercent { get; init; }
    public int FinalValue { get; init; }
}

public sealed class DeviceDiagnosticReport
{
    public string SchemaVersion { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public ToolInfo? Tool { get; init; }
    public DeviceEntry? Device { get; init; }
    public InputSnapshot? LatestState { get; init; }
    public CaptureSession? Capture { get; init; }
    public List<DirectInputDeviceInventory> DirectInputDevices { get; init; } = [];
    public string? ForceFeedbackState { get; init; }
    public string? ForceFeedbackStateError { get; init; }
    public string[] Notes { get; init; } = [];
}

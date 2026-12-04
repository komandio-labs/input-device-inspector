using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Collections;
using System.Diagnostics;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SharpDX.DirectInput;
using Windows.Gaming.Input;

namespace Kontrol.DeviceInspector;

public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    private const int DirectInputBufferSize = 512;
    private const int WmDeviceChange = 0x0219;
    private const int DbtDeviceNodesChanged = 0x0007;
    private const int DbtDeviceArrival = 0x8000;
    private const int DbtDeviceRemoveComplete = 0x8004;
    private const int DeviceNotifyWindowHandle = 0;
    private const int DeviceTypeDeviceInterface = 5;
    private static readonly Guid HidDeviceInterfaceGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");
    private static readonly Guid UsbDeviceInterfaceGuid = new("A5DCBF10-6530-11D2-901F-00C04FB951ED");
    private readonly ObservableCollection<DeviceEntry> _devices = [];
    private readonly ObservableCollection<ButtonIndicator> _buttonIndicators = [];
    private readonly ObservableCollection<AxisMonitorViewModel> _axisMonitors = [];
    private readonly ObservableCollection<AxisPairMonitorViewModel> _axisPairMonitors = [];
    private readonly ObservableCollection<PovMonitorViewModel> _povMonitors = [];
    private readonly ObservableCollection<ProfileControlSummary> _profileControlSummaries = [];
    private readonly ObservableCollection<GuidedCoverageItem> _guidedCoverageItems = [];
    private string? _povMonitorKind;
    private readonly ObservableCollection<string> _visibleEvents = [];
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly DispatcherTimer _deviceChangeDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private HwndSource? _windowSource;
    private IntPtr _hidNotificationHandle;
    private IntPtr _usbNotificationHandle;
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
    private bool _rescanAfterCurrent;
    private bool _deviceNotificationsAvailable;
    private bool _hasCompletedDeviceScan;
    private bool _bufferReadErrorReported;
    private bool _creatingCustomProfile;
    private bool _suppressAxisInversionPersistence;
    private PhysicalInventory? _physicalInventory;
    private int _coverageEventCursor;
    private int _activeBackgroundOperations;
    private int _activityHideVersion;
    private DateTime _backgroundActivityStartedUtc;
    private string? _reportOutputPath;
    private ControllerCatalogSnapshot _controllerCatalog = new([], null, "Not loaded; opens when Technical details is selected");
    private Task<ControllerCatalogSnapshot>? _controllerCatalogTask;
    private DateTime _startupWorkDeferredUntilUtc;
    private JoystickLayoutProfile? _joystickLayoutProfile;
    private CustomDeviceProfile? _activeCustomProfile;
    private readonly List<(JoystickLayoutControl Control, Border Marker)> _layoutMarkers = [];
    private readonly HashSet<string> _observedLayoutInputs = new(StringComparer.OrdinalIgnoreCase);
    private InputSnapshot? _deviceBaseline;

    public MainWindow()
    {
        InitializeComponent();
        AppVersionText.Text = $"v{GetType().Assembly.GetName().Version?.ToString(3) ?? "0.1.0"}";
        _reportOutputPath = GetReportOutputPath(Environment.GetCommandLineArgs());
        DeviceList.ItemsSource = _devices;
        ButtonGrid.ItemsSource = _buttonIndicators;
        AxisMonitorList.ItemsSource = _axisMonitors;
        GimbalMonitorList.ItemsSource = _axisPairMonitors;
        PovMonitorList.ItemsSource = _povMonitors;
        CustomProfileControlsList.ItemsSource = _profileControlSummaries;
        GuidedCoverageList.ItemsSource = _guidedCoverageItems;
        EventList.ItemsSource = _visibleEvents;
        _pollTimer.Tick += PollTimer_Tick;
        _deviceChangeDebounceTimer.Tick += DeviceChangeDebounceTimer_Tick;
        Loaded += async (_, _) =>
        {
            RegisterDeviceChangeNotifications();
            _startupWorkDeferredUntilUtc = DateTime.UtcNow.AddSeconds(2);
            await RefreshDevicesAsync();
        };
        Closed += async (_, _) =>
        {
            UnregisterDeviceChangeNotifications();
            await DisposeSelectedDeviceAsync();
        };
    }

    private async void DeviceChangeDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _deviceChangeDebounceTimer.Stop();
        await RefreshDevicesAsync();
    }

    private void OpenProfilesFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string profileDirectory = CustomDeviceProfileStore.PrepareProfileDirectory();
            var startInfo = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
            startInfo.ArgumentList.Add(profileDirectory);
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("profiles.folder-open-failed", ex);
            AppDialog.Show(this, $"The local profiles folder could not be opened.\n\n{ex.GetType().Name}: {ex.Message}", "Could not open profiles folder", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenLogsFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string logDirectory = ApplicationLog.PrepareLogDirectory();
            var startInfo = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
            startInfo.ArgumentList.Add(logDirectory);
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("logs.folder-open-failed", ex);
            AppDialog.Show(this, $"The diagnostic logs folder could not be opened.\n\n{ex.GetType().Name}: {ex.Message}", "Could not open logs folder", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RegisterDeviceChangeNotifications()
    {
        if (_windowSource is not null) return;
        var helper = new System.Windows.Interop.WindowInteropHelper(this);
        _windowSource = HwndSource.FromHwnd(helper.Handle);
        _windowSource?.AddHook(WindowMessageHook);
        _hidNotificationHandle = RegisterDeviceInterfaceNotification(helper.Handle, HidDeviceInterfaceGuid);
        _usbNotificationHandle = RegisterDeviceInterfaceNotification(helper.Handle, UsbDeviceInterfaceGuid);
        _deviceNotificationsAvailable = _hidNotificationHandle != IntPtr.Zero || _usbNotificationHandle != IntPtr.Zero;
        if (!_deviceNotificationsAvailable)
        {
            DeviceDetectionStatusText.Text = "PLUG & PLAY · NOTIFICATION UNAVAILABLE";
            DeviceDetectionIndicator.Fill = FrozenBrush("#FFF59E0B");
            FooterStatusText.Text = "Automatic device-change notifications are unavailable. Restart the app to rescan devices.";
        }
    }

    private void UnregisterDeviceChangeNotifications()
    {
        if (_windowSource is not null)
        {
            _windowSource.RemoveHook(WindowMessageHook);
            _windowSource = null;
        }
        if (_hidNotificationHandle != IntPtr.Zero) UnregisterDeviceNotification(_hidNotificationHandle);
        if (_usbNotificationHandle != IntPtr.Zero) UnregisterDeviceNotification(_usbNotificationHandle);
        _hidNotificationHandle = _usbNotificationHandle = IntPtr.Zero;
        _deviceChangeDebounceTimer.Stop();
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmDeviceChange && (wParam.ToInt32() is DbtDeviceArrival or DbtDeviceRemoveComplete or DbtDeviceNodesChanged))
        {
            // Stop DirectInput reads as soon as Windows reports a removal. The debounced
            // rescan will reopen the session if the selected controller is still present.
            if (wParam.ToInt32() is DbtDeviceRemoveComplete or DbtDeviceNodesChanged)
                _pollTimer.Stop();
            DeviceDetectionStatusText.Text = "PLUG & PLAY · DEVICE CHANGE DETECTED";
            _deviceChangeDebounceTimer.Stop();
            _deviceChangeDebounceTimer.Start();
        }
        return IntPtr.Zero;
    }

    private static IntPtr RegisterDeviceInterfaceNotification(IntPtr windowHandle, Guid interfaceClass)
    {
        var filter = new DeviceBroadcastDeviceInterface
        {
            Size = Marshal.SizeOf<DeviceBroadcastDeviceInterface>(),
            DeviceType = DeviceTypeDeviceInterface,
            ClassGuid = interfaceClass
        };
        IntPtr filterPointer = Marshal.AllocHGlobal(filter.Size);
        try
        {
            Marshal.StructureToPtr(filter, filterPointer, false);
            return RegisterDeviceNotification(windowHandle, filterPointer, DeviceNotifyWindowHandle);
        }
        finally { Marshal.FreeHGlobal(filterPointer); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceBroadcastDeviceInterface
    {
        public int Size;
        public int DeviceType;
        public int Reserved;
        public Guid ClassGuid;
        public char Name;
    }

    [DllImport("user32.dll", EntryPoint = "RegisterDeviceNotificationW", SetLastError = true)]
    private static extern IntPtr RegisterDeviceNotification(IntPtr recipient, IntPtr notificationFilter, int flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterDeviceNotification(IntPtr handle);

    private async Task RefreshDevicesAsync()
    {
        if (_isRefreshing)
        {
            _rescanAfterCurrent = true;
            return;
        }
        _isRefreshing = true;
        DeviceEntry? selectionBeforeScan = _selectedDevice;
        bool isInitialScan = !_hasCompletedDeviceScan;
        _deviceChangeDebounceTimer.Stop();
        int selectionVersion = Volatile.Read(ref _selectionVersion);
        ApplicationLog.Info("device-scan.started", $"initial={isInitialScan}; existingSelection={selectionBeforeScan is not null}");
        BeginBackgroundActivity("Starting device scan…");
        DeviceDetectionStatusText.Text = "PLUG & PLAY · SCANNING DEVICES";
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
            ReportBackgroundActivity("Matching saved local profiles…");
            await Task.Run(() => CustomDeviceProfileStore.ResolveProfilesAsync(result.Devices));
            ReportBackgroundActivity("Updating controller list…");
            _directInputInventory = result.DirectInputDevices;
            _devices.Clear();
            foreach (var device in result.Devices) _devices.Add(device);
            ApplicationLog.Info("device-scan.completed", $"devices={result.Devices.Count}; directInput={result.Devices.Count(device => device.Provider == "DirectInput")}; windowsGamingInput={result.Devices.Count(device => device.Provider == "Windows.Gaming.Input")}; warnings={result.Errors.Count}");
            if (result.Errors.Count > 0) ApplicationLog.Warning("device-scan.collection-warnings", $"count={result.Errors.Count}");
            DeviceCountText.Text = _devices.Count == 0 ? "0 found" : $"{_devices.Count} found";
            DeviceEntry? restoredSelection = selectionBeforeScan is null
                ? null
                : _devices.FirstOrDefault(device => SameDeviceIdentity(selectionBeforeScan, device));
            _hasCompletedDeviceScan = true;
            FooterStatusText.Text = result.Errors.Count == 0
                ? $"Scan finished at {DateTime.Now:T}. Select a controller to see its live state."
                : $"Scan finished with {result.Errors.Count} collection warning(s). See technical details.";
            if (restoredSelection is not null)
            {
                DeviceList.SelectedItem = restoredSelection;
            }
            else if (selectionBeforeScan is not null)
            {
                DeviceList.SelectedIndex = -1;
                await ClearDeviceViewAsync();
                FooterStatusText.Text = $"{selectionBeforeScan.DisplayName} disconnected. Select a connected controller to continue.";
            }
            else if (isInitialScan && _devices.Count > 0)
            {
                DeviceList.SelectedIndex = 0;
            }
            else if (_devices.Count == 0)
            {
                DeviceList.SelectedIndex = -1;
                await ClearDeviceViewAsync();
            }
            await SaveAutomaticReportIfRequestedAsync();
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("device-scan.failed", ex);
            DeviceCountText.Text = "Device scan failed";
            FooterStatusText.Text = $"Could not enumerate devices: {ex.Message}";
            AppDialog.Show(this, $"Input Device Inspector could not enumerate the attached controllers.\n\n{ex.Message}", "Device scan failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            EndBackgroundActivity();
            DeviceDetectionStatusText.Text = _deviceNotificationsAvailable
                ? "PLUG & PLAY · AUTO DETECT"
                : "PLUG & PLAY · NOTIFICATION UNAVAILABLE";
            _isRefreshing = false;
            if (ReferenceEquals(_sessionDevice, _selectedDevice))
                StartPollingForSelectedDevice();
            if (_rescanAfterCurrent)
            {
                _rescanAfterCurrent = false;
                _deviceChangeDebounceTimer.Start();
            }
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

    private static bool SameDeviceIdentity(DeviceEntry first, DeviceEntry second)
    {
        if (!first.Provider.Equals(second.Provider, StringComparison.OrdinalIgnoreCase)) return false;
        return first.Provider == "Windows.Gaming.Input"
            ? first.RawGameControllerId.Equals(second.RawGameControllerId, StringComparison.OrdinalIgnoreCase)
            : first.InstanceGuid.Equals(second.InstanceGuid, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDirectInputDeviceLost(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current.HResult == unchecked((int)0x8007001E) ||
                current.Message.Contains("DIERR_INPUTLOST", StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private async Task HandleDisconnectedDeviceAsync(DeviceEntry device)
    {
        if (!ReferenceEquals(_selectedDevice, device)) return;
        _pollTimer.Stop();
        DeviceList.SelectedIndex = -1;
        _devices.Remove(device);
        await ClearDeviceViewAsync();
        FooterStatusText.Text = $"{device.DisplayName} disconnected. Select a connected controller to continue.";
        _deviceChangeDebounceTimer.Stop();
        _deviceChangeDebounceTimer.Start();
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
                    StateValueKey = GetStateValueKey(category, stateIndex, obj.Offset, obj.UsagePage, obj.Usage, axisObjects),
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

    private static string? GetStateValueKey(
        string category,
        int index,
        int offset,
        int usagePage,
        int usage,
        IReadOnlyList<DeviceObjectInstance> axisObjects)
    {
        if (index < 0) return null;
        if (category == "Button") return $"Buttons[{index}]";
        if (category == "POV") return $"PointOfViewControllers[{index}]";
        if (category != "Axis") return null;

        // DirectInput object offsets can be device-specific. Generic Desktop HID usages
        // identify the physical axis and keep live values aligned with the enumerated object.
        if (usagePage == 0x01)
        {
            string? key = usage switch
            {
                0x30 => "X", 0x31 => "Y", 0x32 => "Z",
                0x33 => "RotationX", 0x34 => "RotationY", 0x35 => "RotationZ",
                _ => null
            };
            if (key is not null) return key;
            if (usage == 0x36)
            {
                int sliderIndex = axisObjects.Take(index + 1)
                    .Count(axis => axis.UsagePage == 0x01 && axis.Usage == 0x36);
                if (sliderIndex is 1 or 2) return $"Slider{sliderIndex}";
            }
        }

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
        _creatingCustomProfile = false;
        StopCapture();
        _physicalInventory = null;
        _guidedCoverageItems.Clear();
        SaveProfileDraftButton.Visibility = Visibility.Collapsed;
        _pollTimer.Stop();
        _selectedDevice = entry;
        _bufferReadErrorReported = false;
        LastCapture = null;
        _visibleEvents.Clear();
        _lastSnapshot = null;
        _deviceBaseline = null;
        _observedLayoutInputs.Clear();
        _joystickLayoutProfile = null;
        _activeCustomProfile = null;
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
            _ = LoadJoystickLayoutAsync(entry);
        }
        catch (Exception ex)
        {
            if (selectionVersion != Volatile.Read(ref _selectionVersion)) return;
            ApplicationLog.Error("device-session.open-failed", ex, $"provider={entry.Provider}; buttonObjects={entry.ButtonObjectCount}; axisObjects={entry.AxisObjectCount}; povObjects={entry.HatObjectCount}");
            await DisposeSelectedDeviceAsync();
            if (IsDirectInputDeviceLost(ex))
            {
                ApplicationLog.Warning("device-session.disconnected-during-open", $"provider={entry.Provider}");
                entry.EnumerationErrors = entry.EnumerationErrors.Append($"Controller disconnected while opening the live session: {ex.GetType().Name}: {ex.Message}").ToList();
                await HandleDisconnectedDeviceAsync(entry);
                return;
            }
            StartCaptureButton.IsEnabled = false;
            FooterStatusText.Text = $"Device is listed, but live polling failed: {ex.Message}";
            entry.EnumerationErrors = entry.EnumerationErrors.Append($"Live {entry.Provider} acquisition failed for {entry.Name}: {ex.GetType().Name}: {ex.Message}").ToList();
            DisplayDevice(entry);
            _ = LoadJoystickLayoutAsync(entry);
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
            try { session.Joystick.Dispose(); } catch { }
        }
        try { session.DirectInput?.Dispose(); } catch { }
    }

    private void DisplayDevice(DeviceEntry entry)
    {
        SelectedDeviceName.Text = entry.DisplayName;
        SelectedDeviceSubtitle.Text = entry.CustomProfileName is not null
            ? $"Windows name: {entry.Name} · {entry.ApiLabel}"
            : entry.Provider == "Windows.Gaming.Input"
            ? $"Windows.Gaming.Input · VID {entry.HardwareVendorId} · PID {entry.HardwareProductId}"
            : $"DirectInput instance {entry.InstanceGuid} · product {entry.ProductGuid}";
        AxisCountHeading.Text = entry.Provider == "DirectInput" ? "DIRECTINPUT AXES" : "WINDOWS AXES";
        AxisCountText.Text = entry.Provider == "DirectInput" ? $"{entry.AxisCount}/{entry.AxisObjectCount}" : entry.ReportedAxisCount.ToString();
        AxisCountDescription.Text = entry.Provider == "DirectInput" ? "DirectInput capability / objects" : "Windows-reported axis channels";
        ButtonCountHeading.Text = entry.Provider == "DirectInput" ? "PROFILE BUTTONS" : "WINDOWS BUTTONS";
        ButtonCountText.Text = entry.Provider == "DirectInput" ? "Checking…" : entry.ReportedButtonCount.ToString();
        ButtonCountDescription.Text = entry.Provider == "DirectInput" ? "Looking for a saved profile" : "Windows-reported button count";
        HatCountText.Text = entry.Provider == "DirectInput" ? $"{entry.PovCount}/{entry.HatObjectCount}" : entry.ReportedSwitchCount.ToString();
        HatCountDescription.Text = entry.Provider == "DirectInput" ? "DirectInput POV objects" : "Windows-reported switches";
        HatCountHeading.Text = entry.Provider == "DirectInput" ? "DIRECTINPUT POVs" : "WINDOWS SWITCHES";
        LiveAxisTitle.Text = entry.Provider == "DirectInput" ? "LIVE AXES & POV HATS" : "LIVE AXES & SWITCHES";
        LiveAxisSubtitle.Text = entry.Provider == "DirectInput" ? "Raw DirectInput values and normalized positions" : "Anonymous Windows-reported values and normalized positions";
        HeldCountText.Text = "Reading controller…";
        if (entry.Provider == "DirectInput")
        {
            _buttonIndicators.Clear();
            ButtonMatrixTitle.Text = "CHECKING MODEL PROFILE";
            ButtonMatrixDescription.Text = "The matrix will show profile-mapped buttons when a profile matches, or generic API slots when no profile is available.";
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
        SelectedDeviceName.Text = "No controller selected";
        SelectedDeviceSubtitle.Text = "Select a connected controller to inspect it.";
        AxisCountText.Text = ButtonCountText.Text = HatCountText.Text = "—";
        HeldCountText.Text = "No device selected";
        StartCaptureButton.IsEnabled = SaveReportButton.IsEnabled = false;
        _buttonIndicators.Clear();
        _deviceBaseline = null;
        _joystickLayoutProfile = null;
        _observedLayoutInputs.Clear();
        ResetProfileView("Select a controller to look for a model profile.");
        TechnicalDetailsText.Text = "No device selected.";
        _axisMonitors.Clear();
        _axisPairMonitors.Clear();
        _povMonitors.Clear();
        _povMonitorKind = null;
    }

    private void BuildLiveMonitorRows(DeviceEntry entry)
    {
        _axisMonitors.Clear();
        _axisPairMonitors.Clear();
        _povMonitors.Clear();
        _povMonitorKind = entry.Provider == "DirectInput" ? "POV" : "Switch";
        var axisObjects = entry.Objects.Where(item => item.InputCategory == "Axis" && item.StateValueKey is not null)
            .GroupBy(item => item.StateValueKey!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var keys = entry.Provider == "DirectInput" && axisObjects.Count > 0
            ? axisObjects.Keys.ToList()
            : _lastSnapshot?.Axes.Keys.ToList() ?? axisObjects.Keys.ToList();
        foreach (string key in keys)
        {
            axisObjects.TryGetValue(key, out var axisObject);
            string rangeText = axisObject?.Properties.FirstOrDefault(property => property.Name.Equals("Range", StringComparison.OrdinalIgnoreCase))?.Value ?? "";
            var (minimum, maximum) = ParseInputRange(rangeText);
            int min = minimum ?? 0;
            int max = maximum is int configuredMaximum && configuredMaximum > min ? configuredMaximum : 65535;
            string axisName = axisObject is null ? AxisName(key) : DisplayObjectName(axisObject);
            string? catalogName = FindCatalogAxisLabel(key);
            var monitor = new AxisMonitorViewModel(key, axisName,
                string.IsNullOrWhiteSpace(catalogName) ? $"{entry.Provider} state" : $"Catalog: {catalogName}",
                min, max, IsSignedAxis(key));
            if (entry.MatchedCustomProfile is { } matchedProfile &&
                matchedProfile.AxisInversions.TryGetValue(AxisProfileToken(key), out bool isInverted))
                monitor.IsInverted = isInverted;
            monitor.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(AxisMonitorViewModel.IsInverted))
                    AxisInversionChanged(entry, monitor);
            };
            _axisMonitors.Add(monitor);
        }
        var monitorsByKey = _axisMonitors.ToDictionary(monitor => monitor.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var (xKey, yKey) in AxisPairsFor(entry, keys))
            if (monitorsByKey.TryGetValue(xKey, out var xAxis) && monitorsByKey.TryGetValue(yKey, out var yAxis))
                _axisPairMonitors.Add(new AxisPairMonitorViewModel(xKey, yKey, xAxis, yAxis));
        foreach (var pov in _lastSnapshot?.Pov ?? [])
            _povMonitors.Add(new PovMonitorViewModel(pov.Index, pov.RawValue, pov.Direction, entry.Provider == "DirectInput" ? "POV" : "Switch"));
        foreach (var pair in _axisPairMonitors) pair.Update();
    }

    private static IEnumerable<(string XKey, string YKey)> AxisPairsFor(DeviceEntry entry, IReadOnlyCollection<string> keys)
    {
        var available = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        if (entry.Provider == "DirectInput")
        {
            if (available.Contains("X") && available.Contains("Y")) yield return ("X", "Y");
            if (available.Contains("RotationX") && available.Contains("RotationY")) yield return ("RotationX", "RotationY");
            yield break;
        }

        string[] orderedAxes = keys
            .Where(key => key.StartsWith("Axis", StringComparison.OrdinalIgnoreCase))
            .OrderBy(key => int.TryParse(key.AsSpan(4), out int index) ? index : int.MaxValue)
            .ToArray();
        for (int index = 0; index + 1 < orderedAxes.Length; index += 2)
            yield return (orderedAxes[index], orderedAxes[index + 1]);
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
        DeviceProfileStatusText.Text = "Checking bundled and local profiles…";
        try
        {
            var result = await Task.Run(() => JoystickLayoutCatalog.FindAsync(entry));
            if (!ReferenceEquals(_selectedDevice, entry)) return;
            entry.CustomProfileName = result.Profile?.IsCustom == true ? result.Profile.Name : null;
            DeviceList.Items.Refresh();
            SelectedDeviceName.Text = entry.DisplayName;
            if (entry.CustomProfileName is not null)
                SelectedDeviceSubtitle.Text = $"Windows name: {entry.Name} · {entry.ApiLabel}";
            _joystickLayoutProfile = result.Profile;
            _activeCustomProfile = result.Profile?.CustomProfile;
            ApplyAxisInversionSettings(_activeCustomProfile?.AxisInversions);
            GuidedTourTitle.Text = result.Profile is null
                ? "BUILD A PROFILE FOR THIS DEVICE"
                : result.Profile.IsCustom ? "CONTINUE YOUR PROFILE TOUR" : "OPTIONAL PROFILE VERIFICATION";
            CaptureInstruction.Text = result.Profile is null
                ? "No profile matches this device yet. Create a local profile to record its physical controls and mappings."
                : result.Profile.IsCustom
                    ? "Continue this local profile’s checklist to record or verify its controls. Save a diagnostic package only if you need to share it for support."
                    : "Use this optional check to confirm that the matched profile’s listed inputs respond, or to collect evidence while troubleshooting. It does not change the joystick or profile; skip it if everything works normally.";
            if (result.Profile is not null) BuildProfileCoveragePlan(result.Profile);
            else
            {
                _guidedCoverageItems.Clear();
                GuidedStepPrompt.Text = "No profile is available. Create a physical inventory to start a coverage tour.";
                CoverageSummaryText.Text = "Raw API slots are not a physical control count. A complete unknown-device report needs your physical inventory.";
                UpdateTourProgress();
            }
            if (result.Profile is not null)
            {
                ApplyModelControlCounts(result.Profile);
                if (!ApplyProfileButtonMatrix(result.Profile)) ApplyRawButtonMatrix(entry);
            }
            else ApplyRawButtonMatrix(entry);
            DeviceProfileStatusText.Text = result.Profile is null
                ? result.Status
                : result.Profile.IsCustom
                    ? "Your local profile · learned from a guided input check on this computer."
                    : $"{result.Profile.Brand} · bundled model reference matched by hardware ID and reported name.";
            DeviceProfileBadgeText.Text = result.Profile is null
                ? "No profile"
                : result.Profile.IsCustom ? $"Custom · {result.Profile.Name}" : result.Profile.Name;
            bool canCreateOrContinue = result.Profile is null || result.Profile.IsCustom && result.Profile.CustomProfile?.CoverageComplete != true;
            CreateProfileButton.Visibility = canCreateOrContinue ? Visibility.Visible : Visibility.Collapsed;
            CreateProfileButton.Content = result.Profile is null ? "Create profile" : "Continue profile";
            ExportProfileButton.Visibility = _activeCustomProfile is null ? Visibility.Collapsed : Visibility.Visible;
            LayoutCoverageText.Text = result.Profile is null ? "LIVE INPUT" : $"{result.Profile.MappedControlCount}/{result.Profile.Controls.Count} MAPPED";
            CatalogCreditText.Text = result.Profile is null
                ? "No matching profile is installed. Create a local profile by recording the controls, then export it for support. Nothing is uploaded."
                : result.Profile.IsCustom
                    ? "This profile was created and saved locally from observed inputs. Export a support package to share it for review."
                    : $"{result.Profile.Credit} · Joystick Gobloon community profile. Mapping is a reference until verified by your guided check.";
            DeviceProfileFallback.Visibility = result.Profile?.ImagePath is null && result.Profile?.IsCustom != true ? Visibility.Visible : Visibility.Collapsed;
            DeviceProfileViewport.Visibility = result.Profile?.ImagePath is null ? Visibility.Collapsed : Visibility.Visible;
            CustomProfileControlsViewport.Visibility = result.Profile?.IsCustom == true ? Visibility.Visible : Visibility.Collapsed;
            _profileControlSummaries.Clear();
            if (result.Profile?.IsCustom == true)
                foreach (var control in result.Profile.Controls)
                    _profileControlSummaries.Add(new ProfileControlSummary(control.Name, control.Kind, control.Inputs.FirstOrDefault()?.Value ?? ""));
            DeviceProfileFallback.Text = result.Profile is null
                ? "No built-in or local profile matches this device yet. Create one by recording each control in the guided check."
                : "This profile has no reference image. Its recorded control list appears here.";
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
            foreach (var indicator in _buttonIndicators)
                indicator.SetCatalogLabel(CatalogLabelForButton(indicator.ButtonIndex));
            if (_lastSnapshot is not null) UpdateLiveState(_lastSnapshot);
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(_selectedDevice, entry)) return;
            ApplicationLog.Error("profile.load-failed", ex, $"provider={entry.Provider}");
            _joystickLayoutProfile = null;
            ResetProfileView($"The model catalog could not be read ({ex.GetType().Name}). Live inventory remains available.");
            ApplyRawButtonMatrix(entry);
            CreateProfileButton.Visibility = Visibility.Visible;
        }
    }

    private void CreateProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDevice is null || _lastSnapshot is null || (_joystick is null && _rawGameController is null)) return;
        if (_capture is not null)
        {
            AppDialog.Show(this, "Stop the current guided check before starting a profile inventory. Its recording will remain available in the report.", "Stop the current check first", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (_activeCustomProfile is not null)
        {
            _creatingCustomProfile = true;
            LastCapture = null;
            SaveProfileDraftButton.Visibility = Visibility.Collapsed;
            InspectorTabs.SelectedIndex = 2;
            StartCaptureButton_Click(StartCaptureButton, new RoutedEventArgs());
            CaptureInstruction.Text = "Continue the incomplete profile checklist. Existing input mappings stay in the profile while you record the remaining controls.";
            return;
        }
        var inventoryWindow = new ProfileInventoryWindow(_selectedDevice) { Owner = this };
        if (inventoryWindow.ShowDialog() != true) return;
        _physicalInventory = new PhysicalInventory(inventoryWindow.CountsKnown, inventoryWindow.ButtonCount, inventoryWindow.AxisCount,
            inventoryWindow.HatCount, inventoryWindow.HatPositionCount, inventoryWindow.ProfileName,
            inventoryWindow.CountsKnown ? "user-declared" : "guided-discovery-pending");
        BuildUnknownCoveragePlan(_physicalInventory);
        _creatingCustomProfile = true;
        LastCapture = null;
        SaveProfileDraftButton.Visibility = Visibility.Collapsed;
        InspectorTabs.SelectedIndex = 2;
        StartCaptureButton_Click(StartCaptureButton, new RoutedEventArgs());
        CaptureInstruction.Text = inventoryWindow.CountsKnown
            ? "Follow the declared checklist. Press/release each button, sweep each axis from neutral/rest to both ends, and cycle every hat position."
            : "Start with axes at neutral/rest. Operate one control at a time: press/release every button, sweep each axis through its full travel, and cycle every POV. Newly detected mappings appear below. Finish discovery after every control has been exercised.";
    }

    private void BuildUnknownCoveragePlan(PhysicalInventory inventory)
    {
        _guidedCoverageItems.Clear();
        _observedLayoutInputs.Clear();
        if (inventory.CountsKnown)
        {
            for (int index = 1; index <= inventory.Buttons; index++)
                _guidedCoverageItems.Add(NewCoverageRow($"Button {index}", "button", "Press and release one physical button. The app will map its input index.", 0, true));
            for (int index = 1; index <= inventory.Axes; index++)
                _guidedCoverageItems.Add(NewCoverageRow($"Axis / knob {index}", "axis", "Move one analog control through both ends of its range and back.", 0, true));
            for (int index = 1; index <= inventory.Hats; index++)
                _guidedCoverageItems.Add(NewCoverageRow($"Hat {index}", "hat", inventory.HatPositions == 0
                    ? "Cycle every direction, then use Finish this hat to confirm the tour."
                    : $"Cycle through all {inventory.HatPositions} directions and return to center.", inventory.HatPositions, true));
            CoverageSummaryText.Text = $"You declared {inventory.Buttons} buttons, {inventory.Axes} axes/knobs, and {inventory.Hats} hats. The checklist stays open until each is verified or marked absent.";
        }
        else
        {
            CoverageSummaryText.Text = "Counts are optional. Operate every physical control one at a time; new button, axis, and POV mappings will appear here. Exercise every discovered mapping, then confirm when you believe the device is fully covered.";
        }
        _coverageEventCursor = 0;
        UpdateTourProgress();
    }

    private async Task CreateCustomProfileFromCaptureAsync()
    {
        var entry = _selectedDevice;
        var capture = LastCapture;
        if (entry is null || capture is null) return;
        var controls = BuildProfileControlDrafts(capture);
        if (controls.Count == 0 || !controls.Any(control => control.Inputs.Count > 0))
        {
            AppDialog.Show(this, "No button, axis, or hat input was observed yet. Resume the tour and operate at least one control before saving a profile.", "No inputs observed", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new ProfileCreationWindow(entry, controls, _physicalInventory?.ProfileName ?? _activeCustomProfile?.Name,
            BuildCoverageSummary(), _activeCustomProfile?.Brand) { Owner = this };
        if (editor.ShowDialog() != true) return;
        string vendorId = entry.Provider == "DirectInput" ? entry.DirectInputVendorId : entry.HardwareVendorId;
        string productId = entry.Provider == "DirectInput" ? entry.DirectInputProductId : entry.HardwareProductId;
        var profile = new CustomDeviceProfile
        {
            Id = _activeCustomProfile?.Id ?? Guid.NewGuid().ToString("N"),
            Name = editor.ProfileName,
            Brand = string.IsNullOrWhiteSpace(editor.Brand) ? _activeCustomProfile?.Brand ?? "" : editor.Brand,
            Provider = entry.Provider,
            VendorId = vendorId,
            ProductId = productId,
            MatchedDeviceName = entry.Name,
            ProductName = entry.ProductName,
            PhysicalCountsKnown = _physicalInventory?.CountsKnown == true,
            InventoryMethod = _physicalInventory?.InventoryMethod ?? _activeCustomProfile?.InventoryMethod ?? "unconfirmed",
            CoverageComplete = IsCoverageComplete(),
            ExpectedButtons = _physicalInventory?.Buttons ?? 0,
            ExpectedAxes = _physicalInventory?.Axes ?? 0,
            ExpectedHats = _physicalInventory?.Hats ?? 0,
            CoverageSummary = BuildCoverageSummary(),
            AxisInversions = BuildProfileAxisInversions(_activeCustomProfile),
            Controls = editor.Controls.Select(control => new CustomDeviceControl
            {
                Name = control.Name.Trim(),
                Kind = control.Kind,
                Input = string.Join(';', control.Inputs),
                ExpectedPositions = control.ExpectedPositions
            }).ToList()
        };

        try
        {
            await CustomDeviceProfileStore.SaveAsync(profile);
            if (LastCapture is not null)
            {
                LastCapture.CoverageItems = _guidedCoverageItems.Select(item => new CoverageReportItem
                {
                    Name = item.Name, Kind = item.Kind, Status = item.Status, Evidence = item.Evidence, Inputs = item.Inputs.ToList()
                }).ToList();
                LastCapture.CoverageComplete = profile.CoverageComplete;
                LastCapture.CoverageSummary = profile.CoverageSummary;
            }
            if (ReferenceEquals(entry, _selectedDevice))
            {
                await LoadJoystickLayoutAsync(entry);
                InspectorTabs.SelectedIndex = 0;
            }
            _creatingCustomProfile = false;
            SaveProfileDraftButton.Visibility = Visibility.Collapsed;
            FooterStatusText.Text = $"Saved “{profile.Name}” to this computer’s local profile catalog. Use Export support to create a package for review.";
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("profile.save-failed", ex);
            AppDialog.Show(this, $"The profile could not be saved locally.\n\n{ex.GetType().Name}: {ex.Message}", "Profile save failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private List<ProfileControlDraft> BuildProfileControlDrafts(CaptureSession capture)
    {
        if (_guidedCoverageItems.Count > 0)
            return _guidedCoverageItems.Select(item => new ProfileControlDraft(string.Join(';', item.Inputs), item.Name, item.Kind, item.ExpectedPositions)).ToList();
        var controls = new Dictionary<string, ProfileControlDraft>(StringComparer.OrdinalIgnoreCase);
        foreach (var input in capture.Events)
        {
            if (input.Kind == "button" && TryReadButton(input.Control, out int button))
                controls.TryAdd($"button:{button}", new ProfileControlDraft($"button:{button}", $"Button {button}", "button"));
            else if (input.Kind == "axis" && input.Control.Length > 0)
            {
                string value = $"axis:{AxisProfileToken(input.Control)}";
                controls.TryAdd(value, new ProfileControlDraft(value, $"{input.Control} axis", "axis"));
            }
            else if (input.Kind == "pov")
            {
                var match = System.Text.RegularExpressions.Regex.Match(input.Control, @"^POV\s+(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    string value = $"hat:{match.Groups[1].Value}";
                    controls.TryAdd(value, new ProfileControlDraft(value, $"Hat {match.Groups[1].Value}", "hat"));
                }
            }
        }
        return controls.Values.ToList();
    }

    private string BuildCoverageSummary()
    {
        int verified = _guidedCoverageItems.Count(item => item.IsVerified);
        int absent = _guidedCoverageItems.Count(item => item.Status == "Not present");
        int remaining = _guidedCoverageItems.Count - verified - absent;
        if (_joystickLayoutProfile is { IsCustom: true, CustomProfile.PhysicalCountsKnown: false })
            return $"{verified}/{_guidedCoverageItems.Count} recorded mappings verified; physical totals are unknown, so full coverage cannot be confirmed.";
        if (_joystickLayoutProfile is not null)
            return $"Matched profile checklist: {verified}/{_guidedCoverageItems.Count} verified · {absent} marked absent · {remaining} incomplete.";
        if (_physicalInventory is not { CountsKnown: true } inventory)
            return $"{verified} observed controls prepared; physical totals were not declared, so full coverage is unconfirmed.";
        string inventoryText = inventory.InventoryMethod.StartsWith("guided-discovery", StringComparison.OrdinalIgnoreCase)
            ? $"Tour-discovered, user-confirmed mappings: {inventory.Buttons} button inputs, {inventory.Axes} axes, {inventory.Hats} POV hats"
            : $"User-declared physical inventory: {inventory.Buttons} buttons, {inventory.Axes} axes/knobs, {inventory.Hats} hats";
        return $"{inventoryText} · {verified} verified · {absent} marked absent · {remaining} incomplete.";
    }

    private bool HasConfirmedCoveragePlan() =>
        _physicalInventory?.CountsKnown == true ||
        _joystickLayoutProfile is { IsCustom: false } ||
        _joystickLayoutProfile is { IsCustom: true, CustomProfile.PhysicalCountsKnown: true };
    private bool IsCoverageComplete() => HasConfirmedCoveragePlan() && _guidedCoverageItems.Count > 0 && _guidedCoverageItems.All(item => item.IsVerified);

    private void UpdateStartCaptureButtonLabel()
    {
        if (_capture is not null) return;
        bool hasSavedSession = LastCapture is not null && LastCapture.DeviceName.Equals(_selectedDevice?.Name, StringComparison.OrdinalIgnoreCase);
        bool hasPendingItems = _guidedCoverageItems.Any(item => !item.IsResolved && item.Status != "Observed");
        StartCaptureButton.Content = hasSavedSession
            ? hasPendingItems ? "Resume incomplete checks" : HasConfirmedCoveragePlan() ? "Run verification again" : "Record more inputs"
            : _joystickLayoutProfile is null ? "Start guided check" : "Start optional verification";
    }

    private async void SaveProfileDraftButton_Click(object sender, RoutedEventArgs e) => await CreateCustomProfileFromCaptureAsync();

    private static string AxisProfileToken(string key) => key switch
    {
        "RotationX" => "rx", "RotationY" => "ry", "RotationZ" => "rz",
        "Slider1" => "slider1", "Slider2" => "slider2",
        _ => key.ToLowerInvariant()
    };

    private void ApplyAxisInversionSettings(IReadOnlyDictionary<string, bool>? settings)
    {
        _suppressAxisInversionPersistence = true;
        try
        {
            foreach (var axis in _axisMonitors)
                axis.IsInverted = settings?.GetValueOrDefault(AxisProfileToken(axis.Key)) ?? false;
        }
        finally { _suppressAxisInversionPersistence = false; }
    }

    private Dictionary<string, bool> BuildProfileAxisInversions(CustomDeviceProfile? profile)
    {
        var settings = new Dictionary<string, bool>(profile?.AxisInversions ?? [], StringComparer.OrdinalIgnoreCase);
        foreach (var axis in _axisMonitors)
            settings[AxisProfileToken(axis.Key)] = axis.IsInverted;
        return settings;
    }

    private void AxisInversionChanged(DeviceEntry entry, AxisMonitorViewModel axis)
    {
        if (_suppressAxisInversionPersistence || !ReferenceEquals(entry, _selectedDevice) || _activeCustomProfile is not { } profile)
            return;

        profile.AxisInversions[AxisProfileToken(axis.Key)] = axis.IsInverted;
        _ = SaveAxisInversionSettingAsync(entry, profile);
    }

    private async Task SaveAxisInversionSettingAsync(DeviceEntry entry, CustomDeviceProfile profile)
    {
        try
        {
            await CustomDeviceProfileStore.SaveAsync(profile);
            if (ReferenceEquals(entry, _selectedDevice) && ReferenceEquals(profile, _activeCustomProfile))
                FooterStatusText.Text = $"Invert setting saved to local profile “{profile.Name}”.";
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("profile.axis-inversion.save", ex);
            if (ReferenceEquals(entry, _selectedDevice))
                FooterStatusText.Text = $"Axis invert setting could not be saved: {ex.Message}";
        }
    }

    private void ExportCustomProfileSupportPackage(CustomDeviceProfile profile)
    {
        string suggestedName = $"{System.Text.RegularExpressions.Regex.Replace(profile.Name, "[^A-Za-z0-9._-]", "_")}.kprofile";
        var dialog = new SaveArtifactDialog(
            "Export support package", ".kprofile", suggestedName,
            "This package contains your custom profile and a diagnostic report. It is saved locally and is never uploaded. Review its contents before sharing.",
            $"Profile: {profile.Name}\nDevice: {profile.MatchedDeviceName}\nProvider: {profile.Provider}\nCoverage: {BuildCoverageSummary()}\nCoverage confirmed: {(IsCoverageComplete() ? "yes" : "no")}\n\nThe package contains profile.json, diagnostic-report.json, and a README. The report includes device identifiers, Windows device names, runtime details, and guided input observations.") { Owner = this };
        if (dialog.ShowDialog() != true || dialog.SelectedPath is not string outputPath) return;
        try
        {
            using var file = File.Create(outputPath);
            using var archive = new ZipArchive(file, ZipArchiveMode.Create);
            WriteEntry(archive, "profile.json", JsonSerializer.Serialize(profile, ReportJsonOptions));
            WriteEntry(archive, "diagnostic-report.json", JsonSerializer.Serialize(BuildReport(), ReportJsonOptions));
            WriteEntry(archive, "README.txt", $"Kontrol custom device profile support package\r\n\r\nCoverage: {BuildCoverageSummary()}\r\nConfirmed complete: {(IsCoverageComplete() ? "yes" : "no")}\r\n\r\nprofile.json is a versioned, offline-installable device profile. diagnostic-report.json contains the per-control guided checklist, unresolved/absent items, observed input mappings, and Windows input inventory for review. This package was created locally and has not been uploaded. Review both files before sharing.\r\n");
            FooterStatusText.Text = "Custom profile support package exported locally.";
        }
        catch (Exception ex)
        {
            AppDialog.Show(this, $"The support package could not be exported.\n\n{ex.GetType().Name}: {ex.Message}", "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeCustomProfile is not null) ExportCustomProfileSupportPackage(_activeCustomProfile);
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

        if (profile.IsCustom && profile.CustomProfile is { } custom)
        {
            bool discovered = custom.InventoryMethod.StartsWith("guided-discovery", StringComparison.OrdinalIgnoreCase);
            AxisCountHeading.Text = custom.PhysicalCountsKnown ? discovered ? "DISCOVERED AXES" : "DECLARED AXES" : "RECORDED AXES";
            AxisCountText.Text = custom.PhysicalCountsKnown ? custom.ExpectedAxes.ToString() : axes.ToString();
            AxisCountDescription.Text = custom.PhysicalCountsKnown ? DescribeProfileAxes(profile) : "Recorded input types; physical total unknown";
            ButtonCountHeading.Text = custom.PhysicalCountsKnown ? discovered ? "DISCOVERED BUTTONS" : "DECLARED BUTTONS" : "RECORDED BUTTONS";
            ButtonCountText.Text = custom.PhysicalCountsKnown ? custom.ExpectedButtons.ToString() : buttons.ToString();
            ButtonCountDescription.Text = custom.PhysicalCountsKnown ? discovered ? "Unique button inputs from the tour; review before sharing" : "Physical count supplied when profile was created" : "Recorded mappings; physical total unknown";
            HatCountHeading.Text = custom.PhysicalCountsKnown ? discovered ? "DISCOVERED HATS / POVs" : "DECLARED HATS" : "RECORDED HATS";
            HatCountText.Text = custom.PhysicalCountsKnown ? custom.ExpectedHats.ToString() : hats.ToString();
            HatCountDescription.Text = custom.PhysicalCountsKnown ? discovered ? "Unique POV inputs from the tour; review before sharing" : DescribeProfileHats(profile) : "Recorded mappings; physical total unknown";
            return;
        }

        AxisCountHeading.Text = "PROFILE AXES";
        AxisCountText.Text = axes > 0 ? axes.ToString() : "—";
        AxisCountDescription.Text = DescribeProfileAxes(profile);
        ButtonCountHeading.Text = "PROFILE BUTTONS";
        ButtonCountText.Text = buttons.ToString();
        ButtonCountDescription.Text = "Physical buttons documented by model profile";
        HatCountHeading.Text = "PROFILE HATS / POVs";
        HatCountText.Text = hats.ToString();
        HatCountDescription.Text = DescribeProfileHats(profile);
    }

    private static string DescribeProfileAxes(JoystickLayoutProfile profile)
    {
        var names = profile.Controls.SelectMany(control => control.Inputs)
            .Where(input => input.Value.StartsWith("axis:", StringComparison.OrdinalIgnoreCase))
            .Select(input => AxisName(AxisKeyForInput(input.Value) ?? input.Value[5..]))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return names.Count == 0 ? "Analog channels documented by profile" : string.Join(", ", names);
    }

    private static string DescribeProfileHats(JoystickLayoutProfile profile)
    {
        var positions = profile.Controls.Where(control => control.Kind.Equals("hat", StringComparison.OrdinalIgnoreCase))
            .Select(control => control.ExpectedPositions > 0 ? control.ExpectedPositions : control.Parts.Count(part => !part.Equals("push", StringComparison.OrdinalIgnoreCase)))
            .Where(count => count > 0).Distinct().Order().ToList();
        string positionText = positions.Count == 0 ? "Hat switches documented by profile" : $"Profile lists {string.Join(" / ", positions)} hat directions";
        return $"{positionText} · physical layout reference";
    }

    private void BuildProfileCoveragePlan(JoystickLayoutProfile profile)
    {
        _guidedCoverageItems.Clear();
        _physicalInventory = profile.CustomProfile is { PhysicalCountsKnown: true } custom
            ? new PhysicalInventory(true, custom.ExpectedButtons, custom.ExpectedAxes, custom.ExpectedHats, 0, profile.Name, custom.InventoryMethod)
            : null;
        foreach (var control in profile.Controls)
        {
            string kind = NormalizeControlKind(control.Kind);
            var buttonInputs = control.Inputs.Where(input => TryReadButton(input.Value, out _)).ToList();
            var axisInputs = control.Inputs.Where(input => input.Value.StartsWith("axis:", StringComparison.OrdinalIgnoreCase)).ToList();
            var povInputs = control.Inputs.Where(input => System.Text.RegularExpressions.Regex.IsMatch(input.Value, @"^(?:hat|pov)\s*:?\s*\d+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();

            if (kind == "hat" && buttonInputs.Count > 0)
            {
                int required = control.ExpectedPositions > 0 ? Math.Max(control.ExpectedPositions, buttonInputs.Count) : buttonInputs.Count;
                var row = NewCoverageRow(control.Name, "hat", $"Press and release each of the {buttonInputs.Count} mapped hat directions/actions.", required, false);
                foreach (var input in buttonInputs) row.AddInput(input.Value);
                _guidedCoverageItems.Add(row);
                continue;
            }
            if (kind is "axis" or "stick" or "trigger" or "slider" || axisInputs.Count > 0)
            {
                foreach (var input in axisInputs)
                {
                    var row = NewCoverageRow($"{control.Name} · {input.Key.Split('.').LastOrDefault() ?? "axis"}", "axis", "Move this axis through both ends of its range and return it.", 0, false);
                    row.AddInput(input.Value);
                    _guidedCoverageItems.Add(row);
                }
                if (axisInputs.Count == 0) _guidedCoverageItems.Add(NewCoverageRow(control.Name, "axis", "Move through both ends of the range; the app will identify the changing axis.", 0, true));
                continue;
            }
            if (kind == "hat" && povInputs.Count > 0)
            {
                int directions = control.ExpectedPositions > 0 ? control.ExpectedPositions : control.Parts.Count > 0 ? control.Parts.Count(part => !part.Equals("push", StringComparison.OrdinalIgnoreCase)) : 8;
                var row = NewCoverageRow(control.Name, "hat", $"Cycle through {directions} directions. The app records the positions it sees.", directions, false);
                foreach (var input in povInputs) row.AddInput(input.Value);
                _guidedCoverageItems.Add(row);
                continue;
            }
            if (buttonInputs.Count > 0)
            {
                foreach (var input in buttonInputs)
                {
                    var row = NewCoverageRow(control.Name, "button", "Press and release this button.", 0, false);
                    row.AddInput(input.Value);
                    _guidedCoverageItems.Add(row);
                }
                continue;
            }
            if (control.Inputs.Count == 0)
                _guidedCoverageItems.Add(NewCoverageRow(control.Name, kind, "Operate this control; the app will identify its input mapping.", 0, true));
            else
                foreach (var input in control.Inputs)
                {
                    string inputKind = InputKind(input.Value);
                    var row = NewCoverageRow(control.Name, inputKind, RequirementFor(inputKind), 0, false);
                    row.AddInput(input.Value);
                    _guidedCoverageItems.Add(row);
                }
        }
        _coverageEventCursor = 0;
        CoverageSummaryText.Text = profile.IsCustom && profile.CustomProfile is { CoverageComplete: false }
            ? profile.CustomProfile.CoverageSummary
            : "The checklist is based on the matched profile. Each row needs observed evidence; absent controls remain visible in the report.";
        UpdateStartCaptureButtonLabel();
        UpdateTourProgress();
    }

    private static GuidedCoverageItem NewCoverageRow(string name, string kind, string requirement, int expectedPositions, bool dynamic) =>
        new() { Name = name, Kind = kind, Requirement = requirement, ExpectedPositions = expectedPositions, IsDynamic = dynamic };

    private static string NormalizeControlKind(string kind) => kind.ToLowerInvariant() switch
    {
        "button" => "button", "hat" or "pov" => "hat", "trigger" => "trigger", "slider" => "slider",
        "stick" => "stick", "axis" => "axis", "switch" => "switch", _ => "other"
    };

    private static string InputKind(string value)
    {
        if (TryReadButton(value, out _)) return "button";
        if (value.StartsWith("axis:", StringComparison.OrdinalIgnoreCase)) return "axis";
        if (System.Text.RegularExpressions.Regex.IsMatch(value, @"^(?:hat|pov)\s*:?\s*\d+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return "hat";
        return "other";
    }

    private static string RequirementFor(string kind) => kind switch
    {
        "button" => "Press and release this button.",
        "axis" => "Move through both ends of the range and return.",
        "hat" => "Cycle through all directions and return to center.",
        _ => "Operate this control and confirm its live input change."
    };

    private bool ApplyProfileButtonMatrix(JoystickLayoutProfile profile)
    {
        int[] mappedButtons = profile.Controls
            .SelectMany(control => control.Inputs)
            .Select(input => TryReadButton(input.Value, out int index) ? index : 0)
            .Where(index => index > 0)
            .Distinct()
            .Order()
            .ToArray();
        _buttonIndicators.Clear();
        foreach (int index in mappedButtons)
            _buttonIndicators.Add(new ButtonIndicator(index, CatalogLabelForButton(index)));
        ButtonMatrixTitle.Text = "PROFILE-MAPPED BUTTONS";
        ButtonMatrixDescription.Text = mappedButtons.Length == 0
            ? "This profile has no button inputs mapped. Axes and hats are shown in their own views."
            : $"Showing {mappedButtons.Length} button inputs recorded in this profile, including button-like hat directions. Other controller buttons are not shown here.";
        ButtonMatrixHelpText.Text = "Press each mapped button to see its input light up. The guided check can verify that profile mappings match your device.";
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
        ButtonMatrixHelpText.Text = "Press the device buttons to identify their inputs. This list shows inputs the system exposes and does not count physical switches.";
    }

    private static BitmapImage LoadFrozenProfileImage(string imagePath)
    {
        Stream imageStream = imagePath.StartsWith("DeviceInspector.Assets.DeviceCatalog/", StringComparison.Ordinal)
            ? typeof(MainWindow).Assembly.GetManifestResourceStream(imagePath) ?? throw new FileNotFoundException("The bundled profile image is missing.")
            : File.OpenRead(imagePath);
        var bitmap = new BitmapImage();
        using (imageStream)
        {
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = imageStream;
            bitmap.EndInit();
        }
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
        CreateProfileButton.Visibility = Visibility.Collapsed;
        ExportProfileButton.Visibility = Visibility.Collapsed;
        LayoutCoverageText.Text = "LIVE INPUT";
        DeviceProfileFallback.Text = status;
        DeviceProfileFallback.Visibility = Visibility.Visible;
        CustomProfileControlsViewport.Visibility = Visibility.Collapsed;
        _profileControlSummaries.Clear();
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
            string key = match.Groups[1].Value.ToUpperInvariant() switch { "RX" => "RotationX", "RY" => "RotationY", "RZ" => "RotationZ", "SLIDER" => "Slider1", "SLIDER1" => "Slider1", "SLIDER2" => "Slider2", var axis => axis };
            var axisValue = snapshot.Axes.FirstOrDefault(pair => pair.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(axisValue.Key))
            {
                int baseline = (_capture?.Baseline ?? _deviceBaseline)?.Axes.FirstOrDefault(pair => pair.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value ?? 0;
                return Math.Abs((long)axisValue.Value - baseline) > 3000;
            }
        }
        var hat = System.Text.RegularExpressions.Regex.Match(value, @"^(?:hat|pov)\s*:?\s*(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return hat.Success && int.TryParse(hat.Groups[1].Value, out int number) && number > 0 && number <= snapshot.Pov.Length && snapshot.Pov[number - 1].RawValue >= 0;
    }

    private void UpdateGuidedCoverage(InputSnapshot snapshot)
    {
        if (_capture is null) return;
        if (IsGuidedDiscoverySession())
            AddUnconfirmedObservedInputs(_capture);
        else
            AssignDynamicCoverageInputs(snapshot);

        foreach (var item in _guidedCoverageItems)
        {
            if (item.IsResolved || item.Status == "Observed") continue;
            if (item.Kind == "button") EvaluateButtonCoverage(item, _capture);
            else if (item.Kind == "axis") EvaluateAxisCoverage(item, _capture, snapshot);
            else if (item.Kind == "hat") EvaluateHatCoverage(item, _capture);
        }

        _capture.CoverageItems = _guidedCoverageItems.Select(item => new CoverageReportItem
        {
            Name = item.Name,
            Kind = item.Kind,
            Status = item.Status,
            Evidence = item.Evidence,
            Inputs = item.Inputs.ToList()
        }).ToList();
        _capture.CoverageComplete = IsCoverageComplete();
        _capture.CoverageSummary = BuildCoverageSummary();
        UpdateTourProgress();
    }

    private bool IsGuidedDiscoverySession() =>
        _physicalInventory is { CountsKnown: false } ||
        (_creatingCustomProfile && _joystickLayoutProfile is { IsCustom: true, CustomProfile.PhysicalCountsKnown: false });

    private void AddUnconfirmedObservedInputs(CaptureSession capture)
    {
        foreach (var input in capture.Events)
        {
            if (input.Kind is not ("button" or "axis" or "pov")) continue;
            string key;
            string value;
            string kind;
            string name;
            if (input.Kind == "button" && TryReadButton(input.Control, out int button))
            {
                key = value = $"button:{button}"; kind = "button"; name = $"Button {button}";
            }
            else if (input.Kind == "axis")
            {
                key = value = $"axis:{AxisProfileToken(input.Control)}"; kind = "axis"; name = $"{input.Control} axis";
            }
            else
            {
                var match = System.Text.RegularExpressions.Regex.Match(input.Control, @"^POV\s+(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (!match.Success) continue;
                key = value = $"hat:{match.Groups[1].Value}"; kind = "hat"; name = $"POV {match.Groups[1].Value}";
            }
            if (_guidedCoverageItems.Any(item => item.Inputs.Contains(value, StringComparer.OrdinalIgnoreCase))) continue;
            var requirement = kind switch
            {
                "button" => "Press and release this button input.",
                "axis" => "Sweep this axis from neutral/rest through both ends, then return it.",
                "hat" => "Cycle all directions, return to center, then finish this hat.",
                _ => "Operate this input and verify its full range."
            };
            var row = NewCoverageRow(name, kind, requirement, 0, kind == "hat");
            row.AddInput(value);
            _guidedCoverageItems.Add(row);
        }
    }

    private void AssignDynamicCoverageInputs(InputSnapshot snapshot)
    {
        var current = _guidedCoverageItems.FirstOrDefault(item => !item.IsResolved && item.Status != "Observed");
        if (current is null || !current.IsDynamic) return;
        var events = _capture!.Events;
        if (current.Kind == "button" && current.Inputs.Count == 0)
        {
            var used = _guidedCoverageItems.Where(item => !ReferenceEquals(item, current)).SelectMany(item => item.Inputs).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var input in events.Skip(Math.Clamp(_coverageEventCursor, 0, events.Count)).Where(item => item.Kind == "button" && item.Value == "pressed"))
            {
                if (!TryReadButton(input.Control, out int button)) continue;
                string mapping = $"button:{button}";
                if (used.Contains(mapping)) continue;
                current.AddInput(mapping);
                break;
            }
        }
        else if (current.Kind == "axis" && current.Inputs.Count == 0)
        {
            var baseline = _capture.Baseline;
            if (baseline is not null)
            {
                var used = _guidedCoverageItems.Where(item => !ReferenceEquals(item, current)).SelectMany(item => item.Inputs).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var candidate = snapshot.Axes
                    .Select(pair => (pair.Key, Delta: Math.Abs((long)pair.Value - baseline.Axes.GetValueOrDefault(pair.Key, pair.Value))))
                    .Where(item => item.Delta >= 3000 && !used.Contains($"axis:{AxisProfileToken(item.Key)}"))
                    .OrderByDescending(item => item.Delta).FirstOrDefault();
                if (candidate.Key is not null) current.AddInput($"axis:{AxisProfileToken(candidate.Key)}");
            }
        }
        else if (current.Kind == "hat")
        {
            foreach (var input in events.Skip(Math.Clamp(_coverageEventCursor, 0, events.Count)))
            {
                if (input.Kind == "pov")
                {
                    var match = System.Text.RegularExpressions.Regex.Match(input.Control, @"^POV\s+(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (match.Success) current.AddInput($"hat:{match.Groups[1].Value}");
                }
                else if (input.Kind == "button" && input.Value == "pressed" && TryReadButton(input.Control, out int button))
                {
                    var used = _guidedCoverageItems.Where(item => !ReferenceEquals(item, current)).SelectMany(item => item.Inputs).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    string mapping = $"button:{button}";
                    if (!used.Contains(mapping)) current.AddInput(mapping);
                }
            }
        }
        _coverageEventCursor = events.Count;
    }

    private void EvaluateButtonCoverage(GuidedCoverageItem item, CaptureSession capture)
    {
        var buttons = item.Inputs.Select(value => TryReadButton(value, out int number) ? number : 0).Where(number => number > 0).ToArray();
        if (buttons.Length == 0)
        {
            item.SetProgress("Not tested", item.IsDynamic ? "Waiting for a button press and release." : "The profile has no input mapping for this control.");
            return;
        }
        bool allComplete = true;
        foreach (int button in buttons)
        {
            var transitions = capture.Events.Where(input => input.Kind == "button" && TryReadButton(input.Control, out int index) && index == button).ToList();
            int pressIndex = transitions.FindIndex(input => input.Value == "pressed");
            bool releasedAfterPress = pressIndex >= 0 && transitions.Skip(pressIndex + 1).Any(input => input.Value == "released");
            item.PressSeen |= pressIndex >= 0;
            item.ReleaseSeen |= releasedAfterPress;
            allComplete &= pressIndex >= 0 && releasedAfterPress;
        }
        item.SetProgress(allComplete ? "Verified" : item.PressSeen ? "In progress" : "Not tested",
            allComplete ? "Press and release observed." : item.PressSeen ? "Press seen; release the control to finish." : "Press this control, then release it.");
    }

    private void EvaluateAxisCoverage(GuidedCoverageItem item, CaptureSession capture, InputSnapshot current)
    {
        if (item.Inputs.Count == 0)
        {
            item.SetProgress("Not tested", "No axis mapping detected yet. Move one analog control through its range.");
            return;
        }
        var mappedAxes = item.Inputs.Select(AxisKeyForInput).Where(key => key is not null).Cast<string>().ToArray();
        if (mappedAxes.Length == 0) { item.SetProgress("Needs review", "The profile input could not be interpreted as an axis."); return; }
        double minimumSpan = 100;
        var spans = new List<string>();
        foreach (string key in mappedAxes)
        {
            var monitor = _axisMonitors.FirstOrDefault(axis => axis.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (monitor is null) { minimumSpan = 0; continue; }
            var positions = capture.Snapshots.Append(current)
                .Where(sample => sample.Axes.Keys.Any(axisKey => axisKey.Equals(key, StringComparison.OrdinalIgnoreCase)))
                .Select(sample => monitor.PositionPercentFor(sample.Axes.First(pair => pair.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value))
                .ToArray();
            double span = positions.Length == 0 ? 0 : positions.Max() - positions.Min();
            minimumSpan = Math.Min(minimumSpan, span);
            double? baselinePosition = capture.Baseline?.Axes.FirstOrDefault(pair => pair.Key.Equals(key, StringComparison.OrdinalIgnoreCase)) is { Key: not null } baseline
                ? monitor.PositionPercentFor(baseline.Value)
                : null;
            var assessment = ClassifyAxisRange(baselinePosition, positions.Length == 0 ? 50 : positions.Min(), positions.Length == 0 ? 50 : positions.Max());
            spans.Add($"{key}: {span:0}% span; {assessment.Description}");
        }
        bool fullRange = minimumSpan >= 70;
        item.SetProgress(fullRange ? "Verified" : minimumSpan > 4 ? "In progress" : "Not tested",
            fullRange ? $"Broad axis travel observed. {string.Join(" · ", spans)}" : $"Range observed: {string.Join(" · ", spans)}. Continue toward both ends and return the control to its neutral/rest position.");
    }

    private static AxisRangeAssessment ClassifyAxisRange(double? baselinePercent, double observedMinimumPercent, double observedMaximumPercent)
    {
        if (baselinePercent is null) return new("Inconclusive", null, "Starting position unavailable");
        double baseline = baselinePercent.Value;
        double span = observedMaximumPercent - observedMinimumPercent;
        if (span < 70) return new("Inconclusive", null, $"Sweep covers {span:0}% of range; move farther toward both ends");
        if (baseline is >= 35 and <= 65 && observedMinimumPercent <= 20 && observedMaximumPercent >= 80)
            return new("Centered/bipolar candidate", baseline, $"Centered/bipolar candidate; neutral/start at {baseline:0}% of range");
        if (baseline <= 15 && observedMaximumPercent >= 80)
            return new("One-sided, rest near minimum candidate", baseline, $"One-sided candidate; rest/start near minimum ({baseline:0}% of range)");
        if (baseline >= 85 && observedMinimumPercent <= 20)
            return new("One-sided, rest near maximum candidate", baseline, $"One-sided candidate; rest/start near maximum ({baseline:0}% of range)");
        return new("Inconclusive", null, $"Sweep observed, but the starting position ({baseline:0}%) does not establish neutral/rest behavior");
    }

    private void EvaluateHatCoverage(GuidedCoverageItem item, CaptureSession capture)
    {
        var buttonInputs = item.Inputs.Where(value => TryReadButton(value, out _)).ToList();
        if (buttonInputs.Count > 0)
        {
            int verifiedActions = 0;
            foreach (string value in buttonInputs)
            {
                _ = TryReadButton(value, out int button);
                var transitions = capture.Events.Where(input => input.Kind == "button" && TryReadButton(input.Control, out int index) && index == button).ToList();
                int pressed = transitions.FindIndex(input => input.Value == "pressed");
                if (pressed >= 0 && transitions.Skip(pressed + 1).Any(input => input.Value == "released"))
                {
                    verifiedActions++;
                    item.SeenPositions.Add(value);
                }
            }
            int required = item.ExpectedPositions > 0 ? Math.Max(item.ExpectedPositions, buttonInputs.Count) : Math.Max(4, buttonInputs.Count);
            bool verified = verifiedActions >= required;
            item.SetProgress(verified ? "Verified" : verifiedActions > 0 ? "In progress" : "Not tested",
                $"{verifiedActions}/{required} distinct hat actions pressed and released." );
            return;
        }

        var povNumbers = item.Inputs.Select(value => System.Text.RegularExpressions.Regex.Match(value, @"^(?:hat|pov)\s*:?(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            .Where(match => match.Success).Select(match => int.Parse(match.Groups[1].Value)).ToArray();
        if (povNumbers.Length == 0)
        {
            item.SetProgress("Not tested", "Cycle the hat; no POV or directional button mapping has been detected yet.");
            return;
        }
        foreach (var input in capture.Events.Where(input => input.Kind == "pov"))
        {
            var match = System.Text.RegularExpressions.Regex.Match(input.Control, @"^POV\s+(\d+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!match.Success || !povNumbers.Contains(int.Parse(match.Groups[1].Value))) continue;
            string direction = input.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            if (!string.IsNullOrWhiteSpace(direction) && !direction.Equals("Centered", StringComparison.OrdinalIgnoreCase)) item.SeenPositions.Add(direction);
        }
        int expected = item.ExpectedPositions > 0 ? item.ExpectedPositions : 8;
        bool complete = item.ExpectedPositions > 0 && item.SeenPositions.Count >= expected;
        item.SetProgress(complete ? "Verified" : item.SeenPositions.Count > 0 ? "In progress" : "Not tested",
            item.ExpectedPositions == 0
                ? $"{item.SeenPositions.Count} directions observed: {string.Join(", ", item.SeenPositions.OrderBy(value => value, StringComparer.OrdinalIgnoreCase))}. Finish the hat after cycling every position."
                : $"{Math.Min(item.SeenPositions.Count, expected)}/{expected} directions observed: {(item.SeenPositions.Count == 0 ? "none" : string.Join(", ", item.SeenPositions.OrderBy(value => value, StringComparer.OrdinalIgnoreCase)))}.");
    }

    private void UpdateTourProgress()
    {
        var pending = _guidedCoverageItems.FirstOrDefault(item => !item.IsResolved && item.Status != "Observed");
        int total = _guidedCoverageItems.Count;
        int verified = _guidedCoverageItems.Count(item => item.IsVerified);
        int absent = _guidedCoverageItems.Count(item => item.Status == "Not present");
        int remaining = total - verified - absent;
        if (HasConfirmedCoveragePlan())
        {
            bool profileVerified = pending is null && absent == 0 && total > 0 && _joystickLayoutProfile is { IsCustom: false };
            TourProgressText.Text = total == 0 ? "No controls listed" : profileVerified
                ? $"Profile verified · {verified}/{total} controls responded"
                : $"{verified}/{total} verified · {absent} absent · {remaining} remain";
            TourProgressBar.Value = total == 0 ? 0 : verified * 100d / total;
            GuidedStepPrompt.Text = pending is null
                ? absent > 0 ? $"Check complete with {absent} profile item(s) marked not present. Review the mismatch; it may indicate a different configuration or an incorrect profile."
                    : profileVerified ? $"All {total} controls in the matched profile responded. The check does not change the joystick or profile. Save a diagnostic report only if you’re troubleshooting; otherwise, you’re done."
                    : "All listed controls are verified. Stop the tour to review the coverage report."
                : $"Next: {pending.Name}. {pending.Requirement}";
            CoverageSummaryText.Text = _physicalInventory is { CountsKnown: true } inventory
                ? inventory.InventoryMethod.StartsWith("guided-discovery", StringComparison.OrdinalIgnoreCase)
                    ? $"Tour-discovered mappings: {inventory.Buttons} button inputs · {inventory.Axes} axes · {inventory.Hats} POV hats. You confirmed the tour covered every control; button-based hats may need relabeling in the profile editor."
                    : $"Declared inventory: {inventory.Buttons} buttons · {inventory.Axes} axes/knobs · {inventory.Hats} hats. Progress is based on this physical list."
                : _joystickLayoutProfile?.IsCustom == true && _activeCustomProfile is { CoverageComplete: false }
                    ? _activeCustomProfile.CoverageSummary
                    : "Expected controls come from the matched model profile. If your device differs, mark absent items; the report will preserve the mismatch.";
        }
        else
        {
            int recorded = _guidedCoverageItems.Count;
            TourProgressText.Text = recorded > 0
                ? $"{_guidedCoverageItems.Count(item => item.IsVerified)}/{recorded} discovered mappings verified · physical count not confirmed"
                : "0 inputs observed · physical coverage unconfirmed";
            TourProgressBar.Value = 0;
            GuidedStepPrompt.Text = pending is not null
                ? $"Next: {pending.Name}. {pending.Requirement}"
                : recorded > 0
                    ? "All recorded mappings were observed, but without a physical inventory the app cannot confirm that no control was missed."
                    : "Move one physical control at a time. The app lists input changes, but cannot know whether another physical control was missed.";
            CoverageSummaryText.Text = IsGuidedDiscoverySession()
                ? $"{recorded} unique inputs discovered so far. Press/release each button, sweep each axis through at least 70% of its range, and finish each POV hat. Then confirm whether the tour included every physical control."
                : _activeCustomProfile?.CoverageSummary ?? "No physical totals were declared. The report will include observed inputs and explicitly state that full physical coverage could not be confirmed.";
        }
        MarkCurrentControlAbsentButton.Visibility = pending is not null && _capture is not null ? Visibility.Visible : Visibility.Collapsed;
        FinishCurrentHatButton.Visibility = pending is { Kind: "hat", ExpectedPositions: 0, IsDynamic: true } && _capture is not null ? Visibility.Visible : Visibility.Collapsed;
        ConfirmFourWayHatButton.Visibility = pending is { Kind: "hat", ExpectedPositions: 8 } && pending.SeenPositions.Count >= 4 && _capture is not null ? Visibility.Visible : Visibility.Collapsed;
        FinishDiscoveryButton.Visibility = IsGuidedDiscoverySession() && _capture is not null && _guidedCoverageItems.Count > 0
            ? Visibility.Visible : Visibility.Collapsed;
        UpdateStartCaptureButtonLabel();
    }

    private void FinishDiscoveryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_capture is null || !IsGuidedDiscoverySession()) return;
        if (_guidedCoverageItems.Count == 0)
        {
            AppDialog.Show(this, "No new input mappings have been observed yet. Operate each physical control one at a time, then finish the listed checks.", "Nothing discovered yet", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var incomplete = _guidedCoverageItems.FirstOrDefault(item => !item.IsVerified);
        if (incomplete is not null)
        {
            GuidedStepPrompt.Text = $"Finish or resolve {incomplete.Name} before completing discovery. {incomplete.Evidence}";
            AppDialog.Show(this, $"{incomplete.Name} is still {incomplete.Status.ToLowerInvariant()}. Complete its check first, or mark it absent if it is not on this device.", "Discovery is not complete", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        int buttons = _guidedCoverageItems.Count(item => item.Kind == "button");
        int axes = _guidedCoverageItems.Count(item => item.Kind == "axis");
        int hats = _guidedCoverageItems.Count(item => item.Kind == "hat");
        string counts = $"{buttons} button inputs, {axes} axes, and {hats} POV hats";
        string warning = "These totals count unique input mappings observed during this tour. A hat reported as four directional buttons appears as button inputs until you identify it while editing the profile. Confirm only if you operated every physical control.";
        if (AppDialog.Show(this, $"The tour verified {counts}.\n\n{warning}\n\nDo these totals cover every physical control on this device?", "Confirm discovered controls", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        string profileName = _physicalInventory?.ProfileName ?? _activeCustomProfile?.Name ?? _selectedDevice?.ProductName ?? _selectedDevice?.Name ?? "Custom device";
        _physicalInventory = new PhysicalInventory(true, buttons, axes, hats, 0, profileName, "guided-discovery-user-confirmed");
        _capture.CoveragePlanSource = "guided-discovery-user-confirmed";
        _capture.Events.Add(new InputEvent
        {
            TimestampUtc = DateTime.UtcNow,
            Kind = "coverage",
            Control = "Physical inventory",
            Value = $"User confirmed discovered totals: {counts}"
        });
        if (_lastSnapshot is not null) UpdateGuidedCoverage(_lastSnapshot);
        UpdateTourProgress();
    }

    private static string? AxisKeyForInput(string input)
    {
        var match = System.Text.RegularExpressions.Regex.Match(input, @"^axis\s*:?\s*([a-z0-9]+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[1].Value.ToUpperInvariant() switch
        {
            "RX" => "RotationX", "RY" => "RotationY", "RZ" => "RotationZ", "SLIDER" or "SLIDER1" => "Slider1", "SLIDER2" => "Slider2",
            var key => key
        };
    }

    private void MarkCurrentControlAbsent_Click(object sender, RoutedEventArgs e)
    {
        var item = _guidedCoverageItems.FirstOrDefault(candidate => !candidate.IsResolved && candidate.Status != "Observed");
        if (item is null) return;
        item.SetProgress("Not present", "User marked this profile control absent on the current setup.");
        _capture?.Events.Add(new InputEvent { TimestampUtc = DateTime.UtcNow, Kind = "coverage", Control = item.Name, Value = "marked absent by user" });
        UpdateTourProgress();
    }

    private void FinishCurrentHat_Click(object sender, RoutedEventArgs e)
    {
        var item = _guidedCoverageItems.FirstOrDefault(candidate => !candidate.IsResolved && candidate.Status != "Observed" && candidate.Kind == "hat");
        if (item is null) return;
        int count = item.SeenPositions.Count;
        if (count < 4)
        {
            AppDialog.Show(this, "At least four distinct hat positions or directional inputs must be observed before confirming this hat.", "Hat not fully recorded", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        item.ExpectedPositions = count;
        item.SetProgress("Verified", $"User confirmed this hat is complete after {count} distinct positions/actions were observed.");
        UpdateTourProgress();
    }

    private void ConfirmFourWayHat_Click(object sender, RoutedEventArgs e)
    {
        var item = _guidedCoverageItems.FirstOrDefault(candidate => !candidate.IsResolved && candidate.Kind == "hat" && candidate.ExpectedPositions == 8);
        if (item is null) return;
        item.ExpectedPositions = 4;
        EvaluateHatCoverage(item, _capture ?? LastCapture ?? new CaptureSession());
        UpdateTourProgress();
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
        bool deviceWasLost = false;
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
                ApplicationLog.Warning("input-buffer.read-failed", result.BufferedError);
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
                UpdateGuidedCoverage(snapshot);
            }
            else _lastSnapshot = snapshot;
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(selected, _selectedDevice)) return;
            if (IsDirectInputDeviceLost(ex))
            {
                // DirectInput reports a device removal as INPUTLOST. This is an expected
                // unplug path, so clear it silently instead of presenting it as a poll error.
                deviceWasLost = true;
                ApplicationLog.Info("device-session.input-lost", "The selected DirectInput device was removed or became unavailable.");
            }
            else
            {
                ApplicationLog.Error("device-session.poll-failed", ex, $"provider={selected.Provider}");
                selected.EnumerationErrors = selected.EnumerationErrors.Append($"Live input polling failed: {ex.GetType().Name}: {ex.Message}").ToList();
                _pollTimer.Stop();
                FooterStatusText.Text = $"Input polling error: {ex.GetType().Name}: {ex.Message}. Reselect the controller after it reconnects.";
                StopCapture();
            }
        }
        finally { _deviceIoGate.Release(); }
        if (deviceWasLost) await HandleDisconnectedDeviceAsync(selected);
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
        if (_joystickLayoutProfile is null)
        {
            while (_buttonIndicators.Count < snapshot.Buttons.Length)
            {
                int index = _buttonIndicators.Count + 1;
                var indicator = new ButtonIndicator(index, CatalogLabelForButton(index));
                indicator.SetPressed(snapshot.Buttons[index - 1]);
                _buttonIndicators.Add(indicator);
            }
        }
        int mappedButtonCount = _joystickLayoutProfile?.Controls.SelectMany(control => control.Inputs)
            .Select(input => TryReadButton(input.Value, out int button) ? button : 0)
            .Where(button => button > 0)
            .Distinct()
            .Count() ?? 0;
        string heldText = _joystickLayoutProfile is null
            ? $"{pressedCount} button inputs active"
            : $"{_buttonIndicators.Count(indicator => indicator.IsPressed)} of {mappedButtonCount} mapped buttons pressed";
        if (HeldCountText.Text != heldText) HeldCountText.Text = heldText;
        foreach (var axis in _axisMonitors)
            if (snapshot.Axes.TryGetValue(axis.Key, out int value)) axis.Update(value);
        foreach (var pair in _axisPairMonitors) pair.Update();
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
        UpdateLayoutMarkers(snapshot);
        if (_capture is not null)
        {
            foreach (var control in _joystickLayoutProfile?.Controls ?? [])
                foreach (var input in control.Inputs)
                    if (IsInputActive(input.Value, snapshot)) _observedLayoutInputs.Add(input.Value);
            CaptureStatusText.Text = $"Recording · {_capture.Snapshots.Count} samples · {_capture.Events.Count} changes";
            EventCountText.Text = $"{_capture.Events.Count} captured";
        }
    }

    private void StartCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedDevice is null || _lastSnapshot is null) return;
        try { _ = _joystick?.GetBufferedData(); } catch { }
        bool resume = LastCapture is not null && LastCapture.DeviceName == _selectedDevice.Name &&
            _guidedCoverageItems.Any(item => !item.IsResolved && item.Status != "Observed");
        if (resume)
        {
            _capture = LastCapture;
            _capture!.EndedUtc = null;
            _capture.Events.Add(new InputEvent { TimestampUtc = DateTime.UtcNow, Control = "Tour resumed", Value = "Continuing remaining checklist items", Kind = "resume" });
        }
        else
        {
            foreach (var item in _guidedCoverageItems) item.ResetForNewTour(item.IsDynamic);
            _observedLayoutInputs.Clear();
            _capture = new CaptureSession
            {
                StartedUtc = DateTime.UtcNow,
                DeviceInstanceGuid = _selectedDevice.InstanceGuid,
                DeviceName = _selectedDevice.Name,
                Baseline = _lastSnapshot,
                DirectInputBufferSize = _selectedDevice.BufferedInputBufferSizeActual,
                CoveragePlanSource = IsGuidedDiscoverySession() ? "guided-discovery" : _joystickLayoutProfile is not null ? "matched-profile" : _physicalInventory?.CountsKnown == true ? "declared-physical-inventory" : "no-physical-counts-declared"
            };
            _capture.Events.Add(new InputEvent
            {
                TimestampUtc = _capture.StartedUtc,
                Control = "Baseline",
                Value = DescribeSnapshot(_lastSnapshot),
                Kind = "baseline"
            });
            _capture.Snapshots.Add(_lastSnapshot);
            _visibleEvents.Clear();
            AddVisibleEvent($"Baseline recorded: {DescribeSnapshot(_lastSnapshot)}");
        }
        _coverageEventCursor = _capture.Events.Count;
        LastCapture = _capture;
        CaptureInstruction.Text = IsGuidedDiscoverySession()
            ? "Axes are measured from the starting position, so leave centered sticks centered and triggers at rest before you start. Operate every control one at a time; new unique mappings appear in the checklist. Finish each button/axis/hat check, then confirm discovery only when every physical control has been exercised."
            : _physicalInventory?.CountsKnown == true || _joystickLayoutProfile is not null
            ? "Before starting, center sticks or leave triggers at rest. Follow each checklist prompt: press/release buttons, sweep each axis to both ends and return, and cycle each hat. You can resume after stopping; unresolved items stay listed."
            : "Move one physical control at a time. Observed input slots will be listed, but without declared physical counts the app cannot confirm that no control was missed.";
        StartCaptureButton.IsEnabled = false;
        StopCaptureButton.IsEnabled = true;
        StartCaptureButton.Content = resume ? "Resume remaining checks" : "Start guided verification";
        SaveProfileDraftButton.Visibility = Visibility.Collapsed;
        CaptureStatusText.Text = resume ? "Resumed guided check" : "Recording local verification evidence";
        FooterStatusText.Text = resume ? "Guided check resumed. Continue with the highlighted control." : "Guided verification started. Samples and progress stay local in memory.";
        EventCountText.Text = $"{_capture.Events.Count} captured";
        UpdateTourProgress();
    }

    private async void StopCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        bool buildingProfile = _creatingCustomProfile;
        StopCapture();
        SaveProfileDraftButton.Visibility = buildingProfile ? Visibility.Visible : Visibility.Collapsed;
        SaveProfileDraftButton.Content = IsCoverageComplete()
            ? "Save verified profile"
            : "Save profile with gaps";
        await SaveAutomaticReportIfRequestedAsync();
    }

    private void StopCapture()
    {
        if (_capture is not null)
        {
            if (_lastSnapshot is not null) UpdateGuidedCoverage(_lastSnapshot);
            _capture.EndedUtc = DateTime.UtcNow;
            _capture.AxisSummaries = BuildAxisSummaries(_selectedDevice, _capture.Snapshots, GetAxisInversionMap());
            LastCapture = _capture;
            UpdateTourProgress();
            _capture = null;
            CaptureStatusText.Text = "Check paused · results kept in memory";
            FooterStatusText.Text = $"Guided check paused at {DateTime.Now:T}. Review the remaining coverage or resume later.";
        }
        StopCaptureButton.IsEnabled = false;
        StartCaptureButton.IsEnabled = _selectedDevice is not null && (_joystick is not null || _rawGameController is not null);
        UpdateStartCaptureButtonLabel();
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

    private static List<AxisObservation> BuildAxisSummaries(
        DeviceEntry? device,
        IEnumerable<InputSnapshot> snapshots,
        IReadOnlyDictionary<string, bool>? axisInversionMap = null)
    {
        var samples = snapshots.ToArray();
        if (device is null || samples.Length == 0) return [];
        var summaries = new List<AxisObservation>();
        var axisObjects = device.Objects.Where(item => item.InputCategory == "Axis" && item.StateValueKey is not null).ToList();
        var axisKeys = axisObjects.Select(axis => axis.StateValueKey!)
            .Concat(device.Provider == "Windows.Gaming.Input" ? samples.SelectMany(sample => sample.Axes.Keys) : [])
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (string key in axisKeys)
        {
            int[] values = samples.Where(sample => sample.Axes.ContainsKey(key)).Select(sample => sample.Axes[key]).ToArray();
            if (values.Length == 0) continue;
            var axis = axisObjects.FirstOrDefault(item => item.StateValueKey!.Equals(key, StringComparison.OrdinalIgnoreCase));
            string? rangeText = axis?.Properties.FirstOrDefault(property => property.Name.Equals("Range", StringComparison.OrdinalIgnoreCase))?.Value;
            var (rangeMinimum, rangeMaximum) = ParseInputRange(rangeText);
            string rangeSource = "DirectInput range property unavailable";
            if (device.Provider == "Windows.Gaming.Input")
            {
                rangeMinimum = 0;
                rangeMaximum = 65535;
                rangeSource = "Windows.Gaming.Input normalized axis value (0–1 mapped to 0–65535)";
            }
            else if (rangeMinimum is int directInputMinimum && rangeMaximum is int directInputMaximum && directInputMaximum > directInputMinimum)
                rangeSource = "DirectInput axis range property";
            double? baselinePositionPercent = null;
            double? observedRangeCoveragePercent = null;
            AxisRangeAssessment assessment = new("Inconclusive", null, "Configured axis range unavailable");
            if (rangeMinimum is int minimum && rangeMaximum is int maximum && maximum > minimum)
            {
                baselinePositionPercent = Math.Clamp((values[0] - minimum) * 100d / (maximum - minimum), 0, 100);
                double minimumObservedPercent = Math.Clamp((values.Min() - (double)minimum) * 100d / (maximum - minimum), 0, 100);
                double maximumObservedPercent = Math.Clamp((values.Max() - (double)minimum) * 100d / (maximum - minimum), 0, 100);
                observedRangeCoveragePercent = maximumObservedPercent - minimumObservedPercent;
                assessment = ClassifyAxisRange(baselinePositionPercent, minimumObservedPercent, maximumObservedPercent);
            }
            summaries.Add(new AxisObservation
            {
                ObjectName = axis?.Name ?? AxisName(key),
                StateValueKey = key,
                IsInverted = axisInversionMap?.GetValueOrDefault(key) ?? false,
                UsagePage = axis?.UsagePage ?? 0,
                Usage = axis?.Usage ?? 0,
                ExpectedDirectInputRange = rangeText,
                RangeSource = rangeSource,
                ConfiguredMinimum = rangeMinimum,
                ConfiguredMaximum = rangeMaximum,
                SampleCount = values.Length,
                BaselineValue = values[0],
                BaselinePositionPercent = baselinePositionPercent,
                RangeBehavior = assessment.Classification,
                NeutralPositionPercent = assessment.NeutralPositionPercent,
                RangeAssessment = assessment.Description,
                MinimumObserved = values.Min(),
                MaximumObserved = values.Max(),
                ObservedSpanMidpoint = values.Min() + ((long)values.Max() - values.Min()) / 2,
                ObservedRangeCoveragePercent = observedRangeCoveragePercent,
                FinalValue = values[^1]
            });
        }
        return summaries;
    }

    private Dictionary<string, bool> GetAxisInversionMap() =>
        _axisMonitors.ToDictionary(axis => axis.Key, axis => axis.IsInverted, StringComparer.OrdinalIgnoreCase);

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
        var savedCapture = _capture ?? LastCapture;
        string coverage = savedCapture?.CoverageSummary ?? BuildCoverageSummary();
        string summary = $"Device: {_selectedDevice.Name}\nInput provider: {_selectedDevice.Provider}\n\nCoverage: {coverage}\nCoverage confirmed: {(savedCapture?.CoverageComplete == true ? "yes" : "no")}\n\nReported API slots: {_selectedDevice.ReportedButtonCount} buttons, {_selectedDevice.ReportedAxisCount} axes, {_selectedDevice.ReportedSwitchCount} switches/POVs\nDirectInput button objects: {_selectedDevice.ButtonObjectCount}\nAttached DirectInput devices inventoried: {_directInputInventory.Count}\nWindows HID devices: {_selectedDevice.HidDevices.Count}; parsed HID interfaces: {_selectedDevice.HidInterfaces.Count}\nCaptured events: {savedCapture?.Events.Count ?? 0}; buffered events: {savedCapture?.BufferedEvents.Count ?? 0}; snapshots: {savedCapture?.Snapshots.Count ?? 0}\n\nThe archive includes the attached DirectInput inventory, device/object properties, guided checklist evidence, unresolved or absent controls, and observed input mappings. API slot counts are not physical counts. Keyboard and pointer devices are inventoried but their input is not recorded. Raw HID input report bytes are not included. Nothing is uploaded.";
        var dialog = new SaveArtifactDialog(
            "Save diagnostic report", ".zip", $"Kontrol-Device-Report-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
            "Review the summary, choose a file name and folder, then save the archive locally. Attach it to your support reply yourself; this app does not send it.", summary) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.SelectedPath is not string outputPath) return;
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
            await Task.Run(() => WriteArchive(outputPath, report));
            FooterStatusText.Text = $"Diagnostic archive saved locally to {outputPath}. Attach it to your support reply if you need help.";
        }
        catch (Exception ex)
        {
            ApplicationLog.Error("report.save-failed", ex);
            AppDialog.Show(this, $"The report could not be saved.\n\n{ex.GetType().Name}: {ex.Message}", "Save failed", MessageBoxButton.OK, MessageBoxImage.Error);
            FooterStatusText.Text = $"Report save failed: {ex.Message}";
        }
    }

    private DeviceDiagnosticReport BuildReport()
    {
        var device = _selectedDevice!;
        var capture = _capture ?? LastCapture;
        var axisInversionMap = GetAxisInversionMap();
        if (capture is not null) capture.AxisSummaries = BuildAxisSummaries(device, capture.Snapshots, axisInversionMap);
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
                Name = "Input Device Inspector",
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
            AxisInversionSettings = _axisMonitors.Select(axis => new AxisInversionSetting
            {
                AxisName = axis.Name,
                StateValueKey = axis.Key,
                IsInverted = axis.IsInverted
            }).ToList(),
            Capture = capture,
            DirectInputDevices = _directInputInventory,
            ForceFeedbackState = forceFeedbackState,
            ForceFeedbackStateError = forceFeedbackStateError,
            Notes = [
                capture?.CoverageSummary ?? BuildCoverageSummary(),
                capture?.CoverageComplete == true
                    ? "Coverage is marked confirmed because every control in the selected matched profile, user-declared inventory, or tour-discovered inventory confirmed by the user was verified. This claim covers that checklist only."
                    : "Full physical coverage is unconfirmed. A list of observed API inputs cannot prove that every physical button, axis, knob, hat, or selector was exercised.",
                "Collection is local. A temporary DirectInput event buffer is set on this application's device instance only; it is not saved as device configuration and no data is uploaded.",
                "Instance-specific suffixes in Windows HID PnP device paths are redacted.",
                "The report inventories all attached DirectInput device classes and records device properties, capabilities, object properties, supported force-feedback effects, and available joystick-state fields.",
                "DirectInput device and object property getters are read individually. Unsupported or unavailable properties include an error instead of being omitted silently.",
                "Keyboard and pointer devices are inventoried only; their input is not recorded.",
                "Parsed HID report capability summaries are included. Individual HID input report bytes and the raw HID report descriptor bytes are not captured.",
                "Button and axis indices reflect the order exposed by the DirectInput object enumeration in this report.",
                "Axis observations include the DirectInput configured minimum/maximum when available, or Windows.Gaming.Input normalized scale, plus baseline position, sampled minimum/maximum, and range coverage. Centered/bipolar and one-sided/rest classifications are candidates inferred from the starting position and observed sweep; they are inconclusive when the user did not begin at neutral/rest or did not sweep far enough.",
                "Axis inversion settings change only the live visual direction. Raw input values and captured snapshots remain unchanged; the selected inversion state is recorded per axis.",
                "The guided tour asks users to center sticks or leave triggers at rest before recording. Range behavior is inferred from that baseline and the observed travel; it is not a hardware-declared semantic.",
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
        WriteEntry(zip, "README.txt", $"Input Device Inspector diagnostic archive\r\n\r\nCoverage: {report.Capture?.CoverageSummary ?? "No guided coverage checklist was recorded."}\r\nCoverage confirmed: {(report.Capture?.CoverageComplete == true ? "yes" : "no")}\r\n\r\nStart with diagnostic-report.json for Windows/runtime data, all attached DirectInput device classes, device and object properties, capabilities, force-feedback support, HID metadata, per-axis inversion settings, and the per-control guided coverage checklist with evidence and mappings. input-events.csv lists button, axis, and POV changes during the guided check. directinput-buffered-events.csv contains DirectInput's buffered object offset/value events, which can preserve brief presses and extra-object changes between state samples. input-snapshots.jsonl contains periodic DirectInput joystick-state samples. Axis summaries include configured range, inversion setting, baseline position, observed minimum/maximum, observed span midpoint, and observed range coverage.\r\n\r\nKeyboard and pointer devices are inventoried only; their input is not captured. Review this archive before sharing. Device instance-specific suffixes are redacted. The archive is created locally and is never uploaded by this tool. Raw HID descriptor bytes and individual HID input reports are not included.\r\n");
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

internal sealed record AxisRangeAssessment(string Classification, double? NeutralPositionPercent, string Description);

public sealed class DeviceEntry
{
    public string Provider { get; init; } = "DirectInput";
    [JsonIgnore]
    public string RawGameControllerId { get; init; } = "";
    public string Name { get; init; } = "";
    [JsonIgnore]
    public string? CustomProfileName { get; set; }
    [JsonIgnore]
    internal CustomDeviceProfile? MatchedCustomProfile { get; set; }
    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(CustomProfileName) ? Name : CustomProfileName;
    [JsonIgnore]
    public string DisplayDetails => string.IsNullOrWhiteSpace(CustomProfileName) ? ApiLabel : $"{Name} · {ApiLabel}";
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
    private bool _isInverted;

    public string Key { get; } = key;
    public string Name { get; } = name;
    public bool IsSigned { get; } = isSigned;
    public double PositionPercent => _positionPercent;
    public double PositionPercentFor(int value) => Math.Clamp((value - (double)minimum) * 100d / Math.Max(1, (double)maximum - minimum), 0, 100);
    public double DisplayPositionPercent => _isInverted ? 100d - _positionPercent : _positionPercent;
    public double SignedDeflection => (DisplayPositionPercent * 2) - 100;
    public string Detail => _detail;
    public string PositionLabel => _positionLabel;
    public bool IsInverted
    {
        get => _isInverted;
        set
        {
            if (_isInverted == value) return;
            _isInverted = value;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsInverted)));
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DisplayPositionPercent)));
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(SignedDeflection)));
            UpdatePositionLabel();
        }
    }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void Update(int value)
    {
        if (_hasValue && _rawValue == value) return;
        _hasValue = true;
        _rawValue = value;
        _positionPercent = PositionPercentFor(value);
        _detail = $"{semanticLabel} · {_rawValue}";
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(PositionPercent)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DisplayPositionPercent)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(SignedDeflection)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Detail)));
        UpdatePositionLabel();
    }

    private void UpdatePositionLabel()
    {
        double roundedDeflection = Math.Round(SignedDeflection);
        _positionLabel = IsSigned
            ? roundedDeflection == 0 ? "0%" : $"{(roundedDeflection > 0 ? "+" : "−")}{Math.Abs(roundedDeflection):00}%"
            : $"{DisplayPositionPercent:00}%";
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(PositionLabel)));
    }
}

public sealed class AxisPairMonitorViewModel : System.ComponentModel.INotifyPropertyChanged
{
    private readonly AxisMonitorViewModel _xAxis;
    private readonly AxisMonitorViewModel _yAxis;
    private double _dotLeft = 51.5;
    private double _dotTop = 51.5;

    public AxisPairMonitorViewModel(string xKey, string yKey, AxisMonitorViewModel xAxis, AxisMonitorViewModel yAxis)
    {
        _xAxis = xAxis;
        _yAxis = yAxis;
        XLabel = ShortLabel(xKey);
        YLabel = ShortLabel(yKey);
        Name = $"{XLabel} / {YLabel}";
    }

    public string Name { get; }
    public string XLabel { get; }
    public string YLabel { get; }
    public double DotLeft => _dotLeft;
    public double DotTop => _dotTop;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public void Update()
    {
        double left = 56 + Math.Clamp(_xAxis.SignedDeflection, -100, 100) * 0.42 - 4.5;
        double top = 56 - Math.Clamp(_yAxis.SignedDeflection, -100, 100) * 0.42 - 4.5;
        if (Math.Abs(_dotLeft - left) > 0.01)
        {
            _dotLeft = left;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DotLeft)));
        }
        if (Math.Abs(_dotTop - top) > 0.01)
        {
            _dotTop = top;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(DotTop)));
        }
    }

    private static string ShortLabel(string key) => key switch
    {
        "RotationX" => "RX",
        "RotationY" => "RY",
        _ when key.StartsWith("Axis", StringComparison.OrdinalIgnoreCase) => key[4..],
        _ => key
    };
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

public sealed record ProfileControlSummary(string Name, string Kind, string Input);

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
    public bool IsPressed => _pressed;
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
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsPressed)));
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
    public List<CoverageReportItem> CoverageItems { get; set; } = [];
    public bool CoverageComplete { get; set; }
    public string CoverageSummary { get; set; } = "Physical coverage is unconfirmed.";
    public string CoveragePlanSource { get; set; } = "no-physical-counts-declared";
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
    public bool IsInverted { get; init; }
    public int UsagePage { get; init; }
    public int Usage { get; init; }
    public string? ExpectedDirectInputRange { get; init; }
    public string RangeSource { get; init; } = "";
    public int? ConfiguredMinimum { get; init; }
    public int? ConfiguredMaximum { get; init; }
    public int SampleCount { get; init; }
    public int BaselineValue { get; init; }
    public double? BaselinePositionPercent { get; init; }
    public string RangeBehavior { get; init; } = "Inconclusive";
    public double? NeutralPositionPercent { get; init; }
    public string RangeAssessment { get; init; } = "";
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
    public List<AxisInversionSetting> AxisInversionSettings { get; init; } = [];
    public CaptureSession? Capture { get; init; }
    public List<DirectInputDeviceInventory> DirectInputDevices { get; init; } = [];
    public string? ForceFeedbackState { get; init; }
    public string? ForceFeedbackStateError { get; init; }
    public string[] Notes { get; init; } = [];
}

public sealed class AxisInversionSetting
{
    public string AxisName { get; init; } = "";
    public string StateValueKey { get; init; } = "";
    public bool IsInverted { get; init; }
}

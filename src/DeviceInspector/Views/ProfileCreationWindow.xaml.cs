using System.Collections.ObjectModel;
using System.Windows;

namespace Kontrol.DeviceInspector;

public partial class ProfileCreationWindow : Wpf.Ui.Controls.FluentWindow
{
    public ObservableCollection<ProfileControlDraft> Controls { get; } = [];
    public string[] ControlKinds { get; } = ["button", "hat", "axis", "trigger", "slider", "switch", "other"];

    public ProfileCreationWindow(DeviceEntry device, IEnumerable<ProfileControlDraft> controls, string? suggestedName = null, string? coverageSummary = null, string? suggestedBrand = null)
    {
        InitializeComponent();
        DataContext = this;
        ControlList.ItemsSource = Controls;
        DeviceIdentityText.Text = $"{device.Name} · {device.Provider} · VID {DisplayId(device.Provider == "DirectInput" ? device.DirectInputVendorId : device.HardwareVendorId)} / PID {DisplayId(device.Provider == "DirectInput" ? device.DirectInputProductId : device.HardwareProductId)}";
        ProfileNameBox.Text = string.IsNullOrWhiteSpace(suggestedName)
            ? string.IsNullOrWhiteSpace(device.ProductName) ? device.Name : device.ProductName
            : suggestedName;
        BrandBox.Text = suggestedBrand ?? "";
        foreach (var control in controls) Controls.Add(control);
        ObservedCountText.Text = coverageSummary ?? $"{Controls.Count} physical controls prepared from the guided check";
    }

    public string ProfileName => ProfileNameBox.Text.Trim();
    public string Brand => BrandBox.Text.Trim();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileName.Length == 0)
        {
            AppDialog.Show(this, "Enter a profile name before saving.", "Profile name required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (Controls.Count == 0)
        {
            AppDialog.Show(this, "No controls were observed. Run the guided input check, then create the profile.", "No inputs recorded", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (!Controls.Any(control => control.Inputs.Count > 0))
        {
            AppDialog.Show(this, "At least one input mapping is needed. Resume the tour and operate a control before saving.", "No mappings recorded", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private static string DisplayId(string id) => string.IsNullOrWhiteSpace(id) ? "unknown" : id;
}

public sealed class ProfileControlDraft(string input, string name, string kind, int expectedPositions = 0)
{
    public List<string> Inputs { get; } = input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    public string Input => Inputs.Count == 0 ? "No input detected yet" : string.Join(" · ", Inputs);
    public int ExpectedPositions { get; } = expectedPositions;
    public string Name { get; set; } = name;
    public string Kind { get; set; } = kind;
}

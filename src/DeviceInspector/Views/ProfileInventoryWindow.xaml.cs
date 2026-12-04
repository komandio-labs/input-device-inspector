using System.Windows;
using System.Windows.Controls;

namespace Kontrol.DeviceInspector;

public partial class ProfileInventoryWindow : Wpf.Ui.Controls.FluentWindow
{
    public ProfileInventoryWindow(DeviceEntry device)
    {
        InitializeComponent();
        DeviceNameText.Text = $"{device.Name} · {device.Provider}";
        ProfileNameBox.Text = string.IsNullOrWhiteSpace(device.ProductName) ? device.Name : device.ProductName;
    }

    public string ProfileName => ProfileNameBox.Text.Trim();
    public bool CountsKnown => CountsKnownCheckBox.IsChecked == true;
    public int ButtonCount { get; private set; }
    public int AxisCount { get; private set; }
    public int HatCount { get; private set; }
    public int HatPositionCount => int.TryParse((HatPositionsComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out int count) ? count : 0;

    private void CountsKnown_Changed(object sender, RoutedEventArgs e)
    {
        CountsPanel.IsEnabled = CountsKnown;
        CountsPanel.Opacity = CountsKnown ? 1 : 0.55;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileName.Length == 0)
        {
                AppDialog.Show(this, "Enter a profile name to continue.", "Profile name required", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (CountsKnown)
        {
            if (!TryCount(ButtonsBox.Text, out int buttons) || !TryCount(AxesBox.Text, out int axes) || !TryCount(HatsBox.Text, out int hats) || buttons + axes + hats == 0)
            {
                AppDialog.Show(this, "Enter non-negative whole-number counts and at least one physical control, or leave the counts unchecked and let the tour discover the inputs.", "Check the inventory counts", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ButtonCount = buttons;
            AxisCount = axes;
            HatCount = hats;
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private static bool TryCount(string text, out int count) =>
        int.TryParse(text, out count) && count is >= 0 and <= 256;
}

internal sealed record PhysicalInventory(bool CountsKnown, int Buttons, int Axes, int Hats, int HatPositions, string ProfileName, string InventoryMethod);

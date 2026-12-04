using System.Windows;
using System.Windows.Media;

namespace Kontrol.DeviceInspector;

public partial class AppDialogWindow : Wpf.Ui.Controls.FluentWindow
{
    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    public AppDialogWindow(string title, string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        InitializeComponent();
        Title = title;
        DialogTitleText.Text = title;
        DialogMessageText.Text = message;
        ConfigureIcon(image);
        ConfigureButtons(buttons);
    }

    private void ConfigureIcon(MessageBoxImage image)
    {
        (DialogGlyph.Text, DialogGlyph.Foreground) = image switch
        {
            MessageBoxImage.Error => ("×", new SolidColorBrush(Color.FromRgb(252, 165, 165))),
            MessageBoxImage.Warning => ("!", new SolidColorBrush(Color.FromRgb(253, 186, 116))),
            MessageBoxImage.Question => ("?", new SolidColorBrush(Color.FromRgb(165, 180, 252))),
            _ => ("i", new SolidColorBrush(Color.FromRgb(165, 180, 252)))
        };
    }

    private void ConfigureButtons(MessageBoxButton buttons)
    {
        switch (buttons)
        {
            case MessageBoxButton.OKCancel:
                AddButton("Cancel", MessageBoxResult.Cancel, isDefault: false);
                AddButton("OK", MessageBoxResult.OK, isDefault: true);
                break;
            case MessageBoxButton.YesNo:
                AddButton("No", MessageBoxResult.No, isDefault: false);
                AddButton("Yes", MessageBoxResult.Yes, isDefault: true);
                break;
            case MessageBoxButton.YesNoCancel:
                AddButton("Cancel", MessageBoxResult.Cancel, isDefault: false);
                AddButton("No", MessageBoxResult.No, isDefault: false);
                AddButton("Yes", MessageBoxResult.Yes, isDefault: true);
                break;
            default:
                AddButton("OK", MessageBoxResult.OK, isDefault: true);
                break;
        }
    }

    private void AddButton(string label, MessageBoxResult result, bool isDefault)
    {
        var button = new Wpf.Ui.Controls.Button
        {
            Content = label,
            MinWidth = 84,
            Margin = new Thickness(8, 0, 0, 0),
            IsDefault = isDefault,
            IsCancel = result == MessageBoxResult.Cancel
        };
        button.Click += (_, _) =>
        {
            Result = result;
            DialogResult = true;
        };
        DialogButtonsPanel.Children.Add(button);
    }
}

internal static class AppDialog
{
    public static MessageBoxResult Show(Window? owner, string message, string title, MessageBoxButton buttons, MessageBoxImage image)
    {
        var dialog = new AppDialogWindow(title, message, buttons, image);
        if (owner is not null)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.ShowDialog();
        return dialog.Result;
    }
}

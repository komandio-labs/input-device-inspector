using System.IO;
using System.Windows;

namespace Kontrol.DeviceInspector;

public partial class SaveArtifactDialog : Wpf.Ui.Controls.FluentWindow
{
    private readonly string _extension;

    public SaveArtifactDialog(string title, string extension, string suggestedFileName, string description, string reviewSummary)
    {
        InitializeComponent();
        _extension = extension.StartsWith('.') ? extension : "." + extension;
        Title = title;
        DialogHeading.Text = title.ToUpperInvariant();
        DialogDescription.Text = description;
        ReviewSummaryText.Text = reviewSummary;
        FileNameBox.Text = Path.GetFileNameWithoutExtension(suggestedFileName);
        FolderPathBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        ExtensionHintText.Text = $"File type: {_extension} · saved locally";
    }

    public string? SelectedPath { get; private set; }

    private void Documents_Click(object sender, RoutedEventArgs e) =>
        FolderPathBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    private void Desktop_Click(object sender, RoutedEventArgs e) =>
        FolderPathBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string folder = FolderPathBox.Text.Trim().Trim('"');
        string fileName = FileNameBox.Text.Trim();
        if (folder.Length == 0 || !Path.IsPathRooted(folder) || !Directory.Exists(folder))
        {
            ShowError("Enter an existing folder path, or choose Documents or Desktop.");
            return;
        }
        if (fileName.Length == 0 || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            ShowError("Enter a valid file name without folder separators.");
            return;
        }
        if (!fileName.EndsWith(_extension, StringComparison.OrdinalIgnoreCase)) fileName += _extension;
        string path = Path.GetFullPath(Path.Combine(folder, fileName));
        if (File.Exists(path) && ReplaceExistingCheckBox.IsChecked != true)
        {
            ReplaceExistingCheckBox.Visibility = Visibility.Visible;
            ShowError("A file with this name already exists. Check “Replace the existing file” to overwrite it.");
            return;
        }
        SelectedPath = path;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void ShowError(string message)
    {
        StatusText.Text = message;
        StatusText.Visibility = Visibility.Visible;
    }
}

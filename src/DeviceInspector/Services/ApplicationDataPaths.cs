using System.IO;

namespace Kontrol.DeviceInspector;

internal static class ApplicationDataPaths
{
    private static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static string RootDirectory => Path.Combine(LocalAppData, "DeviceInspector");

    public static string ProfilesDirectory => Path.Combine(RootDirectory, "profiles");

    public static string LogsDirectory => Path.Combine(RootDirectory, "logs");

    /// <summary>Moves the app's previous data directory out of Kontrol's app-data tree.</summary>
    public static string? MigrateLegacyData()
    {
        string[] legacyRoots =
        [
            Path.Combine(LocalAppData, "Kontrol", "device-inspector"),
            Path.Combine(LocalAppData, "Kontrol", "DeviceInspector")
        ];

        foreach (string legacyRoot in legacyRoots)
        {
            if (!Directory.Exists(legacyRoot)) continue;
            try
            {
                if (!Directory.Exists(RootDirectory))
                {
                    Directory.Move(legacyRoot, RootDirectory);
                    continue;
                }

                MergeDirectory(legacyRoot, RootDirectory);
                RemoveEmptyDirectories(legacyRoot);
                if (Directory.Exists(legacyRoot) && !Directory.EnumerateFileSystemEntries(legacyRoot).Any())
                    Directory.Delete(legacyRoot);
            }
            catch (Exception ex)
            {
                return $"Could not fully move legacy data from '{legacyRoot}': {ex.GetType().Name}: {ex.Message}";
            }
        }

        return null;
    }

    private static void MergeDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
        {
            string target = Path.Combine(destination, Path.GetFileName(file));
            if (File.Exists(target)) target = GetNonCollidingPath(destination, Path.GetFileName(file));
            File.Move(file, target);
        }

        foreach (string directory in Directory.EnumerateDirectories(source))
        {
            string target = Path.Combine(destination, Path.GetFileName(directory));
            if (Directory.Exists(target)) MergeDirectory(directory, target);
            else Directory.Move(directory, target);
        }
    }

    private static string GetNonCollidingPath(string directory, string fileName)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);
        string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
        string candidate = Path.Combine(directory, $"{stem}.migrated-{stamp}{extension}");
        int suffix = 1;
        while (File.Exists(candidate)) candidate = Path.Combine(directory, $"{stem}.migrated-{stamp}-{suffix++}{extension}");
        return candidate;
    }

    private static void RemoveEmptyDirectories(string directory)
    {
        foreach (string child in Directory.EnumerateDirectories(directory)) RemoveEmptyDirectories(child);
        if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
    }
}

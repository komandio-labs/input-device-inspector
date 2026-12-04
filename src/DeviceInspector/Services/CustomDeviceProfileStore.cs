using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Kontrol.DeviceInspector;

internal static class CustomDeviceProfileStore
{
    private static readonly string[] LegacyProfileDirectories =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kontrol", "DeviceInspector", "Profiles"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kontrol", "device-inspector", "Profiles")
    ];
    private static readonly string ProfileDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kontrol", "device-inspector", "profiles");
    private static readonly object MigrationLock = new();
    private static bool _legacyProfilesMigrated;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string PrepareProfileDirectory()
    {
        MigrateLegacyProfiles();
        Directory.CreateDirectory(ProfileDirectory);
        return ProfileDirectory;
    }

    public static async Task<CustomDeviceProfile?> FindAsync(DeviceEntry device)
    {
        if (device.MatchedCustomProfile is { } cachedProfile && Matches(cachedProfile, device)) return cachedProfile;
        MigrateLegacyProfiles();
        if (!Directory.Exists(ProfileDirectory)) return null;
        foreach (string path in Directory.EnumerateFiles(ProfileDirectory, "*.json"))
        {
            try
            {
                await using var stream = File.OpenRead(path);
                var profile = await JsonSerializer.DeserializeAsync<CustomDeviceProfile>(stream, JsonOptions);
                if (profile is not null && Matches(profile, device)) return profile;
            }
            catch { }
        }
        return null;
    }

    public static async Task ResolveProfilesAsync(IReadOnlyCollection<DeviceEntry> devices)
    {
        MigrateLegacyProfiles();
        if (devices.Count == 0 || !Directory.Exists(ProfileDirectory)) return;
        foreach (string path in Directory.EnumerateFiles(ProfileDirectory, "*.json"))
        {
            CustomDeviceProfile? profile;
            try
            {
                await using var stream = File.OpenRead(path);
                profile = await JsonSerializer.DeserializeAsync<CustomDeviceProfile>(stream, JsonOptions);
            }
            catch { continue; }

            if (profile is null) continue;
            foreach (DeviceEntry device in devices)
            {
                if (device.MatchedCustomProfile is null && Matches(profile, device))
                {
                    device.MatchedCustomProfile = profile;
                    device.CustomProfileName = profile.Name;
                }
            }
        }
    }

    private static bool Matches(CustomDeviceProfile profile, DeviceEntry device)
    {
        if (profile.SchemaVersion != "1" || profile.Controls.Count == 0) return false;
        if (!profile.Provider.Equals(device.Provider, StringComparison.OrdinalIgnoreCase)) return false;
        if (!Normalize(profile.MatchedDeviceName).Equals(Normalize(device.Name), StringComparison.OrdinalIgnoreCase)) return false;
        string vendorId = device.Provider == "DirectInput" ? device.DirectInputVendorId : device.HardwareVendorId;
        string productId = device.Provider == "DirectInput" ? device.DirectInputProductId : device.HardwareProductId;
        return IdentifiersMatch(profile.VendorId, vendorId) && IdentifiersMatch(profile.ProductId, productId);
    }

    public static async Task SaveAsync(CustomDeviceProfile profile)
    {
        MigrateLegacyProfiles();
        Directory.CreateDirectory(ProfileDirectory);
        string path = GetProfileFilePath(profile);
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, profile, JsonOptions);
    }

    private static void MigrateLegacyProfiles()
    {
        if (_legacyProfilesMigrated) return;
        lock (MigrationLock)
        {
            if (_legacyProfilesMigrated) return;
            if (LegacyProfileDirectories.Any(Directory.Exists))
            {
                Directory.CreateDirectory(ProfileDirectory);
                foreach (string legacyPath in LegacyProfileDirectories
                             .Where(Directory.Exists)
                             .SelectMany(directory => Directory.EnumerateFiles(directory, "*.json")))
                {
                    string destinationPath = Path.Combine(ProfileDirectory, Path.GetFileName(legacyPath));
                    if (!File.Exists(destinationPath)) File.Copy(legacyPath, destinationPath);
                }
            }
            NormalizeProfileFileNames();
            _legacyProfilesMigrated = true;
        }
    }

    private static void NormalizeProfileFileNames()
    {
        if (!Directory.Exists(ProfileDirectory)) return;
        foreach (string existingPath in Directory.EnumerateFiles(ProfileDirectory, "*.json"))
        {
            try
            {
                var profile = JsonSerializer.Deserialize<CustomDeviceProfile>(File.ReadAllText(existingPath), JsonOptions);
                if (profile is null || string.IsNullOrWhiteSpace(profile.Id) || string.IsNullOrWhiteSpace(profile.Name)) continue;
                string desiredPath = GetProfileFilePath(profile);
                if (!existingPath.Equals(desiredPath, StringComparison.OrdinalIgnoreCase) && !File.Exists(desiredPath))
                    File.Move(existingPath, desiredPath);
            }
            catch { }
        }
    }

    private static string GetProfileFilePath(CustomDeviceProfile profile)
    {
        string name = Regex.Replace(profile.Name.Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
        if (name.Length == 0) name = "profile";
        string safeId = Regex.Replace(profile.Id, "[^A-Za-z0-9_-]", "_").ToLowerInvariant();
        return Path.Combine(ProfileDirectory, $"{name}_{safeId}.json");
    }

    public static JoystickLayoutProfile ToLayout(CustomDeviceProfile profile)
    {
        var controls = profile.Controls.Select((control, index) => new JoystickLayoutControl
        {
            Id = $"custom_{index + 1}",
            Name = control.Name,
            Kind = control.Kind,
            ExpectedPositions = control.ExpectedPositions,
            X = control.X,
            Y = control.Y,
            Inputs = control.Input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select((input, inputIndex) => new JoystickLayoutInput($"custom_{index + 1}_{inputIndex + 1}", input)).ToList()
        }).ToList();
        return new JoystickLayoutProfile(profile.Id, profile.Name, profile.Brand, "Created locally from a guided input check", null,
            controls, "Local custom profile", controls.Count) { IsCustom = true, CustomProfile = profile };
    }

    private static bool IdentifiersMatch(string stored, string current) =>
        stored.Length == 0 || stored.Equals(current, StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string value) => Regex.Replace(value.Trim(), "\\s+", " ");
}

internal sealed class CustomDeviceProfile
{
    public string SchemaVersion { get; set; } = "1";
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Provider { get; set; } = "";
    public string VendorId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string MatchedDeviceName { get; set; } = "";
    public string ProductName { get; set; } = "";
    public bool PhysicalCountsKnown { get; set; }
    public string InventoryMethod { get; set; } = "unconfirmed";
    public bool CoverageComplete { get; set; }
    public int ExpectedButtons { get; set; }
    public int ExpectedAxes { get; set; }
    public int ExpectedHats { get; set; }
    public string CoverageSummary { get; set; } = "Physical coverage is unconfirmed.";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<CustomDeviceControl> Controls { get; set; } = [];
}

internal sealed class CustomDeviceControl
{
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "button";
    public string Input { get; set; } = "";
    public int ExpectedPositions { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
}

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Kontrol.DeviceInspector;

internal static class CustomDeviceProfileStore
{
    private static readonly string ProfileDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kontrol", "DeviceInspector", "Profiles");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static async Task<CustomDeviceProfile?> FindAsync(DeviceEntry device)
    {
        if (!Directory.Exists(ProfileDirectory)) return null;
        string vendorId = device.Provider == "DirectInput" ? device.DirectInputVendorId : device.HardwareVendorId;
        string productId = device.Provider == "DirectInput" ? device.DirectInputProductId : device.HardwareProductId;
        foreach (string path in Directory.EnumerateFiles(ProfileDirectory, "*.json"))
        {
            try
            {
                await using var stream = File.OpenRead(path);
                var profile = await JsonSerializer.DeserializeAsync<CustomDeviceProfile>(stream, JsonOptions);
                if (profile is null || profile.SchemaVersion != "1" || profile.Controls.Count == 0) continue;
                if (!profile.Provider.Equals(device.Provider, StringComparison.OrdinalIgnoreCase)) continue;
                if (!Normalize(profile.MatchedDeviceName).Equals(Normalize(device.Name), StringComparison.OrdinalIgnoreCase)) continue;
                if (!IdentifiersMatch(profile.VendorId, vendorId) || !IdentifiersMatch(profile.ProductId, productId)) continue;
                return profile;
            }
            catch { }
        }
        return null;
    }

    public static async Task SaveAsync(CustomDeviceProfile profile)
    {
        Directory.CreateDirectory(ProfileDirectory);
        string safeId = Regex.Replace(profile.Id, "[^A-Za-z0-9_-]", "_");
        string path = Path.Combine(ProfileDirectory, safeId + ".json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, profile, JsonOptions);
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

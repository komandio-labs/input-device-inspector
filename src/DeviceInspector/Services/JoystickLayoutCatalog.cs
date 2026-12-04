using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Kontrol.DeviceInspector;

internal static class JoystickLayoutCatalog
{
    private const string CatalogResourcePrefix = "DeviceInspector.Assets.DeviceCatalog/";

    public static async Task<JoystickLayoutResult> FindAsync(DeviceEntry device)
    {
        var customProfile = await CustomDeviceProfileStore.FindAsync(device);
        if (customProfile is not null)
            return new(CustomDeviceProfileStore.ToLayout(customProfile), "Local custom profile");
        if (device.Provider != "DirectInput")
            return new(null, "No bundled or local profile matches this Windows controller yet.");

        var (indexText, indexStatus) = await LoadIndexAsync();
        if (indexText is null) return new(null, indexStatus);

        List<CatalogDevice> devices = ParseIndex(indexText);
        var candidates = devices
            .SelectMany(profile => profile.Matches
                .Where(match => Matches(match, device))
                .Select(match => new { Profile = profile, Match = match, Score = Score(match, device) }))
            .OrderByDescending(candidate => candidate.Score)
            .ToList();
        if (candidates.Count == 0) return new(null, $"No Joystick Gobloon model profile matched VID {device.DirectInputVendorId}, PID {device.DirectInputProductId}, and the reported name.");
        var best = candidates[0];
        if (candidates.Count > 1 && candidates[1].Score == best.Score && candidates[1].Profile.Id != best.Profile.Id)
            return new(null, "More than one joystick profile matched; showing the generic live inventory to avoid choosing the wrong model.");

        var deviceFile = best.Profile.Files.FirstOrDefault(file => file.Path.Equals("device.gob", StringComparison.OrdinalIgnoreCase));
        if (deviceFile is null) return new(null, "The matching catalog record has no layout profile file.");
        string? deviceText = await LoadCatalogFileAsync(best.Profile.Path, deviceFile);
        if (deviceText is null) return new(null, "The matching profile could not be loaded; showing the generic live inventory.");

        var controlFile = best.Profile.Files.FirstOrDefault(file => file.Path.Equals("inputs.gob", StringComparison.OrdinalIgnoreCase));
        string? inputsText = controlFile is null ? null : await LoadCatalogFileAsync(best.Profile.Path, controlFile);
        var imageFile = best.Profile.Files.FirstOrDefault(file => file.Path.StartsWith("views/", StringComparison.OrdinalIgnoreCase) &&
            (file.Path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || file.Path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)));
        string? imagePath = imageFile is null ? null : await LoadCatalogFileAsync(best.Profile.Path, imageFile, asFilePath: true);
        var profile = ParseProfile(deviceText, inputsText, best.Profile, imagePath, indexStatus);
        if (profile.Controls.Count == 0) return new(null, "The catalog profile has no physical layout callouts.");
        return new(profile, indexStatus);
    }

    private static async Task<(string? Text, string Status)> LoadIndexAsync()
    {
        try
        {
            string? index = await ReadCatalogTextAsync(CatalogResourcePrefix + "index.gob");
            if (index is null) throw new FileNotFoundException("The bundled catalog index is missing.");
            return (index, "Bundled Joystick Gobloon catalog (offline snapshot)");
        }
        catch (Exception ex)
        {
            return (null, $"Bundled joystick catalog unavailable ({ex.GetType().Name}); live device inventory is still available");
        }
    }

    private static async Task<string?> LoadCatalogFileAsync(string profilePath, CatalogFile file, bool asFilePath = false)
    {
        if (!IsSafeRelativePath(profilePath) || !IsSafeRelativePath(file.Path)) return null;
        try
        {
            string resourceName = GetCatalogResourceName(profilePath, file.Path);
            using Stream? stream = typeof(JoystickLayoutCatalog).Assembly.GetManifestResourceStream(resourceName);
            if (stream is null || stream.Length == 0 || stream.Length > 8_000_000) return null;
            byte[] data = new byte[(int)stream.Length];
            await stream.ReadExactlyAsync(data);
            if (!Verify(data, file.Sha256)) return null;
            return asFilePath ? resourceName : Encoding.UTF8.GetString(data);
        }
        catch { return null; }
    }

    private static string GetCatalogResourceName(string profilePath, string filePath) =>
        CatalogResourcePrefix + profilePath.Replace('/', '\\') + "\\" + filePath.Replace('/', '\\');

    private static async Task<string?> ReadCatalogTextAsync(string resourceName)
    {
        using Stream? stream = typeof(JoystickLayoutCatalog).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null || stream.Length == 0 || stream.Length > 8_000_000) return null;
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: false);
        return await reader.ReadToEndAsync();
    }

    private static bool Verify(byte[] data, string expectedSha) =>
        expectedSha.Length == 64 && Convert.ToHexString(SHA256.HashData(data)).Equals(expectedSha, StringComparison.OrdinalIgnoreCase);

    private static List<CatalogDevice> ParseIndex(string text)
    {
        var devices = new List<CatalogDevice>();
        CatalogDevice? device = null;
        CatalogMatch? match = null;
        CatalogFile? file = null;
        foreach (string raw in text.Split('\n'))
        {
            string line = StripComment(raw).Trim();
            if (line.Length == 0) continue;
            if (line == "[[device]]")
            {
                device = new CatalogDevice(); devices.Add(device); match = null; file = null; continue;
            }
            if (device is null) continue;
            if (line == "[[device.match]]")
            {
                match = new CatalogMatch(); device.Matches.Add(match); file = null; continue;
            }
            if (line == "[[device.file]]")
            {
                file = new CatalogFile(); device.Files.Add(file); match = null; continue;
            }
            int split = line.IndexOf('=');
            if (split <= 0) continue;
            string key = line[..split].Trim();
            string value = line[(split + 1)..].Trim();
            if (file is not null) { if (key == "path") file.Path = ReadString(value); else if (key == "sha256") file.Sha256 = ReadString(value); continue; }
            if (match is not null)
            {
                if (key == "vid") match.VendorId = ParseId(value);
                else if (key == "pid") match.ProductId = ParseId(value);
                else if (key == "name") match.Name = ReadString(value);
                continue;
            }
            if (key == "id") device.Id = ReadString(value);
            else if (key == "name") device.Name = ReadString(value);
            else if (key == "brand") device.Brand = ReadString(value);
            else if (key == "path") device.Path = ReadString(value);
        }
        return devices.Where(item => item.Id.Length > 0 && item.Path.Length > 0).ToList();
    }

    private static bool Matches(CatalogMatch match, DeviceEntry device)
    {
        if (!match.VendorId.Equals(device.DirectInputVendorId, StringComparison.OrdinalIgnoreCase)) return false;
        if (match.ProductId.Length > 0 && !match.ProductId.Equals(device.DirectInputProductId, StringComparison.OrdinalIgnoreCase)) return false;
        if (match.Name.Length == 0) return true;
        string haystack = $"{device.Name} {device.ProductName}";
        return haystack.Contains(match.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static int Score(CatalogMatch match, DeviceEntry device) =>
        1 + (match.ProductId.Length > 0 ? 4 : 0) + (match.Name.Length > 0 ? 3 : 0) +
        (match.Name.Length > 0 && $"{device.Name} {device.ProductName}".Contains(match.Name, StringComparison.OrdinalIgnoreCase) ? 1 : 0);

    private static string ParseId(string value)
    {
        value = value.Trim();
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ushort.TryParse(value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) ? hex.ToString("X4") : "";
        return ushort.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number.ToString("X4") : "";
    }

    private static JoystickLayoutProfile ParseProfile(string text, string? inputsText, CatalogDevice catalog, string? imagePath, string status)
    {
        var controls = new List<JoystickLayoutControl>();
        JoystickLayoutControl? control = null;
        string credit = "";
        string viewImage = "";
        foreach (string raw in text.Split('\n'))
        {
            string line = StripComment(raw).Trim();
            if (line.Length == 0) continue;
            if (line == "[[control]]") { control = new JoystickLayoutControl(); controls.Add(control); continue; }
            if (line == "[[view]]") { control = null; continue; }
            int split = line.IndexOf('='); if (split <= 0) continue;
            string key = line[..split].Trim(), value = line[(split + 1)..].Trim();
            if (control is null)
            {
                if (key == "credit") credit = ReadString(value);
                if (key == "image") viewImage = ReadString(value);
                continue;
            }
            if (key == "id") control.Id = ReadString(value);
            else if (key == "name") control.Name = ReadString(value);
            else if (key == "kind") control.Kind = ReadString(value);
            else if (key == "parts") control.Parts = Regex.Matches(value, "\\\"([^\\\"]+)\\\"").Select(match => match.Groups[1].Value).ToList();
            else if (key == "at")
            {
                var nums = Regex.Matches(value, @"-?\d+").Select(m => int.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
                if (nums.Length >= 2) { control.X = nums[0]; control.Y = nums[1]; }
            }
        }

        Dictionary<string, string> bindings = ParseInputMap(inputsText ?? "");
        foreach (var item in controls)
        {
            item.Inputs = bindings.Where(binding => binding.Key.Equals(item.Id, StringComparison.OrdinalIgnoreCase) ||
                    binding.Key.StartsWith(item.Id + ".", StringComparison.OrdinalIgnoreCase))
                .Select(binding => new JoystickLayoutInput(binding.Key, binding.Value)).ToList();
        }
        return new JoystickLayoutProfile(catalog.Id, catalog.Name, catalog.Brand, credit, imagePath, controls, status,
            controls.Count(item => item.Inputs.Count > 0));
    }

    private static Dictionary<string, string> ParseInputMap(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string section = "";
        foreach (string raw in text.Split('\n'))
        {
            string line = StripComment(raw).Trim(); if (line.Length == 0) continue;
            if (line.StartsWith('[') && line.EndsWith(']')) { section = line[1..^1].Trim(); continue; }
            int split = line.IndexOf('='); if (split <= 0) continue;
            string key = line[..split].Trim(), value = ReadString(line[(split + 1)..].Trim());
            result[section.Length == 0 ? key : $"{section}.{key}"] = value;
        }
        return result;
    }

    private static string ReadString(string value)
    {
        if (value.Length < 2 || value[0] != '"' || value[^1] != '"') return value;
        return Regex.Unescape(value[1..^1]);
    }

    private static string StripComment(string line)
    {
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == '"' && (i == 0 || line[i - 1] != '\\')) quoted = !quoted;
            else if (line[i] == '#' && !quoted) return line[..i];
        }
        return line;
    }

    private static bool IsSafeRelativePath(string path) => path.Length > 0 && !Path.IsPathRooted(path) &&
        path.Split('/', '\\').All(segment => segment.Length > 0 && segment != "." && segment != ".." && !segment.Contains(':'));
    private static string SafeSegment(string value) => Regex.Replace(value, "[^A-Za-z0-9._-]", "_");

    private sealed class CatalogDevice
    {
        public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Brand { get; set; } = ""; public string Path { get; set; } = "";
        public List<CatalogMatch> Matches { get; } = []; public List<CatalogFile> Files { get; } = [];
    }
    private sealed class CatalogMatch { public string VendorId { get; set; } = ""; public string ProductId { get; set; } = ""; public string Name { get; set; } = ""; }
    private sealed class CatalogFile { public string Path { get; set; } = ""; public string Sha256 { get; set; } = ""; }
}

internal sealed record JoystickLayoutResult(JoystickLayoutProfile? Profile, string Status);
internal sealed record JoystickLayoutProfile(string Id, string Name, string Brand, string Credit, string? ImagePath,
    List<JoystickLayoutControl> Controls, string CatalogStatus, int MappedControlCount)
{
    public bool IsCustom { get; init; }
    public CustomDeviceProfile? CustomProfile { get; init; }
}
internal sealed class JoystickLayoutControl
{
    public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Kind { get; set; } = "";
    public int X { get; set; } public int Y { get; set; } public int ExpectedPositions { get; set; } public List<string> Parts { get; set; } = []; public List<JoystickLayoutInput> Inputs { get; set; } = [];
}
internal sealed record JoystickLayoutInput(string Key, string Value);

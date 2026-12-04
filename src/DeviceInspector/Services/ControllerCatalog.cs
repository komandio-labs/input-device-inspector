using System.Globalization;
using System.IO;

namespace Kontrol.DeviceInspector;

internal static class ControllerCatalog
{
    private const string CatalogResourceName = "DeviceInspector.Assets.ReferenceData/gamecontrollerdb.txt";

    public static async Task<ControllerCatalogSnapshot> LoadAsync()
    {
        try
        {
            using Stream? stream = typeof(ControllerCatalog).Assembly.GetManifestResourceStream(CatalogResourceName);
            if (stream is null) throw new FileNotFoundException("The bundled SDL reference data is missing.");
            using var reader = new StreamReader(stream);
            string contents = await reader.ReadToEndAsync();
            return new ControllerCatalogSnapshot(Parse(contents), null, "Bundled SDL community database (offline snapshot)");
        }
        catch (Exception ex)
        {
            return new ControllerCatalogSnapshot([], null, $"Bundled SDL database unavailable ({ex.GetType().Name}); showing live device data only");
        }
    }

    private static List<ControllerCatalogMapping> Parse(string contents)
    {
        var mappings = new List<ControllerCatalogMapping>();
        foreach (string rawLine in contents.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            string[] parts = line.Split(',');
            if (parts.Length < 3 || parts[0].Length != 32) continue;
            string vendor = ParseLittleEndianId(parts[0].AsSpan(8, 4));
            string product = ParseLittleEndianId(parts[0].AsSpan(12, 4));
            if (vendor.Length == 0 || product.Length == 0) continue;
            var bindings = new List<string>();
            foreach (string part in parts.Skip(2))
            {
                int separator = part.IndexOf(':');
                if (separator <= 0) continue;
                string key = part[..separator];
                if (key is "platform" or "hint" or "crc" or "sdk") continue;
                string value = part[(separator + 1)..];
                if (IsStandardInputName(key)) bindings.Add($"{FormatInputName(key)} → {FormatRawInput(value)}");
            }
            mappings.Add(new ControllerCatalogMapping(vendor, product, parts[1], bindings));
        }
        return mappings;
    }

    private static string ParseLittleEndianId(ReadOnlySpan<char> value)
    {
        if (value.Length != 4 || !ushort.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort parsed)) return "";
        ushort swapped = (ushort)((parsed >> 8) | (parsed << 8));
        return swapped.ToString("X4", CultureInfo.InvariantCulture);
    }

    private static bool IsStandardInputName(string name) => name is "a" or "b" or "x" or "y" or "back" or "start" or "guide" or
        "leftshoulder" or "rightshoulder" or "leftstick" or "rightstick" or "leftx" or "lefty" or "rightx" or "righty" or
        "lefttrigger" or "righttrigger" or "dpup" or "dpdown" or "dpleft" or "dpright";

    private static string FormatInputName(string name) => name switch
    {
        "a" => "A", "b" => "B", "x" => "X", "y" => "Y", "back" => "Back", "start" => "Start", "guide" => "Guide",
        "leftshoulder" => "Left shoulder", "rightshoulder" => "Right shoulder", "leftstick" => "Left stick click", "rightstick" => "Right stick click",
        "leftx" => "Left stick X", "lefty" => "Left stick Y", "rightx" => "Right stick X", "righty" => "Right stick Y",
        "lefttrigger" => "Left trigger", "righttrigger" => "Right trigger", "dpup" => "D-pad up", "dpdown" => "D-pad down",
        "dpleft" => "D-pad left", "dpright" => "D-pad right", _ => name
    };

    private static string FormatRawInput(string value)
    {
        if (value.StartsWith('b') && int.TryParse(value.AsSpan(1), out int button)) return $"button slot {button + 1}";
        if (value.StartsWith('a') && int.TryParse(value.AsSpan(1), out int axis)) return $"axis {axis + 1}";
        if (value.StartsWith("h", StringComparison.OrdinalIgnoreCase)) return $"hat {value[1..]}";
        return value;
    }
}

internal sealed record ControllerCatalogMapping(string VendorId, string ProductId, string Name, List<string> Bindings);
internal sealed record ControllerCatalogSnapshot(List<ControllerCatalogMapping> Mappings, DateTime? UpdatedUtc, string Status);

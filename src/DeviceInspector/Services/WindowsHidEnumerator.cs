using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Kontrol.DeviceInspector;

internal static class WindowsHidEnumerator
{
    private const uint DigcfPresent = 0x00000002;
    private const uint DigcfDeviceInterface = 0x00000010;
    private const uint GenericRead = 0x80000000;
    private const uint ShareRead = 0x00000001;
    private const uint ShareWrite = 0x00000002;
    private const uint OpenExisting = 3;
    private const int ErrorNoMoreItems = 259;
    private const int ErrorInsufficientBuffer = 122;
    private static readonly Guid HidInterfaceGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");

    public static List<HidReportInfo> Enumerate(List<string> errors, IReadOnlySet<string>? controllerHardwareIds = null, Action<int>? reportProgress = null)
    {
        var reports = new List<HidReportInfo>();
        if (controllerHardwareIds is { Count: 0 }) return reports;
        Guid hidGuid = HidInterfaceGuid;
        IntPtr deviceInfoSet = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
        if (deviceInfoSet == new IntPtr(-1))
        {
            errors.Add($"Windows HID interface enumeration could not start: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
            return reports;
        }

        try
        {
            for (uint index = 0; ; index++)
            {
                if (index % 50 == 0) reportProgress?.Invoke(checked((int)index + 1));
                var interfaceData = new SpDeviceInterfaceData { Size = Marshal.SizeOf<SpDeviceInterfaceData>() };
                if (!SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref hidGuid, index, ref interfaceData))
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error != ErrorNoMoreItems) errors.Add($"Windows HID interface {index} could not be enumerated: {new Win32Exception(error).Message}");
                    break;
                }

                try
                {
                    string path = GetInterfacePath(deviceInfoSet, ref interfaceData);
                    if (string.IsNullOrWhiteSpace(path)) continue;
                    if (controllerHardwareIds is not null && !IsControllerInterface(path, controllerHardwareIds)) continue;
                    var report = ReadInterface(path);
                    if (report is not null) reports.Add(report);
                }
                catch (Exception ex)
                {
                    errors.Add($"Windows HID interface {index} could not be inspected: {ex.GetType().Name}: {ex.Message}");
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return reports.OrderBy(report => report.VendorId).ThenBy(report => report.ProductId).ThenBy(report => report.UsagePage).ThenBy(report => report.Usage).ToList();
    }

    private static bool IsControllerInterface(string path, IReadOnlySet<string> controllerHardwareIds)
    {
        string normalized = path.Replace('/', '\\');
        string vendorId = ExtractHardwareIdPart(normalized, "VID_");
        string productId = ExtractHardwareIdPart(normalized, "PID_");
        return vendorId.Length > 0 && productId.Length > 0 && controllerHardwareIds.Contains($"{vendorId}:{productId}");
    }

    private static string ExtractHardwareIdPart(string value, string prefix)
    {
        int index = value.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        return index >= 0 && value.Length >= index + 8 ? value.Substring(index + 4, 4).ToUpperInvariant() : string.Empty;
    }

    private static string GetInterfacePath(IntPtr deviceInfoSet, ref SpDeviceInterfaceData interfaceData)
    {
        _ = SetupDiGetDeviceInterfaceDetail(deviceInfoSet, ref interfaceData, IntPtr.Zero, 0, out uint requiredSize, IntPtr.Zero);
        int error = Marshal.GetLastWin32Error();
        if (requiredSize < 6 || error != ErrorInsufficientBuffer)
            throw new Win32Exception(error, "Could not determine HID interface path size.");

        IntPtr detailBuffer = Marshal.AllocHGlobal(checked((int)requiredSize));
        try
        {
            Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);
            if (!SetupDiGetDeviceInterfaceDetail(deviceInfoSet, ref interfaceData, detailBuffer, requiredSize, out _, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read HID interface path.");
            return Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, 4)) ?? string.Empty;
        }
        finally
        {
            Marshal.FreeHGlobal(detailBuffer);
        }
    }

    private static HidReportInfo? ReadInterface(string path)
    {
        using SafeFileHandle handle = CreateFile(path, GenericRead, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            throw new InvalidOperationException($"Could not open the HID interface for read-only metadata (Win32 error {error}: {new Win32Exception(error).Message}).");
        }

        var attributes = new HidAttributes { Size = Marshal.SizeOf<HidAttributes>() };
        if (!HidD_GetAttributes(handle, ref attributes))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "HID attributes were unavailable.");

        if (!HidD_GetPreparsedData(handle, out IntPtr preparsedData))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "HID preparsed descriptor data was unavailable.");

        try
        {
            int status = HidP_GetCaps(preparsedData, out HidpCaps caps);
            if (unchecked((uint)status) != 0x00110000)
                throw new InvalidOperationException($"HidP_GetCaps returned NTSTATUS 0x{unchecked((uint)status):X8}.");

            return new HidReportInfo
            {
                VendorId = attributes.VendorId.ToString("X4"),
                ProductId = attributes.ProductId.ToString("X4"),
                VersionNumber = attributes.VersionNumber.ToString("X4"),
                UsagePage = caps.UsagePage,
                Usage = caps.Usage,
                InputReportByteLength = caps.InputReportByteLength,
                OutputReportByteLength = caps.OutputReportByteLength,
                FeatureReportByteLength = caps.FeatureReportByteLength,
                LinkCollectionCount = caps.NumberLinkCollectionNodes,
                InputButtonCapabilityCount = caps.NumberInputButtonCaps,
                InputValueCapabilityCount = caps.NumberInputValueCaps,
                InputDataIndexCount = caps.NumberInputDataIndices,
                OutputButtonCapabilityCount = caps.NumberOutputButtonCaps,
                OutputValueCapabilityCount = caps.NumberOutputValueCaps,
                FeatureButtonCapabilityCount = caps.NumberFeatureButtonCaps,
                FeatureValueCapabilityCount = caps.NumberFeatureValueCaps,
                InterfacePath = RedactPath(path),
                MetadataStatus = "HID descriptor capabilities read successfully"
            };
        }
        finally
        {
            HidD_FreePreparsedData(preparsedData);
        }
    }

    private static string RedactPath(string path)
    {
        string normalized = path.Replace('/', '\\');
        int devicePrefixEnd = normalized.IndexOf('#');
        if (devicePrefixEnd < 0) return "<interface-path-redacted>";
        int instanceStart = normalized.IndexOf('#', devicePrefixEnd + 1);
        if (instanceStart < 0) return normalized;
        return normalized[..instanceStart] + "#<instance-redacted>";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpDeviceInterfaceData
    {
        public int Size;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HidAttributes
    {
        public int Size;
        public ushort VendorId;
        public ushort ProductId;
        public ushort VersionNumber;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct HidpCaps
    {
        public ushort Usage;
        public ushort UsagePage;
        public ushort InputReportByteLength;
        public ushort OutputReportByteLength;
        public ushort FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps;
        public ushort NumberInputValueCaps;
        public ushort NumberInputDataIndices;
        public ushort NumberOutputButtonCaps;
        public ushort NumberOutputValueCaps;
        public ushort NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps;
        public ushort NumberFeatureValueCaps;
        public ushort NumberFeatureDataIndices;
    }

    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiEnumDeviceInterfaces", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData, IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

    [DllImport("setupapi.dll", EntryPoint = "SetupDiDestroyDeviceInfoList", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW", SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("hid.dll", EntryPoint = "HidD_GetAttributes", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HidD_GetAttributes(SafeFileHandle handle, ref HidAttributes attributes);

    [DllImport("hid.dll", EntryPoint = "HidD_GetPreparsedData", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle handle, out IntPtr preparsedData);

    [DllImport("hid.dll", EntryPoint = "HidD_FreePreparsedData", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

    [DllImport("hid.dll", EntryPoint = "HidP_GetCaps")]
    private static extern int HidP_GetCaps(IntPtr preparsedData, out HidpCaps capabilities);
}

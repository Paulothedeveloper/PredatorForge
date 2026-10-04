using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PredatorForge;

/// <summary>
/// Enumera coleções HID e dumpa os CAPS (estrutura do report) — base do reverse do RGB
/// do teclado (device I2C <c>PIXA3807 COL04</c>, "vendor-defined", onde mora o backlight).
/// Windows HID API (parsed caps) revela report IDs + tamanhos + usage sem precisar de USBPcap.
/// </summary>
public static class HidProbe
{
    // ---- enumeração + dump ----
    public static string DumpAll(string? filter = null)
    {
        var sb = new System.Text.StringBuilder();
        HidD_GetHidGuid(out Guid hidGuid);
        IntPtr devInfo = SetupDiGetClassDevs(ref hidGuid, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (devInfo == INVALID_HANDLE) return "SetupDiGetClassDevs falhou";

        try
        {
            var ifaceData = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(devInfo, IntPtr.Zero, ref hidGuid, i, ref ifaceData); i++)
            {
                string path = GetDevicePath(devInfo, ref ifaceData);
                if (string.IsNullOrEmpty(path)) continue;
                if (filter != null && !path.ToLowerInvariant().Contains(filter.ToLowerInvariant())) continue;
                sb.AppendLine(DumpOne(path));
            }
        }
        finally { SetupDiDestroyDeviceInfoList(devInfo); }
        return sb.ToString();
    }

    public static string DumpOne(string path)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"=== {path}");
        using SafeFileHandle h = CreateFile(path, GENERIC_READ | GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h.IsInvalid)
        {
            // tenta só leitura (alguns negam write sem admin)
            using SafeFileHandle hr = CreateFile(path, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (hr.IsInvalid) { sb.AppendLine($"  CreateFile falhou (erro {Marshal.GetLastWin32Error()})"); return sb.ToString(); }
            return sb.Append(DumpHandle(hr)).ToString();
        }
        return sb.Append(DumpHandle(h)).ToString();
    }

    private static string DumpHandle(SafeFileHandle h)
    {
        var sb = new System.Text.StringBuilder();
        if (HidD_GetAttributes(h, out HIDD_ATTRIBUTES at))
            sb.AppendLine($"  VID=0x{at.VendorID:X4} PID=0x{at.ProductID:X4} ver=0x{at.VersionNumber:X4}");
        var prod = new char[128];
        if (HidD_GetProductString(h, prod, 256)) sb.AppendLine($"  produto: {new string(prod).TrimEnd('\0')}");

        if (!HidD_GetPreparsedData(h, out IntPtr pp) || pp == IntPtr.Zero) { sb.AppendLine("  sem preparsed data"); return sb.ToString(); }
        try
        {
            if (HidP_GetCaps(pp, out HIDP_CAPS caps) != HIDP_STATUS_SUCCESS) { sb.AppendLine("  HidP_GetCaps falhou"); return sb.ToString(); }
            sb.AppendLine($"  UsagePage=0x{caps.UsagePage:X4} Usage=0x{caps.Usage:X2}  reports: in={caps.InputReportByteLength} out={caps.OutputReportByteLength} feat={caps.FeatureReportByteLength}");
            sb.AppendLine($"  valueCaps: in={caps.NumberInputValueCaps} out={caps.NumberOutputValueCaps} feat={caps.NumberFeatureValueCaps}");

            DumpValueCaps(sb, pp, HIDP_REPORT_TYPE.Feature, caps.NumberFeatureValueCaps, "FEATURE");
            DumpValueCaps(sb, pp, HIDP_REPORT_TYPE.Output, caps.NumberOutputValueCaps, "OUTPUT");
        }
        finally { HidD_FreePreparsedData(pp); }
        return sb.ToString();
    }

    private static void DumpValueCaps(System.Text.StringBuilder sb, IntPtr pp, HIDP_REPORT_TYPE type, ushort count, string tag)
    {
        if (count == 0) return;
        var arr = new HIDP_VALUE_CAPS[count];
        ushort n = count;
        if (HidP_GetValueCaps(type, arr, ref n, pp) != HIDP_STATUS_SUCCESS) return;
        for (int i = 0; i < n; i++)
        {
            var v = arr[i];
            sb.AppendLine($"    [{tag}] reportId=0x{v.ReportID:X2} usagePage=0x{v.UsagePage:X4} usage=0x{v.U.NotRange.Usage:X4} bitSize={v.BitSize} reportCount={v.ReportCount}");
        }
    }

    // ---- escrita (teste de cor) ----
    /// <summary>Tenta SetFeature com um buffer (byte0 = reportId). Retorna erro win32 (0=OK).</summary>
    public static int SetFeature(string path, byte[] buffer)
    {
        using SafeFileHandle h = CreateFile(path, GENERIC_READ | GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h.IsInvalid) return Marshal.GetLastWin32Error();
        return HidD_SetFeature(h, buffer, (uint)buffer.Length) ? 0 : Marshal.GetLastWin32Error();
    }

    public static (bool ok, int err, int len) Write(string path, byte[] buffer)
    {
        using SafeFileHandle h = CreateFile(path, GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
        if (h.IsInvalid) return (false, Marshal.GetLastWin32Error(), 0);
        bool ok = WriteFile(h, buffer, (uint)buffer.Length, out uint written, IntPtr.Zero);
        return (ok, ok ? 0 : Marshal.GetLastWin32Error(), (int)written);
    }

    public static string? FindPath(string filter)
    {
        HidD_GetHidGuid(out Guid g);
        IntPtr di = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (di == INVALID_HANDLE) return null;
        try
        {
            var d = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(di, IntPtr.Zero, ref g, i, ref d); i++)
            {
                string p = GetDevicePath(di, ref d);
                if (p.ToLowerInvariant().Contains(filter.ToLowerInvariant())) return p;
            }
        }
        finally { SetupDiDestroyDeviceInfoList(di); }
        return null;
    }

    private static string GetDevicePath(IntPtr devInfo, ref SP_DEVICE_INTERFACE_DATA iface)
    {
        SetupDiGetDeviceInterfaceDetail(devInfo, ref iface, IntPtr.Zero, 0, out uint size, IntPtr.Zero);
        IntPtr detail = Marshal.AllocHGlobal((int)size);
        try
        {
            Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6); // cbSize
            if (!SetupDiGetDeviceInterfaceDetail(devInfo, ref iface, detail, size, out _, IntPtr.Zero)) return "";
            return Marshal.PtrToStringAuto(detail + 4) ?? "";
        }
        finally { Marshal.FreeHGlobal(detail); }
    }

    // ================= P/Invoke =================
    private const int DIGCF_PRESENT = 0x02, DIGCF_DEVICEINTERFACE = 0x10;
    private const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
    private const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;
    private const int HIDP_STATUS_SUCCESS = 0x00110000;
    private static readonly IntPtr INVALID_HANDLE = new(-1);

    private enum HIDP_REPORT_TYPE { Input = 0, Output = 1, Feature = 2 }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID, ProductID, VersionNumber; }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_CAPS
    {
        public ushort Usage, UsagePage;
        public ushort InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes;
        public ushort NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices;
        public ushort NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices;
        public ushort NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIDP_VALUE_CAPS
    {
        public ushort UsagePage; public byte ReportID; [MarshalAs(UnmanagedType.U1)] public bool IsAlias;
        public ushort BitField; public ushort LinkCollection; public ushort LinkUsage, LinkUsagePage;
        [MarshalAs(UnmanagedType.U1)] public bool IsRange, IsStringRange, IsDesignatorRange, IsAbsolute, HasNull;
        public byte Reserved;
        public ushort BitSize, ReportCount;
        public ushort Reserved2a, Reserved2b, Reserved2c, Reserved2d, Reserved2e;
        public int LogicalMin, LogicalMax, PhysicalMin, PhysicalMax;
        public Range U;
        [StructLayout(LayoutKind.Explicit)]
        public struct Range
        {
            [FieldOffset(0)] public RangeS RangeV;
            [FieldOffset(0)] public NotRangeS NotRange;
        }
        [StructLayout(LayoutKind.Sequential)] public struct RangeS { public ushort UsageMin, UsageMax, StringMin, StringMax, DesignatorMin, DesignatorMax, DataIndexMin, DataIndexMax; }
        [StructLayout(LayoutKind.Sequential)] public struct NotRangeS { public ushort Usage, Reserved1, StringIndex, Reserved2, DesignatorIndex, Reserved3, DataIndex, Reserved4; }
    }

    [DllImport("hid.dll")] private static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_GetAttributes(SafeFileHandle h, out HIDD_ATTRIBUTES a);
    [DllImport("hid.dll")] private static extern bool HidD_GetProductString(SafeFileHandle h, char[] buf, int len);
    [DllImport("hid.dll")] private static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr pp);
    [DllImport("hid.dll")] private static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll")] private static extern int HidP_GetCaps(IntPtr pp, out HIDP_CAPS caps);
    [DllImport("hid.dll")] private static extern int HidP_GetValueCaps(HIDP_REPORT_TYPE t, [Out] HIDP_VALUE_CAPS[] caps, ref ushort len, IntPtr pp);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, uint len);

    [DllImport("setupapi.dll", CharSet = CharSet.Auto)] private static extern IntPtr SetupDiGetClassDevs(ref Guid g, string? enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true)] private static extern bool SetupDiEnumDeviceInterfaces(IntPtr di, IntPtr devInfo, ref Guid g, uint idx, ref SP_DEVICE_INTERFACE_DATA d);
    [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr di, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detail, uint size, out uint reqSize, IntPtr devInfoData);
    [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr di);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(SafeFileHandle h, byte[] buf, uint len, out uint written, IntPtr ov);
}

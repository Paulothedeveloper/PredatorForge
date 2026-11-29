using System.Runtime.InteropServices;

namespace PredatorForge;

/// <summary>
/// Safe Win32 display refresh-rate reader/switcher (G-Helper / Legion Toolkit style).
/// Uses EnumDisplaySettings + ChangeDisplaySettingsEx without touching any firmware or GPU MUX.
/// </summary>
public static class DisplayHz
{
    private const int EnumCurrentSettings = -1;
    private const int DmDisplayFrequency = 0x00400000;
    private const int CdsUpdateregistry = 0x00000001;
    private const int DispChangeSuccessful = 0;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DevMode devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string? deviceName, ref DevMode devMode, IntPtr hwnd, int flags, IntPtr lParam);

    public static int GetCurrentHz()
    {
        try
        {
            var dm = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
            return EnumDisplaySettings(null, EnumCurrentSettings, ref dm) ? dm.dmDisplayFrequency : 0;
        }
        catch { return 0; }
    }

    public static int[] GetSupportedHzForCurrentResolution()
    {
        var list = new HashSet<int>();
        try
        {
            var cur = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(null, EnumCurrentSettings, ref cur)) return Array.Empty<int>();
            int w = cur.dmPelsWidth, h = cur.dmPelsHeight;
            var dm = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
            for (int i = 0; EnumDisplaySettings(null, i, ref dm); i++)
            {
                if (dm.dmPelsWidth == w && dm.dmPelsHeight == h && dm.dmDisplayFrequency >= 48)
                    list.Add(dm.dmDisplayFrequency);
            }
        }
        catch { }
        return list.OrderBy(x => x).ToArray();
    }

    public static bool SetHz(int targetHz)
    {
        if (targetHz < 48 || targetHz > 540) return false;
        try
        {
            var dm = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(null, EnumCurrentSettings, ref dm)) return false;
            if (dm.dmDisplayFrequency == targetHz) return true;
            dm.dmDisplayFrequency = targetHz;
            dm.dmFields = DmDisplayFrequency;
            return ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, CdsUpdateregistry, IntPtr.Zero) == DispChangeSuccessful;
        }
        catch { return false; }
    }

    public static (int minHz, int maxHz) GetMinMaxHz()
    {
        var all = GetSupportedHzForCurrentResolution();
        if (all.Length == 0) return (60, GetCurrentHz());
        return (all[0], all[^1]);
    }
}

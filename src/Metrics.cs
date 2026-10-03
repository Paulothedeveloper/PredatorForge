using System.Runtime.InteropServices;

namespace PredatorForge;

/// <summary>Cheap system metrics without a kernel driver: CPU load + battery %.</summary>
public static class Metrics
{
    private static (ulong idle, ulong kern, ulong usr)? _prev;

    /// <summary>Whole-CPU load % via GetSystemTimes delta (stateful; call ~1/s).</summary>
    public static int CpuLoad()
    {
        if (!GetSystemTimes(out var i, out var k, out var u)) return 0;
        ulong idle = U(i), kern = U(k), usr = U(u);
        int r = 0;
        if (_prev is { } p)
        {
            ulong sys = (kern - p.kern) + (usr - p.usr); // kernel time includes idle
            ulong id = idle - p.idle;
            if (sys > 0) r = (int)((sys - id) * 100 / sys);
        }
        _prev = (idle, kern, usr);
        return Math.Clamp(r, 0, 100);
    }

    /// <summary>Battery charge %, or -1 if no battery / unknown.</summary>
    public static int Battery()
    {
        if (GetSystemPowerStatus(out var s) && s.BatteryLifePercent != 255)
            return s.BatteryLifePercent;
        return -1;
    }

    private static ulong U(FILETIME ft) => ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public int dwLowDateTime; public int dwHighDateTime; }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS sps);
}

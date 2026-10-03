using System.Management;

namespace PredatorForge;

/// <summary>
/// Acer battery health via the separate BatteryControl WMI class (root\wmi) —
/// kernel methods 20/21. uFunctionMask: 1 = health limiter (cap charge ~80%),
/// 2 = calibration. uFunctionStatus: 0 off / 1 on. Requires admin.
/// </summary>
public sealed class BatteryHealth : IDisposable
{
    public const byte FUNC_HEALTH = 1;
    public const byte FUNC_CALIBRATION = 2;

    private ManagementObject? _inst;
    public bool Available => _inst != null;

    public BatteryHealth()
    {
        var scope = new ManagementScope(@"\\.\root\wmi");
        scope.Connect();
        using var s = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM BatteryControl"));
        foreach (ManagementObject mo in s.Get()) { _inst = mo; break; }
    }

    public void SetLimiter(bool on) => Set(FUNC_HEALTH, (byte)(on ? 1 : 0));
    public void SetCalibration(bool on) => Set(FUNC_CALIBRATION, (byte)(on ? 1 : 0));

    private void Set(byte mask, byte status)
    {
        var inst = _inst ?? throw new InvalidOperationException("BatteryControl indisponível");
        using var p = inst.GetMethodParameters("SetBatteryHealthControl");
        p["uBatteryNo"] = (byte)1;
        p["uFunctionMask"] = mask;
        p["uFunctionStatus"] = status;
        p["uReservedIn"] = new byte[2];
        using var o = inst.InvokeMethod("SetBatteryHealthControl", p, null);
        ushort ret = Convert.ToUInt16(o["uReturn"]);
        if (ret != 0) throw new InvalidOperationException($"battery set falhou (ret={ret})");
    }

    /// <summary>Current limiter state, or null if unknown/unreadable.</summary>
    public bool? GetLimiter()
    {
        if (_inst == null) return null;
        try
        {
            using var p = _inst.GetMethodParameters("GetBatteryHealthControlStatus");
            p["uBatteryNo"] = (byte)1;
            p["uFunctionQuery"] = FUNC_HEALTH;
            p["uReserved"] = new byte[2];
            using var o = _inst.InvokeMethod("GetBatteryHealthControlStatus", p, null);
            if (o["uFunctionStatus"] is byte[] st && st.Length > 0) return st[0] != 0;
        }
        catch { }
        return null;
    }

    public void Dispose() { _inst?.Dispose(); _inst = null; }
}

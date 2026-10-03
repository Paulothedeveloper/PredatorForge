using System.Management;

namespace PredatorForge;

/// <summary>
/// Wrapper for the Acer "AcerGamingFunction" ACPI-WMI interface (root\wmi,
/// GUID 7A4DDFE7-5B5D-40B4-8595-4408E0CC7F56). These are INSTANCE methods —
/// static class calls fail with "Invalid method parameter(s)".
///
/// Encoding confirmed live on PHN16-72 (Helios Neo 16):
///  - misc settings pack  controlCode | (value &lt;&lt; 8)  into gmInput
///  - fan behavior packs   fanBitmap | (cpuMode &lt;&lt; 16) | (gpuMode &lt;&lt; 22)
///  - fan speed packs      fanId | (percent &lt;&lt; 8)
///  - output byte 0 = status (0 = OK)
///
/// Requires administrator. ponytail: raw read/write kept; model-specific profile
/// labels verified against live values, upgrade the enum if a model differs.
/// </summary>
public sealed class AcerWmi : IDisposable
{
    public const string GamingGuid = "7A4DDFE7-5B5D-40B4-8595-4408E0CC7F56";

    // Fan bitmap (low 16 bits of fan-behavior input)
    public const uint FAN_CPU = 0x1;
    public const uint FAN_GPU = 0x8;
    public const uint FAN_BOTH = FAN_CPU | FAN_GPU; // 0x9

    public enum FanMode { Auto = 1, Turbo = 2, Custom = 3 }

    // Thermal profile via SetGamingMiscSetting control 0x0B
    public const uint MISC_PROFILE = 0x0B;
    public enum Profile { Silent = 0, Balanced = 1, Performance = 2, Turbo = 3, Eco = 4 }

    private ManagementObject? _inst;

    public AcerWmi()
    {
        var scope = new ManagementScope(@"\\.\root\wmi");
        scope.Connect();
        using var searcher = new ManagementObjectSearcher(
            scope, new ObjectQuery("SELECT * FROM AcerGamingFunction"));
        foreach (ManagementObject mo in searcher.Get()) { _inst = mo; break; }
        if (_inst == null)
            throw new InvalidOperationException(
                "AcerGamingFunction WMI instance not found (need admin + Acer firmware).");
    }

    private ulong Invoke(string method, ulong input)
    {
        var inst = _inst ?? throw new ObjectDisposedException(nameof(AcerWmi));
        using var inParams = inst.GetMethodParameters(method);
        // gmInput is UInt32 on Get*, UInt64 on Set* — assign the declared type.
        if (inParams.Properties["gmInput"].Type == CimType.UInt64)
            inParams["gmInput"] = input;
        else
            inParams["gmInput"] = (uint)input;
        using var outParams = inst.InvokeMethod(method, inParams, null);
        return Convert.ToUInt64(outParams["gmOutput"]);
    }

    private static void CheckStatus(ulong output, string op)
    {
        uint status = (uint)(output & 0xFF);
        if (status != 0)
            throw new InvalidOperationException($"{op} failed, status=0x{status:X}");
    }

    // ---------------- READ ----------------

    public ulong GetFanBehaviorRaw(uint fanBitmap) => Invoke("GetGamingFanBehavior", fanBitmap);

    /// <summary>Current fan modes. Output bits 8-9 = CPU mode, bits 14-15 = GPU mode.</summary>
    public (FanMode cpu, FanMode gpu) GetFanBehavior()
    {
        ulong o = GetFanBehaviorRaw(FAN_BOTH);
        return ((FanMode)((o >> 8) & 0x3), (FanMode)((o >> 14) & 0x3));
    }

    /// <summary>Current thermal profile (misc 0x0B, value in output byte 1).</summary>
    public Profile GetProfile() => (Profile)((Invoke("GetGamingMiscSetting", MISC_PROFILE) >> 8) & 0xFF);

    public ulong GetSysInfoRaw(uint selector) => Invoke("GetGamingSysInfo", selector);

    /// <summary>Raw method access for discovery/debug. Returns gmOutput.</summary>
    public ulong CallRaw(string method, ulong input) => Invoke(method, input);

    // SysInfo command for primary fan RPM (confirmed: ~4200, moves under load).
    public const uint SYS_FAN1_RPM = 0x0201;

    /// <summary>Primary fan RPM via GetGamingSysInfo (16-bit value in bits 8-23).</summary>
    public int GetFanRpm(uint sysCmd = SYS_FAN1_RPM)
        => (int)((Invoke("GetGamingSysInfo", sysCmd) >> 8) & 0xFFFF);

    /// <summary>Generic misc-setting read (value in output byte 1). 0xFF/255 = unused slot.</summary>
    public uint GetMisc(uint ctrl) => (uint)((Invoke("GetGamingMiscSetting", ctrl) >> 8) & 0xFF);

    /// <summary>Generic misc-setting write: input = ctrl | (value &lt;&lt; 8).</summary>
    public void SetMisc(uint ctrl, uint value)
        => CheckStatus(Invoke("SetGamingMiscSetting", ctrl | ((ulong)value << 8)), $"SetMisc(0x{ctrl:X2})");

    // ---------------- WRITE (always behind SafetyGuard in the app) ----------------

    public void SetProfile(Profile p)
    {
        ulong input = MISC_PROFILE | ((ulong)(uint)p << 8);
        CheckStatus(Invoke("SetGamingMiscSetting", input), "SetProfile");
    }

    /// <summary>fanBitmap | cpuMode&lt;&lt;16 | gpuMode&lt;&lt;22 (e.g. both-auto = 0x410009).</summary>
    public void SetFanBehavior(FanMode cpu, FanMode gpu)
    {
        ulong input = FAN_BOTH
            | ((ulong)((uint)cpu & 0x3) << 16)
            | ((ulong)((uint)gpu & 0x3) << 22);
        CheckStatus(Invoke("SetGamingFanBehavior", input), "SetFanBehavior");
    }

    /// <summary>fanId (CPU=1, GPU=4) | percent&lt;&lt;8. Firmware snaps to ~10% bands.</summary>
    public void SetFanSpeed(uint fanId, int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        ulong input = (fanId & 0xFF) | ((ulong)(uint)percent << 8);
        CheckStatus(Invoke("SetGamingFanSpeed", input), "SetFanSpeed");
    }

    public void Dispose()
    {
        _inst?.Dispose();
        _inst = null;
    }
}

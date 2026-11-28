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

    // Fan IDs for SetGamingFanSpeed differ from the behavior bitmap: CPU=1, GPU=4.
    public const uint FANID_CPU = 0x01;
    public const uint FANID_GPU = 0x04;

    public enum FanMode { Auto = 1, Turbo = 2, Custom = 3 }

    // Thermal profile via SetGamingMiscSetting control 0x0B (active) / 0x0A (supported mask).
    // Values per acer-wmi kernel (Predator V4): Quiet=0 Balanced=1 Performance=4 Turbo=5 Eco=6.
    public const uint MISC_PROFILE = 0x0B;
    public const uint MISC_SUPPORTED_PROFILES = 0x0A;
    public enum Profile { Quiet = 0, Balanced = 1, Performance = 4, Turbo = 5, Eco = 6 }

    // GetGamingSysInfo sensor reading: command = (sensorId << 8) | GET_SENSOR_READING.
    public const uint SYS_GET_SENSOR_READING = 0x01;
    public enum Sensor : uint { CpuTemp = 0x01, CpuFan = 0x02, ExtTemp2 = 0x03, GpuFan = 0x06, GpuTemp = 0x0A }

    private ManagementObject? _inst;
    private readonly object _gate = new();   // poll, guard and brain timers all call in from pool threads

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
        lock (_gate) return InvokeLocked(method, input);
    }

    private ulong InvokeLocked(string method, ulong input)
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

    /// <summary>Read an EC sensor (temp in C, fan in RPM) — bits 8-23 of the output.</summary>
    public int ReadSensor(Sensor s)
        => (int)((Invoke("GetGamingSysInfo", ((uint)s << 8) | SYS_GET_SENSOR_READING) >> 8) & 0xFFFF);

    public int CpuTempC => ReadSensor(Sensor.CpuTemp);
    public int GpuTempC => ReadSensor(Sensor.GpuTemp);
    public int CpuFanRpm => ReadSensor(Sensor.CpuFan);
    public int GpuFanRpm => ReadSensor(Sensor.GpuFan);

    /// <summary>Profiles this machine actually exposes (bitmask from misc 0x0A).</summary>
    public List<Profile> SupportedProfiles()
    {
        uint mask = GetMisc(MISC_SUPPORTED_PROFILES);
        var list = new List<Profile>();
        foreach (Profile p in Enum.GetValues<Profile>())
            if ((mask & (1u << (int)p)) != 0) list.Add(p);
        return list;
    }

    // ---- RGB keyboard (SetGamingKBBacklight, 16-byte buffer) ----
    // Layout (from acer-wmi): [mode, speed, brightness, 0, direction, R, G, B, 3, 1, 0...]
    // mode: 0=static 1=breath 2=neon 3=wave 4=shifting 5=zoom; speed 0-9; brightness 0-100; dir 1/2.
    public enum KbMode { Static = 0, Breath = 1, Neon = 2, Wave = 3, Shifting = 4, Zoom = 5 }

    public uint SetKbBacklight(byte[] buf16)
    {
        lock (_gate) return SetKbBacklightLocked(buf16);
    }

    private uint SetKbBacklightLocked(byte[] buf16)
    {
        var inst = _inst ?? throw new ObjectDisposedException(nameof(AcerWmi));
        using var p = inst.GetMethodParameters("SetGamingKBBacklight");
        p["gmInput"] = buf16;
        using var o = inst.InvokeMethod("SetGamingKBBacklight", p, null);
        return Convert.ToUInt32(o["gmOutput"]);
    }

    /// <summary>Set the whole keyboard to a static color.</summary>
    public void SetKeyboardColor(byte r, byte g, byte b, byte brightness = 100)
        => SetKbBacklight(new byte[] { (byte)KbMode.Static, 0, brightness, 0, 1, r, g, b, 3, 1, 0, 0, 0, 0, 0, 0 });

    /// <summary>Set an animated effect (mode/speed/direction + base color).</summary>
    public void SetKeyboardEffect(KbMode mode, byte speed, byte direction, byte r, byte g, byte b, byte brightness = 100)
        => SetKbBacklight(new byte[] { (byte)mode, speed, brightness, 0, direction, r, g, b, 3, 1, 0, 0, 0, 0, 0, 0 });

    // ---- 4-zone keyboard (protocol from RaptorSense's Nitro AN515-57 notes, GPL-3.0-or-later) ----
    public const int KbZones = 4;   // masks 1, 2, 4, 8 from the left

    /// <summary>
    /// Stored colour of one zone: mask | R&lt;&lt;8 | G&lt;&lt;16 | B&lt;&lt;24.
    /// PROVEN on PHN16-72 (2026-11-21): write then GetGamingRgbKb read the same bytes back.
    /// While a built-in effect runs the colour is stored but not shown; see <see cref="ShowStaticZones"/>.
    /// </summary>
    public void SetZoneColor(int zone, byte r, byte g, byte b)
    {
        ulong mask = 1UL << Math.Clamp(zone, 0, KbZones - 1);
        CheckStatus(Invoke("SetGamingRgbKb", mask | ((ulong)r << 8) | ((ulong)g << 16) | ((ulong)b << 24)), "SetZoneColor");
    }

    public (byte r, byte g, byte b) GetZoneColor(int zone)
    {
        ulong o = Invoke("GetGamingRgbKb", 1UL << Math.Clamp(zone, 0, KbZones - 1));
        return ((byte)(o >> 8), (byte)(o >> 16), (byte)(o >> 24));
    }

    /// <summary>
    /// Switches the keyboard from a built-in effect to the stored zone colours.
    /// PROVEN on PHN16-72 (2026-11-21, owner watched: four zones showed their colours). Sequence as on the Nitro:
    /// sys-info read, LED trigger (bit 3 = update, bits 40-43 = zones), then a static backlight buffer.
    /// This firmware declares SetGamingLED as a byte array, so the Nitro's u64 is sent as its 8 LE bytes.
    /// </summary>
    public void ShowStaticZones(byte brightness = 100)
    {
        Invoke("GetGamingSysInfo", 0);
        SetBytes("SetGamingLED", new byte[] { 0x08, 0, 0, 0, 0, 0x0F, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
        SetKbBacklight(new byte[] { 0, 0, Math.Min(brightness, (byte)100), 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 });
    }

    /// <summary>
    /// Fast per-frame commit for software-streamed 4-zone animations: pulses SetGamingLED (update bit 3 + zones 0x0F)
    /// and writes the static backlight buffer so the EC immediately latches the newly written zone RGBs.
    /// </summary>
    public bool CommitStaticZones(byte brightness = 100)
    {
        SetBytes("SetGamingLED", new byte[] { 0x08, 0, 0, 0, 0, 0x0F, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
        uint status = SetKbBacklight(new byte[] { 0, 0, Math.Min(brightness, (byte)100), 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 });
        return status == 0;
    }

    /// <summary>
    /// Built-in keyboard effect, same enable sequence as the static zones.
    /// Buffer: [mode, speed 1-9, brightness, 8 for wave else 0, direction 1|2, R, G, B, 0, 1].
    /// Modes: 1 breath, 2 neon, 3 wave, 4 shifting, 5 zoom. Not yet confirmed by eye on PHN16-72.
    /// </summary>
    public uint ShowKeyboardEffect(KbMode mode, byte speed, byte direction, byte r, byte g, byte b, byte brightness = 100)
    {
        Invoke("GetGamingSysInfo", 0);
        SetBytes("SetGamingLED", new byte[] { 0x08, 0, 0, 0, 0, 0x0F, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
        return SetKbBacklight(new byte[] { (byte)mode, Math.Clamp(speed, (byte)1, (byte)9), Math.Min(brightness, (byte)100),
            (byte)(mode == KbMode.Wave ? 8 : 0), (byte)(direction == 2 ? 2 : 1), r, g, b, 0, 1, 0, 0, 0, 0, 0, 0 });
    }

    public byte[] GetKbBacklightRaw(uint slot)
    {
        lock (_gate)
        {
            var inst = _inst ?? throw new ObjectDisposedException(nameof(AcerWmi));
            using var p = inst.GetMethodParameters("GetGamingKBBacklight");
            p["gmInput"] = slot;
            using var o = inst.InvokeMethod("GetGamingKBBacklight", p, null);
            return (byte[])o["gmOutput"];
        }
    }

    private uint SetBytes(string method, byte[] buf)
    {
        lock (_gate)
        {
            var inst = _inst ?? throw new ObjectDisposedException(nameof(AcerWmi));
            using var p = inst.GetMethodParameters(method);
            p["gmInput"] = buf;
            using var o = inst.InvokeMethod(method, p, null);
            return Convert.ToUInt32(o["gmOutput"]);
        }
    }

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
        lock (_gate) { _inst?.Dispose(); _inst = null; }
    }
}

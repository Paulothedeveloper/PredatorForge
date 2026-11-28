using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PredatorForge;

/// <summary>Live temps/RPM via LibreHardwareMonitor (EC/driver). Requires admin.</summary>
public sealed class Sensors : IDisposable
{
    private readonly Computer _c;
    private readonly object _lhmGate = new();
    private long _lastSlowUpdateTick;
    private const long SlowIntervalMs = 6000;

    public Sensors()
    {
        _c = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMotherboardEnabled = true,
            IsControllerEnabled = true,
            IsMemoryEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
            IsBatteryEnabled = true,
            IsPsuEnabled = true,
        };
        _c.Open();
    }

    /// <summary>True when LibreHardwareMonitor reported at least one direct CPU temperature sensor (read-only diagnostic).</summary>
    public bool HasLhmCpuTemp { get; private set; }

    public Reading Read()
    {
        float? cpu = null, gpu = null;
        var fans = new List<float>();
        lock (_lhmGate)
        {
            foreach (var hw in _c.Hardware) Walk(hw, ref cpu, ref gpu, fans);
        }
        HasLhmCpuTemp = cpu.HasValue;
        // LHM can't read Intel CPU temp here (ring0 driver blocked by the Win11
        // vulnerable-driver blocklist). Fall back to the ACPI thermal zone — no driver.
        cpu ??= ReadThermalZoneC();
        return new Reading(cpu, gpu, fans);
    }

    /// <summary>CPU/system temp from ACPI (MSAcpi_ThermalZoneTemperature), deci-Kelvin.</summary>
    public static float? ReadThermalZoneC()
    {
        try
        {
            var scope = new System.Management.ManagementScope(@"\\.\root\wmi");
            using var s = new System.Management.ManagementObjectSearcher(
                scope, new System.Management.ObjectQuery("SELECT * FROM MSAcpi_ThermalZoneTemperature"));
            foreach (System.Management.ManagementObject tz in s.Get())
            {
                double dk = Convert.ToDouble(tz["CurrentTemperature"]);
                return (float)(dk / 10.0 - 273.15);
            }
        }
        catch { }
        return null;
    }

    private static void Walk(IHardware hw, ref float? cpu, ref float? gpu, List<float> fans)
    {
        hw.Update();
        foreach (var s in hw.Sensors)
        {
            if (s.Value is not float v) continue;
            if (s.SensorType == SensorType.Temperature)
            {
                if (hw.HardwareType == HardwareType.Cpu &&
                    (cpu == null || s.Name.Contains("Package", StringComparison.OrdinalIgnoreCase)))
                    cpu = v;
                if ((hw.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel) &&
                    (gpu == null || s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase)))
                    gpu = v;
            }
            else if (s.SensorType == SensorType.Fan && v > 0)
            {
                fans.Add(v);
            }
        }
        foreach (var sub in hw.SubHardware) Walk(sub, ref cpu, ref gpu, fans);
    }

    /// <summary>GPU detail from LHM (NVAPI, no driver): load %, core clock MHz, hotspot/mem temp, and read-only throttle/limit reasons if active.</summary>
    public GpuInfo ReadGpu()
    {
        int load = 0, clock = 0, hot = 0, mem = 0;
        var limits = new List<string>();
        lock (_lhmGate)
        {
            foreach (var hw in _c.Hardware)
            {
                if (hw.HardwareType is not (HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel))
                    continue;
                hw.Update();
                foreach (var s in hw.Sensors)
                {
                    if (s.Value is not float v) continue;
                    switch (s.SensorType)
                    {
                        case SensorType.Load when s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase): load = (int)v; break;
                        case SensorType.Clock when s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase): clock = (int)v; break;
                        case SensorType.Temperature when s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase): hot = (int)v; break;
                        case SensorType.Temperature when s.Name.Contains("Memory", StringComparison.OrdinalIgnoreCase): mem = (int)v; break;
                        case SensorType.Factor when v >= 1f &&
                            (s.Name.Contains("Throttle", StringComparison.OrdinalIgnoreCase) || s.Name.Contains("Limit", StringComparison.OrdinalIgnoreCase)):
                            limits.Add(s.Name);
                            break;
                    }
                }
            }
        }
        return new GpuInfo(load, clock, hot, mem, limits.Count > 0 ? string.Join(", ", limits) : "");
    }

    /// <summary>Diagnostic: list every hardware + its temp/fan sensors (names + values).</summary>
    public string Dump()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var hw in _c.Hardware) DumpHw(hw, sb, "");
        return sb.ToString();
    }

    private static void DumpHw(IHardware hw, System.Text.StringBuilder sb, string ind)
    {
        hw.Update();
        sb.AppendLine($"{ind}{hw.HardwareType} :: {hw.Name}");
        foreach (var s in hw.Sensors)
            if (s.SensorType is SensorType.Temperature or SensorType.Fan or SensorType.Control)
                sb.AppendLine($"{ind}  [{s.SensorType}] {s.Name} = {s.Value}");
        foreach (var sub in hw.SubHardware) DumpHw(sub, sb, ind + "  ");
    }

    /// <summary>Full sensor tree (HWMonitor-style): fast sensors update every call; slow I/O (Storage/EC/Battery/Network) cached for 6s.</summary>
    public List<SensorGroup> ReadAllGroups()
    {
        var groups = new List<SensorGroup>();
        bool cpuTempFound = false;
        long nowTick = Environment.TickCount64;
        bool updateSlow = _lastSlowUpdateTick == 0 || (nowTick - _lastSlowUpdateTick) >= SlowIntervalMs;
        if (updateSlow) _lastSlowUpdateTick = nowTick;

        lock (_lhmGate)
        {
            foreach (var hw in _c.Hardware)
            {
                bool isFast = hw.HardwareType is HardwareType.Cpu or HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel or HardwareType.Memory or HardwareType.Cooler;
                if (isFast || updateSlow)
                {
                    try { hw.Update(); } catch { }
                    foreach (var sub in hw.SubHardware) { try { sub.Update(); } catch { } }
                }
                if (hw.HardwareType == HardwareType.Cpu &&
                    hw.Sensors.Any(s => s.SensorType == SensorType.Temperature && s.Value.HasValue))
                    cpuTempFound = true;
                var rows = new List<SensorRow>();
                Collect(hw, rows);
                foreach (var sub in hw.SubHardware) Collect(sub, rows);
                if (rows.Count > 0)
                    groups.Add(new SensorGroup(hw.Name, Pretty(hw.HardwareType), rows));
            }
        }
        HasLhmCpuTemp = cpuTempFound;
        return groups;
    }

    /// <summary>Clears recorded Min/Max across every hardware sensor (HWMonitor-style Reset Min/Max).</summary>
    public void ResetMinMax()
    {
        lock (_lhmGate)
        {
            foreach (var hw in _c.Hardware) ResetHw(hw);
        }
    }

    private static void ResetHw(IHardware hw)
    {
        foreach (var s in hw.Sensors) { try { s.ResetMin(); s.ResetMax(); } catch { } }
        foreach (var sub in hw.SubHardware) ResetHw(sub);
    }

    private static void Collect(IHardware hw, List<SensorRow> rows)
    {
        foreach (var s in hw.Sensors.OrderBy(s => s.SensorType).ThenBy(s => s.Name))
            if (s.Value is float v)
                rows.Add(new SensorRow(
                    s.Name, Fmt(s.SensorType, v),
                    s.Min is float mn ? Fmt(s.SensorType, mn) : "--",
                    s.Max is float mx ? Fmt(s.SensorType, mx) : "--",
                    s.SensorType == SensorType.Temperature ? v : null));
    }

    private static string Pretty(HardwareType t) => t switch
    {
        HardwareType.Cpu => "CPU",
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => "GPU",
        HardwareType.Memory => "Memória",
        HardwareType.Motherboard => "Placa-mãe",
        HardwareType.Storage => "Armazenamento",
        HardwareType.Network => "Rede",
        HardwareType.Battery => "Bateria",
        HardwareType.Cooler => "Ventoinha",
        _ => t.ToString(),
    };

    private static string Fmt(SensorType t, float v) => t switch
    {
        SensorType.Temperature => $"{v:0.0} °C",
        SensorType.Clock => $"{v:0} MHz",
        SensorType.Load => $"{v:0} %",
        SensorType.Fan => $"{v:0} RPM",
        SensorType.Voltage => $"{v:0.000} V",
        SensorType.Power => $"{v:0.0} W",
        SensorType.Data => $"{v:0.0} GB",
        SensorType.SmallData => $"{v:0} MB",
        SensorType.Throughput => $"{v / 1024f / 1024f:0.0} MB/s",
        SensorType.Control => $"{v:0} %",
        SensorType.Current => $"{v:0.000} A",
        SensorType.Level => $"{v:0} %",
        SensorType.Frequency => $"{v:0} Hz",
        _ => $"{v:0.##}",
    };

    public void Dispose() => _c.Close();
}

public record Reading(float? CpuTemp, float? GpuTemp, List<float> FanRpm);
public record GpuInfo(int Load, int ClockMHz, int Hotspot, int MemTemp, string ThrottleReason = "");
public record SensorRow(string Name, string Value, string Min = "", string Max = "", float? TempC = null);
public record SensorGroup(string Name, string Type, List<SensorRow> Rows);

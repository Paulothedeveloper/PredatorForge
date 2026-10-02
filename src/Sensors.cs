using LibreHardwareMonitor.Hardware;

namespace PredatorForge;

/// <summary>Live temps/RPM via LibreHardwareMonitor (EC/driver). Requires admin.</summary>
public sealed class Sensors : IDisposable
{
    private readonly Computer _c;

    public Sensors()
    {
        _c = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMotherboardEnabled = true,
            IsControllerEnabled = true,
        };
        _c.Open();
    }

    public Reading Read()
    {
        float? cpu = null, gpu = null;
        var fans = new List<float>();
        foreach (var hw in _c.Hardware) Walk(hw, ref cpu, ref gpu, fans);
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

    public void Dispose() => _c.Close();
}

public record Reading(float? CpuTemp, float? GpuTemp, List<float> FanRpm);

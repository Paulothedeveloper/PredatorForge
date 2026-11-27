using System.Linq;
using System.Management;

namespace PredatorForge;

/// <summary>CPU-Z-style static hardware info via WMI. Read once (não muda em runtime).</summary>
public static class SystemInfo
{
    public static List<SensorGroup> Read()
    {
        var groups = new List<SensorGroup>();
        groups.Add(new SensorGroup("Processador", "CPU", Cpu()));
        groups.Add(new SensorGroup(Loc.T("info.memoria"), Loc.T("info.memoria"), Memory()));
        groups.Add(new SensorGroup(Loc.T("info.placa_mae_bios"), Loc.T("info.placa_mae"), Board()));
        groups.Add(new SensorGroup(Loc.T("info.placa_de_video"), "GPU", Gpu()));
        groups.Add(new SensorGroup("Sistema", "Sistema", Os()));
        return groups;
    }

    private static List<ManagementObject> Q(string wql)
    {
        try { using var s = new ManagementObjectSearcher(wql); return s.Get().Cast<ManagementObject>().ToList(); }
        catch { return new List<ManagementObject>(); }
    }
    private static string S(ManagementObject o, string p) { try { return o[p]?.ToString()?.Trim() ?? "—"; } catch { return "—"; } }
    private static long L(ManagementObject o, string p) { try { return Convert.ToInt64(o[p]); } catch { return 0; } }

    private static List<SensorRow> Cpu()
    {
        var r = new List<SensorRow>();
        foreach (var c in Q("SELECT * FROM Win32_Processor"))
        {
            r.Add(new SensorRow("Modelo", S(c, "Name")));
            r.Add(new SensorRow(Loc.T("info.cores_threads"), $"{S(c, "NumberOfCores")} / {S(c, "NumberOfLogicalProcessors")}"));
            r.Add(new SensorRow(Loc.T("info.base_clock"), $"{S(c, "MaxClockSpeed")} MHz"));
            long l2 = L(c, "L2CacheSize"), l3 = L(c, "L3CacheSize");
            if (l2 > 0) r.Add(new SensorRow(Loc.T("info.cache_l2"), $"{l2 / 1024.0:0.#} MB"));
            if (l3 > 0) r.Add(new SensorRow(Loc.T("info.cache_l3"), $"{l3 / 1024.0:0.#} MB"));
            r.Add(new SensorRow("Soquete", S(c, "SocketDesignation")));
        }
        return r;
    }

    private static List<SensorRow> Memory()
    {
        var r = new List<SensorRow>();
        long total = 0; int i = 0;
        foreach (var m in Q("SELECT * FROM Win32_PhysicalMemory"))
        {
            long cap = L(m, "Capacity"); total += cap;
            string speed = S(m, "Speed");
            string part = S(m, "Manufacturer");
            r.Add(new SensorRow($"Pente {++i}", $"{cap / 1073741824.0:0.#} GB · {speed} MT/s · {part}"));
        }
        if (total > 0) r.Insert(0, new SensorRow("Total", $"{total / 1073741824.0:0.#} GB"));
        return r;
    }

    private static List<SensorRow> Board()
    {
        var r = new List<SensorRow>();
        foreach (var b in Q("SELECT * FROM Win32_BaseBoard"))
            r.Add(new SensorRow("Placa", $"{S(b, "Manufacturer")} {S(b, "Product")}"));
        foreach (var bi in Q("SELECT * FROM Win32_BIOS"))
        {
            r.Add(new SensorRow("BIOS", S(bi, "SMBIOSBIOSVersion")));
            r.Add(new SensorRow(Loc.T("info.fabricante_bios"), S(bi, "Manufacturer")));
        }
        return r;
    }

    private static List<SensorRow> Gpu()
    {
        var r = new List<SensorRow>();
        foreach (var g in Q("SELECT * FROM Win32_VideoController"))
        {
            string name = S(g, "Name");
            if (name == "—") continue;
            long vram = L(g, "AdapterRAM");
            string v = vram > 0 ? $"{vram / 1073741824.0:0.#} GB" : "—";
            r.Add(new SensorRow(name, $"{v} · driver {S(g, "DriverVersion")}"));
        }
        return r;
    }

    private static List<SensorRow> Os()
    {
        var r = new List<SensorRow>();
        foreach (var o in Q("SELECT * FROM Win32_OperatingSystem"))
            r.Add(new SensorRow("SO", $"{S(o, "Caption")} ({S(o, "Version")})"));
        r.Add(new SensorRow(Loc.T("info.machine"), Environment.MachineName));
        return r;
    }
}

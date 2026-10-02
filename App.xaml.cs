using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace PredatorForge;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--probe"))
        {
            Probe();
            Shutdown();
            return;
        }
        base.OnStartup(e);
        new MainWindow().Show();
    }

    /// <summary>
    /// Headless self-check: read live state, then do the SAFEST possible write
    /// (fans -> firmware Auto) to prove the write path end to end. Zero thermal risk.
    /// Output goes to %TEMP%\predatorforge-probe.txt.
    /// </summary>
    private static void Probe()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PredatorForge probe {DateTime.Now:o}");

        try
        {
            using var wmi = new AcerWmi();
            var (cpuMode, gpuMode) = wmi.GetFanBehavior();
            sb.AppendLine($"FanBehavior READ: CPU={cpuMode} GPU={gpuMode}");
            sb.AppendLine($"Profile READ: {wmi.GetProfile()}");
            for (uint s = 0; s < 3; s++)
                sb.AppendLine($"SysInfo[{s}] = 0x{wmi.GetSysInfoRaw(s):X16}");

            wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
            sb.AppendLine("WRITE test (fans -> Auto): OK (status 0)");

            sb.AppendLine("-- SysInfo sweep (curated cmd codes; hunting temp/RPM) --");
            uint[] cmds = {
                0x00,0x01,0x02,0x03,0x04,0x05,0x0A,0x0B,0x0C,0x10,0x14,0x20,0x40,0x80,
                0x0100,0x0200,0x0300,0x0400,0x0500,0x0A00,0x0B00,0x1000,
                0x0001,0x0002,0x0101,0x0201 };
            foreach (uint c in cmds)
            {
                try
                {
                    ulong o = wmi.GetSysInfoRaw(c);
                    if ((o & 0xFF) == 0 && o != 0)
                        sb.AppendLine($"  cmd=0x{c:X4} -> 0x{o:X16}  (b1={(o>>8)&0xFF} b2={(o>>16)&0xFF} w1={(o>>8)&0xFFFF} w2={(o>>24)&0xFFFF})");
                }
                catch { }
            }

            sb.AppendLine("-- ACPI thermal zones (MSAcpi_ThermalZoneTemperature, no driver) --");
            try
            {
                var tzScope = new System.Management.ManagementScope(@"\\.\root\wmi");
                using var tzs = new System.Management.ManagementObjectSearcher(
                    tzScope, new System.Management.ObjectQuery("SELECT * FROM MSAcpi_ThermalZoneTemperature"));
                foreach (System.Management.ManagementObject tz in tzs.Get())
                {
                    double dk = Convert.ToDouble(tz["CurrentTemperature"]);
                    sb.AppendLine($"  {tz["InstanceName"]} = {(dk / 10.0 - 273.15):0.0} C");
                }
            }
            catch (Exception ex) { sb.AppendLine("  thermalzone err: " + ex.Message); }
        }
        catch (Exception ex) { sb.AppendLine("WMI ERROR: " + ex.Message); }

        try
        {
            using var sensors = new Sensors();
            sensors.Read();                              // warm-up poll
            System.Threading.Thread.Sleep(800);
            var r = sensors.Read();
            sb.AppendLine($"Sensors: CPU={r.CpuTemp}C GPU={r.GpuTemp}C " +
                          $"Fans=[{string.Join(", ", r.FanRpm)}] RPM");
            sb.AppendLine("-- LHM hardware dump --");
            sb.AppendLine(sensors.Dump());
        }
        catch (Exception ex) { sb.AppendLine("SENSOR ERROR: " + ex.Message); }

        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-probe.txt"), sb.ToString());
    }
}

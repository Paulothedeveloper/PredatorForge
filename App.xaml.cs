using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace PredatorForge;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--probe")) { Probe(); Shutdown(); return; }
        if (e.Args.Contains("--discover")) { Discover(); Shutdown(); return; }
        if (e.Args.Contains("--render")) { Render(); Shutdown(); return; }
        base.OnStartup(e);
        try { new MainWindow(new Engine()).Show(); }
        catch (Exception ex)
        {
            MessageBox.Show("Falha ao iniciar (precisa de admin + firmware Acer):\n" + ex.Message,
                "PredatorForge", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    /// <summary>Headless self-check: read state + safest write (fans->Auto). Zero risk.</summary>
    private static void Probe()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PredatorForge probe {DateTime.Now:o}");
        try
        {
            using var wmi = new AcerWmi();
            var (c, g) = wmi.GetFanBehavior();
            sb.AppendLine($"FanBehavior: CPU={c} GPU={g} | Profile={wmi.GetProfile()}");
            sb.AppendLine($"Supported profiles: {string.Join(", ", wmi.SupportedProfiles())}");
            sb.AppendLine($"EC sensors: CPUtemp={wmi.CpuTempC}C GPUtemp={wmi.GpuTempC}C " +
                          $"CPUfan={wmi.CpuFanRpm}rpm GPUfan={wmi.GpuFanRpm}rpm");
            wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
            sb.AppendLine("WRITE test (fans -> Auto): OK");
        }
        catch (Exception ex) { sb.AppendLine("WMI ERROR: " + ex.Message); }
        try
        {
            using var s = new Sensors();
            s.Read();
            System.Threading.Thread.Sleep(600);
            var r = s.Read();
            sb.AppendLine($"Sensors: CPU={r.CpuTemp}C GPU={r.GpuTemp}C Fans=[{string.Join(",", r.FanRpm)}]");
        }
        catch (Exception ex) { sb.AppendLine("SENSOR ERROR: " + ex.Message); }
        try
        {
            using var bat = new BatteryHealth();
            sb.AppendLine($"BatteryHealth: available={bat.Available} limiter={bat.GetLimiter()?.ToString() ?? "unknown"}");
        }
        catch (Exception ex) { sb.AppendLine("BATTERY ERROR: " + ex.Message); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-probe.txt"), sb.ToString());
    }

    /// <summary>
    /// Read-only discovery of the whole Acer firmware surface: every misc toggle,
    /// profile setting, LED/RGB zone, OC profile, and live telemetry (SysInfo read
    /// idle vs under CPU load — the field that moves IS the sensor).
    /// </summary>
    private static void Discover()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PredatorForge discover {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();

            sb.AppendLine("\n== GetGamingMiscSetting ctrl 0x00..0x1F (status 0 only) ==");
            for (uint c = 0; c <= 0x1F; c++)
                TryRead(sb, w, "GetGamingMiscSetting", c,
                    o => $"val={(o >> 8) & 0xFF} raw=0x{o:X16}");

            sb.AppendLine("\n== GetGamingProfileSetting idx 0x00..0x0F ==");
            for (uint c = 0; c <= 0x0F; c++)
                TryRead(sb, w, "GetGamingProfileSetting", c, o => $"raw=0x{o:X16}");

            sb.AppendLine("\n== RGB/LED zones 0..4 ==");
            foreach (var m in new[] { "GetGamingKBBacklight", "GetGamingLED", "GetGamingRgbKb", "GetGamingLEDColor", "GetGamingLEDBehavior" })
                for (uint z = 0; z <= 4; z++)
                    TryRead(sb, w, m, z, o => $"raw=0x{o:X16}");

            sb.AppendLine("\n== CPU OC profile 0..3 ==");
            for (uint z = 0; z <= 3; z++)
                TryRead(sb, w, "GetCPUOverclockingProfile", z, o => $"raw=0x{o:X16}");

            // ---- live telemetry: idle vs CPU load ----
            uint[] cmds = { 0x00,0x01,0x02,0x03,0x04,0x05,0x0A,0x0B,0x0C,0x10,0x14,
                            0x0100,0x0200,0x0101,0x0201,0x0301,0x0401,0x0102,0x0202,0x0002,0x0003,0x0004 };
            var idle = new Dictionary<uint, ulong>();
            foreach (var c in cmds) { try { ulong o = w.GetSysInfoRaw(c); if ((o & 0xFF) == 0) idle[c] = o; } catch { } }

            using (var cts = new System.Threading.CancellationTokenSource())
            {
                for (int i = 0; i < Environment.ProcessorCount; i++)
                    Task.Run(() => { double x = 0; while (!cts.Token.IsCancellationRequested) x += Math.Sqrt(Math.PI); });
                System.Threading.Thread.Sleep(4500);
                var load = new Dictionary<uint, ulong>();
                foreach (var c in cmds) { try { load[c] = w.GetSysInfoRaw(c); } catch { } }
                cts.Cancel();

                sb.AppendLine("\n== GetGamingSysInfo idle vs LOAD (MUDOU = telemetria viva) ==");
                foreach (var c in cmds)
                {
                    ulong a = idle.GetValueOrDefault(c), b = load.GetValueOrDefault(c);
                    if (a == 0 && b == 0) continue;
                    sb.AppendLine($"  cmd=0x{c:X4} idle=0x{a:X16} load=0x{b:X16}{(a != b ? "  <<< MUDOU" : "")}");
                }
            }
        }
        catch (Exception ex) { sb.AppendLine("WMI ERROR: " + ex.Message); }

        // BIOS options (separate WMI class)
        sb.AppendLine("\n== AcerBiosConfigurationTool.GetBiosOptions ==");
        try
        {
            var scope = new System.Management.ManagementScope(@"\\.\root\wmi");
            using var se = new System.Management.ManagementObjectSearcher(
                scope, new System.Management.ObjectQuery("SELECT * FROM AcerBiosConfigurationTool"));
            foreach (System.Management.ManagementObject mo in se.Get())
            {
                using var p = mo.GetMethodParameters("GetBiosOptions");
                try
                {
                    using var r = mo.InvokeMethod("GetBiosOptions", p, null);
                    foreach (var prop in r.Properties) sb.AppendLine($"  {prop.Name} = {prop.Value}");
                }
                catch (Exception ex) { sb.AppendLine("  GetBiosOptions err: " + ex.Message); }
                break;
            }
        }
        catch (Exception ex) { sb.AppendLine("  bios tool: " + ex.Message); }

        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-discover.txt"), sb.ToString());
    }

    /// <summary>Render MainWindow (demo data) to a PNG off-screen so the layout can be reviewed.</summary>
    private static void Render()
    {
        var supported = new[]
        {
            AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance,
            AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco
        };
        var demo = new Snapshot(72, 64, 4200, 3850, 38, 61, 2355, 70, 87,
            AcerWmi.Profile.Performance, AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto,
            supported, false, true, "Manual");

        var w = new MainWindow(null, demo)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -4000,
            Top = -4000,
            ShowInTaskbar = false
        };
        w.Show();
        w.UpdateLayout();

        int width = (int)w.ActualWidth, height = (int)w.ActualHeight;
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
            width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        rtb.Render(w);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Path.GetTempPath(), "predatorforge-ui.png")))
            enc.Save(fs);
        w.Close();
    }

    private static void TryRead(StringBuilder sb, AcerWmi w, string method, uint input, Func<ulong, string> fmt)
    {
        try
        {
            ulong o = w.CallRaw(method, input);
            if ((o & 0xFF) == 0) sb.AppendLine($"  {method}[0x{input:X2}] {fmt(o)}");
        }
        catch { }
    }
}

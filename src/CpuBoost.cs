using System.Diagnostics;
using System.Text.RegularExpressions;

namespace PredatorForge;

/// <summary>
/// Safe Windows Power Plan CPU Processor Performance Boost Mode controller (G-Helper style).
/// Modifies only standard Windows powercfg PERFBOOSTMODE (no kernel driver, 100% reversible).
/// Modes: 0 = Disabled, 2 = Aggressive (default), 4 = Efficient Enabled, 6 = Efficient Aggressive.
/// </summary>
public static class CpuBoost
{
    private const string SubProcessor = "54533251-82be-4824-96c1-47b60b740d00";
    private const string PerfBoostMode = "be337238-0d82-4146-a960-4f3749d470c7";

    public static readonly (int Mode, string Label)[] Modes =
    {
        (0, "Desligado (mais frio e silencioso)"),
        (4, "Eficiente (equilíbrio térmico)"),
        (6, "Eficiente Agressivo"),
        (2, "Agressivo (padrão Windows)")
    };

    public static int GetCurrentMode(bool onBattery = false)
    {
        try
        {
            var psi = new ProcessStartInfo("powercfg.exe", $"/query SCHEME_CURRENT {SubProcessor} {PerfBoostMode}")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null) return 2;
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(3000);
            var matches = Regex.Matches(output, @"0x([0-9a-fA-F]{8})");
            // powercfg outputs AC index first, DC index second
            if (matches.Count >= 2)
                return Convert.ToInt32(matches[onBattery ? 1 : 0].Groups[1].Value, 16);
            if (matches.Count == 1)
                return Convert.ToInt32(matches[0].Groups[1].Value, 16);
        }
        catch { }
        return 2;
    }

    public static bool SetMode(int mode)
    {
        if (mode is not (0 or 1 or 2 or 3 or 4 or 5 or 6)) return false;
        try
        {
            RunPowerCfg($"/setacvalueindex SCHEME_CURRENT {SubProcessor} {PerfBoostMode} {mode}");
            RunPowerCfg($"/setdcvalueindex SCHEME_CURRENT {SubProcessor} {PerfBoostMode} {mode}");
            RunPowerCfg("/setactive SCHEME_CURRENT");
            return true;
        }
        catch { return false; }
    }

    private static void RunPowerCfg(string args)
    {
        using var p = Process.Start(new ProcessStartInfo("powercfg.exe", args)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        });
        p?.WaitForExit(3000);
    }
}

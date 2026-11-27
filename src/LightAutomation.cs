// Lighting rules: "while this is true, use that lighting profile". The idea and the trigger list follow RaptorSense's
// Automations tab (GPL-3.0-or-later, see THIRD_PARTY_NOTICES.md); the code is ours.
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PredatorForge;

public sealed class LightRule
{
    public bool Enabled { get; set; } = true;
    /// <summary>One of <see cref="LightAutomation.Triggers"/>.</summary>
    public string Trigger { get; set; } = "app";
    /// <summary>Program name (with or without .exe), for "app".</summary>
    public string App { get; set; } = "";
    /// <summary>Minutes without input, for "idle".</summary>
    public int IdleMinutes { get; set; } = 5;
    /// <summary>Name of a saved lighting preset, or <see cref="LightAutomation.LightsOff"/>.</summary>
    public string Preset { get; set; } = LightAutomation.LightsOff;
}

public readonly record struct AutomationState(IReadOnlySet<string> OpenApps, bool OnBattery, bool SoundPlaying, TimeSpan Idle);

public static class LightAutomation
{
    public const string LightsOff = "@off";
    public static readonly string[] Triggers = { "app", "battery", "ac", "sound", "idle" };
    public static string TriggerLabel(string t) => t switch
    {
        "app" => Loc.T("rule.app"), "battery" => Loc.T("rule.battery"), "ac" => Loc.T("rule.ac"), "sound" => Loc.T("rule.sound"), "idle" => Loc.T("rule.idle"), _ => t,
    };

    private static string AppName(string a) { a = a.Trim(); return a.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? a[..^4] : a; }

    public static bool IsActive(LightRule r, AutomationState s) => r.Enabled && r.Trigger switch
    {
        "app" => AppName(r.App).Length > 0 && s.OpenApps.Contains(AppName(r.App)),
        "battery" => s.OnBattery,
        "ac" => !s.OnBattery,
        "sound" => s.SoundPlaying,
        "idle" => s.Idle >= TimeSpan.FromMinutes(Math.Clamp(r.IdleMinutes, 1, 240)),
        _ => false,
    };

    /// <summary>The preset the first active rule (list order) asks for, or null = no rule wants anything: back to the user's own choice.</summary>
    public static string? Decide(IEnumerable<LightRule> rules, AutomationState s) =>
        rules.FirstOrDefault(r => IsActive(r, s))?.Preset;

    // ---- reading the machine ----

    [StructLayout(LayoutKind.Sequential)] private struct LastInput { public uint Size, Time; }
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput info);

    public static TimeSpan IdleTime()
    {
        var info = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
        return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time));
    }

    public static bool SoundPlaying()
    {
        try
        {
            using var enumerator = new NAudio.CoreAudioApi.MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            return device.AudioMeterInformation.MasterPeakValue > 0.01f;
        }
        catch { return false; }
    }

    public static AutomationState Read(bool needApps, bool needSound, bool needIdle)
    {
        var apps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (needApps)
            foreach (var p in Process.GetProcesses()) using (p) { try { apps.Add(p.ProcessName); } catch { } }
        bool battery = System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
        return new AutomationState(apps, battery, needSound && SoundPlaying(), needIdle ? IdleTime() : TimeSpan.Zero);
    }
}

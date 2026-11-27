using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Timers;
using Timer = System.Timers.Timer;

namespace PredatorForge;

/// <summary>
/// The value-add over stock PredatorSense: an app-aware auto brain built for THIS
/// machine's purpose (editing/dev). When a heavy app is in the foreground OR system
/// load is high, it raises the Acer thermal profile; when idle, it drops back to quiet.
/// All writes route through <see cref="SafetyGuard"/>. Off by default — the user opts in.
///
/// ponytail: CPU load via GetSystemTimes delta (no PerformanceCounter — those break on
/// non-English locales, per prior pain on this PC). Single timer, no extra threads.
/// </summary>
public sealed class ThermalBrain : IDisposable
{
    private static readonly string[] HeavyApps =
    {
        "Resolve", "DaVinci", "Fusion", "ffmpeg", "Code", "devenv", "node",
        "dart", "python", "blender", "Premiere", "AfterFX", "HandBrake", "obs64"
    };

    public AcerWmi.Profile HeavyProfile { get; set; } = AcerWmi.Profile.Performance;
    public AcerWmi.Profile IdleProfile { get; set; } = AcerWmi.Profile.Balanced;
    public float HighLoadPercent { get; set; } = 70f;
    public int CooldownSeconds { get; set; } = 30;
    /// <summary>Optional provider of explicit per-app rules (first matching enabled rule takes priority over generic heuristics).</summary>
    public Func<IReadOnlyList<AppProfileRule>>? RulesProvider { get; set; }

    private readonly SafetyGuard _guard;
    private readonly Timer _timer;
    private readonly double _intervalMs;
    private AcerWmi.Profile? _applied;
    private int _calmTicks;
    private (ulong idle, ulong kernel, ulong user)? _prev;

    public event Action<string>? Decision;

    public ThermalBrain(SafetyGuard guard, double intervalMs = 3000)
    {
        _guard = guard;
        _intervalMs = Math.Max(500, intervalMs);
        _timer = new Timer(_intervalMs) { AutoReset = true };
        _timer.Elapsed += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private static string NormalizeProcess(string name)
    {
        name = name.Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    /// <summary>Pure rule matcher: returns the profile of the first enabled rule whose process is running, or null.</summary>
    public static AcerWmi.Profile? MatchAppRule(IEnumerable<AppProfileRule> rules, IReadOnlySet<string> runningProcesses)
    {
        foreach (var r in rules)
        {
            if (r == null || !r.Enabled) continue;
            string proc = NormalizeProcess(r.ProcessName);
            if (proc.Length == 0) continue;
            if (!runningProcesses.Contains(proc) && !runningProcesses.Contains(proc + ".exe")) continue;
            if (Enum.TryParse<AcerWmi.Profile>(r.ProfileName, ignoreCase: true, out var prof) && Enum.IsDefined(typeof(AcerWmi.Profile), prof))
                return prof;
        }
        return null;
    }

    private void OnTick(object? sender, ElapsedEventArgs e)
    {
        float load = CpuLoadPercent();
        AcerWmi.Profile? ruleProfile = null;
        if (RulesProvider != null)
        {
            var rules = RulesProvider();
            if (rules.Any(r => r.Enabled && !string.IsNullOrWhiteSpace(r.ProcessName)))
            {
                var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in Process.GetProcesses()) using (p) { try { running.Add(p.ProcessName); } catch { } }
                ruleProfile = MatchAppRule(rules, running);
            }
        }

        AcerWmi.Profile target;
        bool heavy = false;
        if (ruleProfile is { } explicitProfile)
        {
            _calmTicks = 0;
            target = explicitProfile;
        }
        else
        {
            heavy = load >= HighLoadPercent || IsHeavyForeground();
            _calmTicks = heavy ? 0 : _calmTicks + 1;
            int calmTicksNeeded = Math.Max(1, (int)Math.Round(Math.Clamp(CooldownSeconds, 10, 120) / (_intervalMs / 1000.0)));
            if (!heavy && _applied == HeavyProfile && _calmTicks < calmTicksNeeded) return;
            target = heavy ? HeavyProfile : IdleProfile;
        }
        if (target == _applied) return;

        try
        {
            _guard.SetProfile(target);
            _applied = target;
            Decision?.Invoke(ruleProfile != null
                ? $"rule -> profile {target}"
                : $"load={load:0}% heavy={heavy} -> profile {target}");
        }
        catch { /* transient WMI failure; retry next tick */ }
    }

    private static bool IsHeavyForeground()
    {
        try
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            GetWindowThreadProcessId(h, out uint pid);
            using var p = Process.GetProcessById((int)pid);
            return HeavyApps.Any(a => p.ProcessName.Contains(a, StringComparison.OrdinalIgnoreCase));
        }
        catch { return false; }
    }

    private float CpuLoadPercent()
    {
        if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt)) return 0;
        ulong idle = ToU64(idleFt), kernel = ToU64(kernelFt), user = ToU64(userFt);
        float result = 0;
        if (_prev is { } p)
        {
            ulong sys = (kernel - p.kernel) + (user - p.user); // kernel includes idle
            ulong idl = idle - p.idle;
            if (sys > 0) result = (float)(sys - idl) * 100f / sys;
        }
        _prev = (idle, kernel, user);
        return Math.Clamp(result, 0, 100);
    }

    private static ulong ToU64(FILETIME ft) => ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public int dwLowDateTime; public int dwHighDateTime; }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
}

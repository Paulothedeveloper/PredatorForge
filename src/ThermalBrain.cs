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
    public float HighLoadPercent { get; set; } = 55f;

    private readonly SafetyGuard _guard;
    private readonly Timer _timer;
    private AcerWmi.Profile? _applied;
    private int _calmTicks;
    private const int CalmTicksBeforeIdle = 10;   // 30 s at the 3 s cadence: no flapping at the threshold
    private (ulong idle, ulong kernel, ulong user)? _prev;

    public event Action<string>? Decision;

    public ThermalBrain(SafetyGuard guard, double intervalMs = 3000)
    {
        _guard = guard;
        _timer = new Timer(intervalMs) { AutoReset = true };
        _timer.Elapsed += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private void OnTick(object? sender, ElapsedEventArgs e)
    {
        float load = CpuLoadPercent();
        bool heavy = load >= HighLoadPercent || IsHeavyForeground();
        _calmTicks = heavy ? 0 : _calmTicks + 1;
        if (!heavy && _applied == HeavyProfile && _calmTicks < CalmTicksBeforeIdle) return;
        var target = heavy ? HeavyProfile : IdleProfile;
        if (target == _applied) return;

        try
        {
            _guard.SetProfile(target);
            _applied = target;
            Decision?.Invoke($"load={load:0}% heavy={heavy} -> profile {target}");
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

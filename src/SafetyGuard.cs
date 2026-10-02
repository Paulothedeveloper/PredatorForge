using System.Timers;
using Timer = System.Timers.Timer;

namespace PredatorForge;

/// <summary>
/// All hardware WRITES go through here. Two jobs:
///  1. clamp manual fan speed to a floor so the user can never set fans too low;
///  2. watchdog loop — if CPU/GPU crosses the critical temp, slam fans to Turbo
///     (and optionally the profile) and fire <see cref="Panic"/>.
/// ponytail: single background timer, no per-fan threads. Good enough for a 1-2s cadence.
/// </summary>
public sealed class SafetyGuard : IDisposable
{
    public int FloorPercent { get; set; } = 20;     // never let a fan sit below this
    public float CriticalTemp { get; set; } = 92f;   // slam fans above this
    public float RecoverTemp { get; set; } = 80f;    // consider recovered below this

    private readonly AcerWmi _wmi;
    private readonly Sensors _sensors;
    private readonly Timer _timer;
    private bool _paniced;

    public event Action<string>? Panic;
    public event Action<Reading>? Tick;

    public SafetyGuard(AcerWmi wmi, Sensors sensors, double intervalMs = 1500)
    {
        _wmi = wmi;
        _sensors = sensors;
        _timer = new Timer(intervalMs) { AutoReset = true };
        _timer.Elapsed += OnElapsed;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    // ---- guarded writes ----

    public void SetFanSpeed(uint fanId, int percent)
        => _wmi.SetFanSpeed(fanId, Math.Max(FloorPercent, Math.Clamp(percent, 0, 100)));

    public void SetFanBehavior(AcerWmi.FanMode cpu, AcerWmi.FanMode gpu)
        => _wmi.SetFanBehavior(cpu, gpu);

    public void SetProfile(AcerWmi.Profile p) => _wmi.SetProfile(p);

    /// <summary>Return everything to firmware-safe automatic control.</summary>
    public void ToAuto() => _wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);

    private void OnElapsed(object? sender, ElapsedEventArgs e)
    {
        Reading r;
        try { r = _sensors.Read(); }
        catch { return; } // a transient sensor hiccup must never crash the guard
        Tick?.Invoke(r);

        float hottest = Math.Max(r.CpuTemp ?? 0, r.GpuTemp ?? 0);
        if (!_paniced && hottest >= CriticalTemp)
        {
            _paniced = true;
            try { _wmi.SetFanBehavior(AcerWmi.FanMode.Turbo, AcerWmi.FanMode.Turbo); } catch { }
            Panic?.Invoke($"Temp {hottest:0}C >= {CriticalTemp:0}C -> fans forced to TURBO");
        }
        else if (_paniced && hottest <= RecoverTemp)
        {
            _paniced = false; // cooled down; leave fans on turbo until user acts
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }
}

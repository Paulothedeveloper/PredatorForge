// Fan state machine (requested mode, safety override with hysteresis, re-apply after the firmware
// resets, recover-on-start, release-to-Auto) adapted from RaptorSense's FanController
// (https://github.com/aaronparayil/RaptorSense, GPL-3.0-or-later). See THIRD_PARTY_NOTICES.md.
using System.Timers;
using Timer = System.Timers.Timer;

namespace PredatorForge;

/// <summary>
/// Owns the fans. All fan WRITES go through here.
///  - Custom speeds never go below <see cref="FloorPercent"/>.
///  - In Custom, at <see cref="CriticalTemp"/> the fans go to Turbo until everything is below
///    <see cref="RecoverTemp"/>, then the requested speeds come back.
///  - In Custom, three failed sensor reads in a row also force Turbo.
///  - If the firmware drops our mode (it resets to Auto after sleep), it is applied again.
///  - <see cref="Release"/> hands the fans back to firmware Auto when the app stops.
/// Auto and Turbo are firmware modes and need no supervision: Auto follows the thermal profile,
/// Turbo is already the maximum.
/// ponytail: one timer, in-process. A hard kill cannot run Release; RecoverOnStart covers the next launch.
/// </summary>
public sealed class SafetyGuard : IDisposable
{
    public int FloorPercent { get; set; } = 25;
    public float CriticalTemp { get; set; } = 90f;
    public float RecoverTemp { get; set; } = 80f;
    private const int FailuresBeforeTurbo = 3;
    private const int VerifyEveryTicks = 5;

    private readonly AcerWmi _wmi;
    private readonly Sensors _sensors;
    private readonly Timer _timer;
    private readonly object _sync = new();
    private bool _changedByUs;
    private int _failures, _ticks;
    private bool _turboWritten;   // false while the safety Turbo write still has to succeed
    private volatile bool _released;   // set by Release: from then on nothing may write the fans again (a late curve tick would undo the hand-back)

    /// <summary>How long Release waits for the firmware to take the Auto write. Test hook: AutoWrite replaces the real write.</summary>
    internal int ReleaseWriteMs { get; set; } = 4000;
    internal Action? AutoWrite { get; set; }

    public AcerWmi.FanMode Requested { get; private set; } = AcerWmi.FanMode.Auto;
    public int CpuPercent { get; private set; } = 50;
    public int GpuPercent { get; private set; } = 50;

    /// <summary>True while the safety rule holds the fans at Turbo instead of the requested custom speeds.</summary>
    public bool Panicked { get; private set; }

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

    // ---- requests ----

    public void RequestAuto() => Request(AcerWmi.FanMode.Auto, CpuPercent, GpuPercent);
    public void RequestTurbo() => Request(AcerWmi.FanMode.Turbo, CpuPercent, GpuPercent);
    public void RequestCustom(int cpuPercent, int gpuPercent) => Request(AcerWmi.FanMode.Custom, cpuPercent, gpuPercent);

    private void Request(AcerWmi.FanMode mode, int cpu, int gpu)
    {
        if (_released) return;
        lock (_sync)
        {
            if (_released) return;   // checked again inside: a tick that was waiting for this lock while Release ran
            Requested = mode;
            CpuPercent = Math.Clamp(cpu, FloorPercent, 100);
            GpuPercent = Math.Clamp(gpu, FloorPercent, 100);
            _changedByUs = mode != AcerWmi.FanMode.Auto || _changedByUs;

            // Don't lower the fans while it is still hot: the override stays until it cools.
            if (mode == AcerWmi.FanMode.Custom && Panicked) return;
            Panicked = false;
            Apply();
        }
    }

    public void SetProfile(AcerWmi.Profile p) => _wmi.SetProfile(p);

    /// <summary>Raw mode write for the fan-curve path.</summary>
    public void SetFanBehavior(AcerWmi.FanMode cpu, AcerWmi.FanMode gpu) => _wmi.SetFanBehavior(cpu, gpu);

    /// <summary>Raw speed write for the fan-curve path; clamped to the floor.</summary>
    public void SetFanSpeed(uint fanId, int percent)
        => _wmi.SetFanSpeed(fanId, Math.Clamp(percent, FloorPercent, 100));

    /// <summary>
    /// Call once at start, before applying saved settings. A previous run that was killed with the
    /// fans on Custom left them pinned with nobody watching, so hand them back. Turbo is left alone.
    /// </summary>
    public void RecoverOnStart()
    {
        lock (_sync)
        {
            var (cpu, gpu) = _wmi.GetFanBehavior();
            if (cpu == AcerWmi.FanMode.Custom || gpu == AcerWmi.FanMode.Custom)
                _wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
        }
    }

    /// <summary>
    /// Hands the fans back to firmware Auto, if this app ever changed them. Returns false when the
    /// write did not go through, so the caller must not record a clean exit.
    /// </summary>
    public bool Release()
    {
        // From here on no request or tick writes the fans. Set before waiting for the lock, so a tick that is
        // already inside it (stuck in the firmware) cannot put Custom back after the hand-back below.
        _released = true;
        // A tick stuck in a hung firmware call must not freeze the exit: after 3 s write anyway.
        bool held = Monitor.TryEnter(_sync, 3000);
        try
        {
            if (!_changedByUs) return true;
            // The write itself can block for ever on the firmware's own lock (a hung call holds it): bounded too.
            var write = Task.Run(() => { if (AutoWrite != null) AutoWrite(); else _wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto); });
            try { if (!write.Wait(ReleaseWriteMs) || write.IsFaulted) return false; }
            catch { return false; }
            Requested = AcerWmi.FanMode.Auto;
            Panicked = false;
            _changedByUs = false;
            return true;
        }
        finally { if (held) Monitor.Exit(_sync); }
    }

    private void OnElapsed(object? sender, ElapsedEventArgs e)
    {
        if (_released || !Monitor.TryEnter(_sync)) return;   // a slow firmware call must not stack ticks
        try
        {
            if (_released) return;
            int cpu, gpu;
            try { cpu = _wmi.CpuTempC; gpu = _wmi.GpuTempC; _failures = 0; }
            catch
            {
                if (++_failures >= FailuresBeforeTurbo && Requested == AcerWmi.FanMode.Custom && !Panicked)
                    ForceTurbo(Loc.T("guard.leitura_de_sensor_falhou"));
                return;
            }

            Reading r;
            try { r = _sensors.Read() with { CpuTemp = cpu, GpuTemp = gpu }; }
            catch { r = new Reading(cpu, gpu, new List<float>()); }
            Tick?.Invoke(r);

            float hottest = Math.Max(cpu, gpu);
            if (Panicked && !_turboWritten) WriteTurbo();
            if (Requested == AcerWmi.FanMode.Custom)
            {
                if (!Panicked && hottest >= CriticalTemp) ForceTurbo($"{hottest:0} C");
                else if (Panicked && hottest < RecoverTemp)
                {
                    Panicked = false;
                    try { Apply(); } catch { }
                }
            }

            // Re-apply when the firmware has reset the fans (it goes back to Auto after sleep).
            // While Auto is what is wanted there is nothing to check, and the read is not free.
            var expected = Panicked ? AcerWmi.FanMode.Turbo : Requested;
            if (++_ticks % VerifyEveryTicks == 0 && _changedByUs && expected != AcerWmi.FanMode.Auto)
            {
                try
                {
                    var (c, g) = _wmi.GetFanBehavior();
                    if (c != expected || g != expected)
                    {
                        if (Panicked) _wmi.SetFanBehavior(AcerWmi.FanMode.Turbo, AcerWmi.FanMode.Turbo);
                        else Apply();
                    }
                }
                catch { }
            }
        }
        finally { Monitor.Exit(_sync); }
    }

    private void ForceTurbo(string why)
    {
        Panicked = true;
        WriteTurbo();
        Panic?.Invoke(Loc.T("guard.seguranca_ventoinhas_em_turbo_ate", (object)(why), (object)(RecoverTemp)));
    }

    private void WriteTurbo()
    {
        if (_released) return;
        try { _wmi.SetFanBehavior(AcerWmi.FanMode.Turbo, AcerWmi.FanMode.Turbo); _turboWritten = true; }
        catch { _turboWritten = false; }
    }

    private void Apply()
    {
        if (_released) return;
        if (Requested == AcerWmi.FanMode.Custom)
        {
            _wmi.SetFanBehavior(AcerWmi.FanMode.Custom, AcerWmi.FanMode.Custom);
            _wmi.SetFanSpeed(AcerWmi.FANID_CPU, CpuPercent);
            _wmi.SetFanSpeed(AcerWmi.FANID_GPU, GpuPercent);
        }
        else _wmi.SetFanBehavior(Requested, Requested);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }
}

using System.Timers;
using Timer = System.Timers.Timer;

namespace PredatorForge;

/// <summary>
/// The real upgrade over the OEM's binary Auto/Turbo: a proportional temp→fan% curve.
/// Each tick it reads CPU/GPU temp, interpolates a target duty from the curve, and ramps
/// toward it (fast up for safety, slow down to avoid the noise "pumping" of the stock auto).
/// Runs the CPU fan off CPU temp and the GPU fan off GPU temp, independently.
/// All writes go through SafetyGuard (floor 20%); the guard's own watchdog still overrides
/// to Turbo on a critical spike.
/// </summary>
public sealed class FanCurveController : IDisposable
{
    /// <summary>Selectable curves. Silencioso stays quiet and ramps late; Resfriar ramps early/hard.</summary>
    public static readonly Dictionary<string, (int t, int pct)[]> Presets = new()
    {
        ["Silencioso"] = new[] { (60, 15), (72, 25), (82, 45), (90, 72), (96, 100) },
        ["Equilibrado"] = new[] { (45, 20), (55, 28), (65, 40), (73, 55), (80, 70), (87, 88), (93, 100) },
        ["Resfriar"] = new[] { (40, 30), (52, 48), (62, 68), (72, 85), (82, 100) },
    };

    public string Preset { get; private set; } = "Equilibrado";
    // cópia (não a instância estática do dicionário) — pra editar sem mexer no preset base
    public (int t, int pct)[] Curve { get; set; } = (( (int, int)[])Presets["Equilibrado"].Clone());

    public void SetPreset(string name)
    {
        if (Presets.TryGetValue(name, out var c)) { Curve = ((( int, int)[])c.Clone()); Preset = name; _cpu = _gpu = -1; ApplyNow(); }
    }

    /// <summary>Edit a single curve point's duty (from the graphical editor). Keeps temp fixed.</summary>
    public void SetPointDuty(int index, int pct)
    {
        if (index < 0 || index >= Curve.Length) return;
        Curve[index] = (Curve[index].t, Math.Clamp(pct, 0, 100));
        Preset = "Personalizada";
        _cpu = _gpu = -1; ApplyNow();
    }

    public int StepUp { get; set; } = 25;   // % per tick when heating (react fast)
    public int StepDown { get; set; } = 6;   // % per tick when cooling (ease down, no pumping)

    private readonly AcerWmi _wmi;
    private readonly SafetyGuard _guard;
    private readonly Timer _timer;
    private int _cpu = -1, _gpu = -1;
    private volatile bool _running;   // mata tick em voo ao trocar de modo (senão sobrescreve o novo modo)

    public event Action<string>? Decision;

    public FanCurveController(AcerWmi wmi, SafetyGuard guard, double intervalMs = 2000)
    {
        _wmi = wmi;
        _guard = guard;
        _timer = new Timer(intervalMs) { AutoReset = true };
        _timer.Elapsed += OnTick;
    }

    public void Start()
    {
        _cpu = _gpu = -1;
        _running = true;
        try { _guard.SetFanBehavior(AcerWmi.FanMode.Custom, AcerWmi.FanMode.Custom); } catch { }
        _timer.Start();
        ApplyNow();   // engata a curva na hora, sem esperar o 1o tick (2s)
    }

    public void Stop() { _running = false; _timer.Stop(); }

    /// <summary>Aplica a curva imediatamente (troca de preset/ponto ou ao ligar) — não espera o tick.</summary>
    public void ApplyNow() { if (_running) Tick(); }

    private void OnTick(object? sender, ElapsedEventArgs e) { if (_running) Tick(); }

    private void Tick()
    {
        // tick em voo após Stop() escreveria por cima do novo modo → guarda dupla.
        if (!_running) return;
        // Stand down while the safety watchdog holds an emergency Turbo — don't fight it.
        if (_guard.Panicked) { _cpu = _gpu = -1; return; }

        int ct, gt;
        try { ct = _wmi.CpuTempC; gt = _wmi.GpuTempC; } catch { return; }

        _cpu = Ramp(_cpu, Target(ct));
        _gpu = Ramp(_gpu, Target(gt));
        try
        {
            _guard.SetFanSpeed(AcerWmi.FANID_CPU, _cpu);
            _guard.SetFanSpeed(AcerWmi.FANID_GPU, _gpu);
            Decision?.Invoke($"CPU {ct}C->{_cpu}%   GPU {gt}C->{_gpu}%");
        }
        catch { }
    }

    /// <summary>Interpolated target duty for a temperature.</summary>
    public int Target(int temp)
    {
        var c = Curve;
        if (temp <= c[0].t) return c[0].pct;
        if (temp >= c[^1].t) return c[^1].pct;
        for (int i = 1; i < c.Length; i++)
        {
            if (temp <= c[i].t)
            {
                var (t0, p0) = c[i - 1];
                var (t1, p1) = c[i];
                return p0 + (p1 - p0) * (temp - t0) / (t1 - t0);
            }
        }
        return c[^1].pct;
    }

    private int Ramp(int cur, int target)
    {
        if (cur < 0) return target;
        if (target > cur) return Math.Min(target, cur + StepUp);
        if (target < cur) return Math.Max(target, cur - StepDown);
        return cur;
    }

    public void Dispose() { _timer.Stop(); _timer.Dispose(); }
}

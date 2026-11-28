using System.Timers;
using Timer = System.Timers.Timer;

namespace PredatorForge;

/// <summary>A named pair of temperature-to-duty curves. Points are [temperature C, duty %], ascending.</summary>
public sealed class FanProfileData
{
    public string Name { get; set; } = "";
    public int[][] Cpu { get; set; } = Array.Empty<int[]>();
    public int[][] Gpu { get; set; } = Array.Empty<int[]>();
    /// <summary>Shipped with the app: can be edited and restored, not renamed or deleted.</summary>
    public bool BuiltIn { get; set; }

    public FanProfileData Clone(string? name = null) => new()
    {
        Name = name ?? Name, BuiltIn = false,
        Cpu = Cpu.Select(p => (int[])p.Clone()).ToArray(), Gpu = Gpu.Select(p => (int[])p.Clone()).ToArray(),
    };
}

/// <summary>
/// The rules every fan curve obeys, in one place (pure, checked by --curvecheck):
///  - duty never below the guard's floor and never above 100;
///  - temperature between 35 and 100 C, strictly ascending from point to point;
///  - duty never falls as temperature rises;
///  - the last point is 100 % duty: past it the fan is flat out.
/// A curve read from disk that breaks a rule is repaired, never trusted.
/// </summary>
public static class FanCurve
{
    public const int MinTemp = 35, MaxTemp = 100, MinPoints = 2, MaxPoints = 8;

    public static readonly (string Name, int[][] Points)[] Defaults =
    {
        ("Silencioso", new[] { new[] { 60, 25 }, new[] { 72, 30 }, new[] { 82, 45 }, new[] { 90, 72 }, new[] { 96, 100 } }),
        ("Equilibrado", new[] { new[] { 45, 25 }, new[] { 55, 28 }, new[] { 65, 40 }, new[] { 73, 55 }, new[] { 80, 70 }, new[] { 87, 88 }, new[] { 93, 100 } }),
        ("Resfriar", new[] { new[] { 40, 30 }, new[] { 52, 48 }, new[] { 62, 68 }, new[] { 72, 85 }, new[] { 82, 100 } }),
    };

    public static List<FanProfileData> DefaultProfiles() => Defaults.Select(d => new FanProfileData
    {
        Name = d.Name, BuiltIn = true,
        Cpu = d.Points.Select(p => (int[])p.Clone()).ToArray(), Gpu = d.Points.Select(p => (int[])p.Clone()).ToArray(),
    }).ToList();

    /// <summary>Duty for a temperature: flat before the first point, linear between points, flat after the last.</summary>
    public static int Target(int[][] curve, int temp)
    {
        if (curve.Length == 0) return 100;
        if (temp <= curve[0][0]) return curve[0][1];
        if (temp >= curve[^1][0]) return curve[^1][1];
        for (int i = 1; i < curve.Length; i++)
        {
            if (temp > curve[i][0]) continue;
            int t0 = curve[i - 1][0], p0 = curve[i - 1][1], t1 = curve[i][0], p1 = curve[i][1];
            return p0 + (p1 - p0) * (temp - t0) / (t1 - t0);
        }
        return curve[^1][1];
    }

    /// <summary>Moves one point as far toward (temp, duty) as the rules allow and returns where it ended up.</summary>
    public static (int temp, int duty) MovePoint(int[][] curve, int index, int temp, int duty, int floor)
    {
        if (index < 0 || index >= curve.Length) return (0, 0);
        int minT = index == 0 ? MinTemp : curve[index - 1][0] + 1;
        int maxT = index == curve.Length - 1 ? MaxTemp : curve[index + 1][0] - 1;
        int minP = index == 0 ? floor : Math.Max(floor, curve[index - 1][1]);
        int maxP = index == curve.Length - 1 ? 100 : curve[index + 1][1];
        temp = Math.Clamp(temp, minT, Math.Max(minT, maxT));
        duty = index == curve.Length - 1 ? 100 : Math.Clamp(duty, minP, Math.Max(minP, maxP));
        curve[index][0] = temp; curve[index][1] = duty;
        return (temp, duty);
    }

    /// <summary>Selects the effective driving temperature from CPU/GPU according to source ("max", "cpu", "gpu").</summary>
    public static int SelectSourceTemp(string? source, int cpuTemp, int gpuTemp) => source switch
    {
        "cpu" => cpuTemp,
        "gpu" => gpuTemp > 0 ? gpuTemp : cpuTemp,
        _ => Math.Max(cpuTemp, gpuTemp),
    };

    /// <summary>
    /// Applies cooldown hysteresis (in C): rises immediately when temperature climbs,
    /// and only drops once temperature falls at least <paramref name="hysteresisC"/> below the latched peak.
    /// </summary>
    public static int ApplyHysteresis(int rawTemp, int latchedTemp, int hysteresisC)
    {
        int h = Math.Clamp(hysteresisC, 0, 8);
        if (latchedTemp <= 0 || h == 0) return rawTemp;
        if (rawTemp >= latchedTemp) return rawTemp;
        if (latchedTemp - rawTemp >= h) return rawTemp;
        return latchedTemp;
    }

    /// <summary>A valid curve made from whatever was stored: sorted, clamped, ascending, ending at 100 %.</summary>
    public static int[][] Repair(int[][]? curve, int floor)
    {
        var points = (curve ?? Array.Empty<int[]>()).Where(p => p is { Length: 2 })
            .Select(p => new[] { Math.Clamp(p[0], MinTemp, MaxTemp), Math.Clamp(p[1], floor, 100) })
            .OrderBy(p => p[0]).Take(MaxPoints).ToList();
        for (int i = 1; i < points.Count; i++)
        {
            if (points[i][0] <= points[i - 1][0]) points[i][0] = points[i - 1][0] + 1;
            if (points[i][1] < points[i - 1][1]) points[i][1] = points[i - 1][1];
        }
        points.RemoveAll(p => p[0] > MaxTemp);
        if (points.Count < MinPoints) return Defaults[1].Points.Select(p => (int[])p.Clone()).ToArray();
        points[^1][1] = 100;
        return points.ToArray();
    }
}

/// <summary>
/// Runs a fan profile: every tick it reads the CPU and GPU temperatures, takes each fan's duty from
/// its curve and asks the SafetyGuard for it (fast up, slow down, so the fans do not pump).
/// It never writes to the firmware itself: the guard owns the mode, the floor, the 90/80 C override
/// and the hand-back to Auto on exit.
/// </summary>
public sealed class FanCurveController : IDisposable
{
    public int StepUp { get; set; } = 25;    // % per tick when heating
    public int StepDown { get; set; } = 6;   // % per tick when cooling
    /// <summary>"max" (Max(CPU, GPU)), "cpu", or "gpu".</summary>
    public string Source { get; set; } = "max";
    /// <summary>Cooldown hysteresis in C (0..8).</summary>
    public int HysteresisC { get; set; } = 3;

    private readonly AcerWmi _wmi;
    private readonly SafetyGuard _guard;
    private readonly Timer _timer;
    private readonly object _sync = new();
    private FanProfileData _profile = FanCurve.DefaultProfiles()[1];
    private int _cpu = -1, _gpu = -1;
    private int _latchedCpuTemp, _latchedGpuTemp;
    private volatile bool _running;

    public FanCurveController(AcerWmi wmi, SafetyGuard guard, double intervalMs = 2000)
    {
        _wmi = wmi;
        _guard = guard;
        _timer = new Timer(intervalMs) { AutoReset = true };
        _timer.Elapsed += (_, _) => Tick();
    }

    public bool Running => _running;
    public FanProfileData Profile { get { lock (_sync) return _profile; } }
    /// <summary>What the curves ask for right now (after ramping); -1 before the first tick.</summary>
    public (int cpu, int gpu) Duty => (_cpu, _gpu);

    public void Use(FanProfileData profile) { lock (_sync) { _profile = profile; _cpu = _gpu = -1; _latchedCpuTemp = _latchedGpuTemp = 0; } ApplyNow(); }

    public void Start() { _cpu = _gpu = -1; _latchedCpuTemp = _latchedGpuTemp = 0; _running = true; _timer.Start(); ApplyNow(); }
    /// <summary>How long Stop waits for a tick that is mid-request before giving up on it.</summary>
    public int StopWaitMs { get; set; } = 1500;
    /// <summary>
    /// Stops asking for speeds. Waits (at most <see cref="StopWaitMs"/>) for a tick that is mid-request, then gives up on it:
    /// a firmware call that hangs would otherwise freeze the exit before the fans are handed back to Auto.
    /// </summary>
    public void Stop()
    {
        _running = false;   // a tick that starts from now on sees this inside its lock and does nothing
        _timer.Stop();
        if (Monitor.TryEnter(_sync, StopWaitMs)) Monitor.Exit(_sync);
    }
    public void ApplyNow() { if (_running) Tick(); }

    private void Tick()
    {
        if (!_running) return;
        int ct, gt;
        try { ct = _wmi.CpuTempC; gt = _wmi.GpuTempC; } catch { return; }   // the guard handles sensor failure
        lock (_sync)
        {
            if (!_running) return;
            int effCpu = FanCurve.SelectSourceTemp(Source, ct, gt);
            int effGpu = Source == "max" ? Math.Max(ct, gt) : Source == "cpu" ? ct : gt;
            _latchedCpuTemp = FanCurve.ApplyHysteresis(effCpu, _latchedCpuTemp, HysteresisC);
            _latchedGpuTemp = FanCurve.ApplyHysteresis(effGpu, _latchedGpuTemp, HysteresisC);
            _cpu = Ramp(_cpu, FanCurve.Target(_profile.Cpu, _latchedCpuTemp));
            _gpu = Ramp(_gpu, FanCurve.Target(_profile.Gpu, _latchedGpuTemp));
            // While the guard holds its safety Turbo this only records the wish; it does not lower the fans.
            try { _guard.RequestCustom(_cpu, _gpu); } catch { }
        }
    }

    private int Ramp(int cur, int target)
    {
        if (cur < 0) return target;
        if (target > cur) return Math.Min(target, cur + StepUp);
        if (target < cur) return Math.Max(target, cur - StepDown);
        return cur;
    }

    public void Dispose() { Stop(); _timer.Dispose(); }
}

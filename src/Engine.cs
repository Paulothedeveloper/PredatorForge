namespace PredatorForge;

/// <summary>Live snapshot for the UI.</summary>
public record Snapshot(
    int CpuTemp, int GpuTemp, int CpuFan, int GpuFan,
    int CpuLoad, int GpuLoad, int GpuClock, int GpuHotspot, int Battery,
    AcerWmi.Profile Profile, AcerWmi.FanMode CpuFanMode, AcerWmi.FanMode GpuFanMode,
    IReadOnlyList<AcerWmi.Profile> Supported, bool BrainOn, bool? BatteryLimiter, string CurvePreset, string Status);

/// <summary>
/// Single owner of all hardware objects + the poll loop. UI binds to <see cref="Latest"/>
/// and subscribes to <see cref="Updated"/>. Every write routes through SafetyGuard.
/// </summary>
public sealed class Engine : IDisposable
{
    private readonly AcerWmi _wmi;
    private readonly Sensors _sensors;
    private readonly SafetyGuard _guard;
    private readonly ThermalBrain _brain;
    private readonly BatteryHealth _battery;
    private readonly FanCurveController _fanCurve;
    private readonly Settings _settings;
    private readonly System.Timers.Timer _poll;
    private AcerWmi.FanMode _fanMode; // logical mode (Auto = our proportional curve)

    public Snapshot Latest { get; private set; }
    public event Action<Snapshot>? Updated;

    public Engine()
    {
        _wmi = new AcerWmi();
        _sensors = new Sensors();
        _guard = new SafetyGuard(_wmi, _sensors);
        _brain = new ThermalBrain(_guard);
        _battery = new BatteryHealth();
        _fanCurve = new FanCurveController(_wmi, _guard);
        _fanMode = _wmi.GetFanBehavior().cpu;
        _settings = Settings.Load();
        Latest = Read();
        _poll = new System.Timers.Timer(1500) { AutoReset = true };
        _poll.Elapsed += (_, _) => { try { Latest = Read(); Updated?.Invoke(Latest); } catch { } };
    }

    public void Start()
    {
        ApplySaved();
        _guard.Start();
        _poll.Start();
    }

    /// <summary>Restore the last saved setup on launch (so background/autostart keeps your config).</summary>
    private void ApplySaved()
    {
        try { SetProfile((AcerWmi.Profile)_settings.Profile); } catch { }
        try { _fanCurve.SetPreset(_settings.CurvePreset); } catch { }
        try
        {
            if (_settings.FanMode == "Custom") SetFanCustom(_settings.CpuFanPct, _settings.GpuFanPct);
            else SetFans(_settings.FanMode == "Turbo" ? AcerWmi.FanMode.Turbo : AcerWmi.FanMode.Auto);
        }
        catch { }
        try { if (_settings.BatteryLimiter) SetBatteryLimiter(true); } catch { }
        try { SetBrain(_settings.Brain); } catch { }
    }

    public IReadOnlyList<AcerWmi.Profile> Supported => _wmi.SupportedProfiles();

    private Snapshot Read()
    {
        var gpu = _sensors.ReadGpu();
        return new Snapshot(
            _wmi.CpuTempC, _wmi.GpuTempC, _wmi.CpuFanRpm, _wmi.GpuFanRpm,
            Metrics.CpuLoad(), gpu.Load, gpu.ClockMHz, gpu.Hotspot, Metrics.Battery(),
            _wmi.GetProfile(), _fanMode, _fanMode, _wmi.SupportedProfiles(),
            _brainOn, _battery.GetLimiter(), _fanCurve.Preset,
            _fanMode == AcerWmi.FanMode.Auto ? $"Ventoinha: curva {_fanCurve.Preset}" : "Manual");
    }

    /// <summary>Change the Auto-curve preset (Silencioso/Equilibrado/Resfriar); applies live.</summary>
    public void SetCurvePreset(string name)
    {
        _fanCurve.SetPreset(name);
        _settings.CurvePreset = name;
        _settings.Save();
        Refresh();
    }

    /// <summary>Full live sensor tree for the HWMonitor panel (lazy — só quando a aba abre).</summary>
    public List<SensorGroup> SensorTree() => _sensors.ReadAllGroups();

    public bool BatteryAvailable => _battery.Available;
    public void SetBatteryLimiter(bool on) { _battery.SetLimiter(on); _settings.BatteryLimiter = on; _settings.Save(); Refresh(); }

    // ---- control (UI calls these) ----
    public void SetProfile(AcerWmi.Profile p) { _guard.SetProfile(p); _settings.Profile = (int)p; _settings.Save(); Refresh(); }
    /// <summary>Auto = our proportional curve (not the weak OEM auto). Turbo = firmware max.</summary>
    public void SetFans(AcerWmi.FanMode m)
    {
        _fanCurve.Stop();
        if (m == AcerWmi.FanMode.Auto) _fanCurve.Start();
        else _guard.SetFanBehavior(m, m);
        _fanMode = m;
        _settings.FanMode = m == AcerWmi.FanMode.Auto ? "Auto" : m == AcerWmi.FanMode.Turbo ? "Turbo" : "Custom";
        _settings.Save();
        Refresh();
    }

    /// <summary>Manual fixed duties.</summary>
    public void SetFanCustom(int cpuPct, int gpuPct)
    {
        _fanCurve.Stop();
        _guard.SetFanBehavior(AcerWmi.FanMode.Custom, AcerWmi.FanMode.Custom);
        _guard.SetFanSpeed(AcerWmi.FANID_CPU, cpuPct);
        _guard.SetFanSpeed(AcerWmi.FANID_GPU, gpuPct);
        _fanMode = AcerWmi.FanMode.Custom;
        _settings.FanMode = "Custom";
        _settings.CpuFanPct = cpuPct;
        _settings.GpuFanPct = gpuPct;
        _settings.Save();
        Refresh();
    }

    private bool _brainOn;
    public void SetBrain(bool on)
    {
        _brainOn = on;
        if (on) _brain.Start(); else _brain.Stop();
        _settings.Brain = on; _settings.Save();
        Refresh();
    }

    private void Refresh() { try { Latest = Read(); Updated?.Invoke(Latest); } catch { } }

    public void Dispose()
    {
        _poll.Dispose();
        _fanCurve.Dispose();
        _brain.Dispose();
        _guard.Dispose();
        _battery.Dispose();
        _sensors.Dispose();
        _wmi.Dispose();
    }
}

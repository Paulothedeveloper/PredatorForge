namespace PredatorForge;

/// <summary>Live snapshot for the UI.</summary>
public record Snapshot(
    int CpuTemp, int GpuTemp, int CpuFan, int GpuFan,
    int CpuLoad, int GpuLoad, int GpuClock, int GpuHotspot, int Battery,
    AcerWmi.Profile Profile, AcerWmi.FanMode CpuFanMode, AcerWmi.FanMode GpuFanMode,
    IReadOnlyList<AcerWmi.Profile> Supported, bool BrainOn, bool? BatteryLimiter, string CurvePreset, string Status);

/// <summary>
/// Single owner of all hardware objects + the poll loop. UI binds to <see cref="Latest"/>
/// and subscribes to <see cref="Updated"/>. Controle Acer é OPCIONAL: se o firmware não existir
/// (outro modelo / não-Acer), o app roda em modo MONITOR (Sensores + Sistema continuam), só os
/// controles ficam inertes (ControlAvailable=false). Assim serve "qualquer PC dessa linha".
/// </summary>
public sealed class Engine : IDisposable
{
    private readonly Sensors _sensors;
    private readonly Settings _settings;
    private readonly System.Timers.Timer _poll;
    private readonly AcerWmi? _wmi;
    private readonly SafetyGuard? _guard;
    private readonly ThermalBrain? _brain;
    private readonly BatteryHealth? _battery;
    private readonly FanCurveController? _fanCurve;
    private bool _brainOn;
    private int _polls;
    private bool _disposed;
    private readonly object _disposeLock = new();

    public bool ControlAvailable { get; }
    public Snapshot Latest { get; private set; }
    public event Action<Snapshot>? Updated;

    public Engine()
    {
        _sensors = new Sensors();
        _settings = Settings.Load();

        try
        {
            _wmi = new AcerWmi();
            _guard = new SafetyGuard(_wmi, _sensors);
            _brain = new ThermalBrain(_guard);
            _fanCurve = new FanCurveController(_wmi, _guard);
            ControlAvailable = true;
        }
        catch { ControlAvailable = false; }   // sem firmware Acer → modo monitor

        try { _battery = new BatteryHealth(); } catch { _battery = null; }

        Latest = Read();
        _poll = new System.Timers.Timer(1500) { AutoReset = true };
        _poll.Elapsed += (_, _) =>
        {
            try { Latest = Read(); Updated?.Invoke(Latest); } catch { }
            if (++_polls % 4 == 0) ClosePredatorSense();   // it relaunches at logon and from the Predator key
        };
    }

    public void Start()
    {
        if (ControlAvailable)
        {
            ClosePredatorSense();
            try { _guard!.RecoverOnStart(); } catch { }
            // Killed last time with pinned fan speeds? Don't put them back unattended.
            if (!_settings.CleanExit && _settings.FanMode == "Custom") _settings.FanMode = "Auto";
            _settings.CleanExit = false; _settings.Save();
            ApplySaved();
            _guard!.Start();
        }
        _poll.Start();
    }

    /// <summary>
    /// PredatorSense writes the same profile and fan settings; with both open the last writer wins.
    /// Only its window processes are closed. The Acer services stay: sensors and keyboard light need them.
    /// </summary>
    private void ClosePredatorSense()
    {
        if (!ControlAvailable || !_settings.ClosePredatorSense) return;
        try
        {
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("PredatorSense"))
                using (p) { try { p.Kill(); } catch { } }
        }
        catch { }
    }

    private void ApplySaved()
    {
        try { SetProfile((AcerWmi.Profile)_settings.Profile); } catch { }
        try { _fanCurve!.SetPreset(_settings.CurvePreset); } catch { }
        try
        {
            if (_settings.FanMode == "Custom") SetFanCustom(_settings.CpuFanPct, _settings.GpuFanPct);
            else SetFans(_settings.FanMode == "Turbo" ? AcerWmi.FanMode.Turbo : AcerWmi.FanMode.Auto);
        }
        catch { }
        try { if (_settings.BatteryLimiter) SetBatteryLimiter(true); } catch { }
        try { SetBrain(_settings.Brain); } catch { }
    }

    private AcerWmi.FanMode FanModeNow => _guard?.Requested ?? AcerWmi.FanMode.Auto;

    public IReadOnlyList<AcerWmi.Profile> Supported => _wmi?.SupportedProfiles() ?? new List<AcerWmi.Profile>();

    private Snapshot Read()
    {
        var gpu = _sensors.ReadGpu();
        int cpuT, gpuT, cpuFan, gpuFan;
        AcerWmi.Profile profile = AcerWmi.Profile.Balanced;
        IReadOnlyList<AcerWmi.Profile> supported;
        string status;

        if (ControlAvailable)
        {
            cpuT = _wmi!.CpuTempC; gpuT = _wmi.GpuTempC; cpuFan = _wmi.CpuFanRpm; gpuFan = _wmi.GpuFanRpm;
            profile = _wmi.GetProfile(); supported = _wmi.SupportedProfiles();
            status = _guard!.Panicked ? "Ventoinha: Turbo de segurança (volta ao escolhido ao esfriar)"
                   : FanModeNow == AcerWmi.FanMode.Auto ? "Ventoinha: Automático (segue o perfil)"
                   : FanModeNow == AcerWmi.FanMode.Turbo ? "Ventoinha: Turbo" : "Ventoinha: Personalizado";
        }
        else
        {
            var r = _sensors.Read();   // fallback de temperatura via LHM/thermal zone
            cpuT = (int)(r.CpuTemp ?? 0); gpuT = (int)(r.GpuTemp ?? gpu.Hotspot); cpuFan = 0; gpuFan = 0;
            supported = new List<AcerWmi.Profile>();
            status = "Modo monitor (controle Acer indisponível neste PC)";
        }

        return new Snapshot(
            cpuT, gpuT, cpuFan, gpuFan,
            Metrics.CpuLoad(), gpu.Load, gpu.ClockMHz, gpu.Hotspot, Metrics.Battery(),
            profile, FanModeNow, FanModeNow, supported,
            _brainOn, _battery?.GetLimiter(), _fanCurve?.Preset ?? "Equilibrado", status);
    }

    /// <summary>Full live sensor tree for the HWMonitor panel (always — monitor mode too).</summary>
    public List<SensorGroup> SensorTree() => _sensors.ReadAllGroups();

    public bool BatteryAvailable => _battery?.Available ?? false;

    // ---- control (UI calls these) — no-op em modo monitor ----
    public void SetProfile(AcerWmi.Profile p)
    {
        if (!ControlAvailable) return;
        _guard!.SetProfile(p); _settings.Profile = (int)p; _settings.Save(); Refresh();
    }

    public void SetCurvePreset(string name)
    {
        if (!ControlAvailable) return;
        _fanCurve!.SetPreset(name); _settings.CurvePreset = name; _settings.Save(); Refresh();
    }

    /// <summary>Curve points (temp,duty) for the graphical editor.</summary>
    public (int t, int pct)[] CurvePoints => _fanCurve?.Curve ?? System.Array.Empty<(int, int)>();
    public void SetCurvePointDuty(int index, int pct) { if (ControlAvailable) { _fanCurve!.SetPointDuty(index, pct); Refresh(); } }

    /// <summary>
    /// Auto = Auto NATIVO do firmware (o mais quieto; respeita o perfil térmico). Turbo = firmware max.
    /// MEDIDO no PHN16-72: o firmware impõe piso de ~4100 rpm; SetFanSpeed custom só SOBE do piso,
    /// nunca baixa — então a curva própria deixava MAIS alto que o Auto. O ruído se controla pelo PERFIL.
    /// </summary>
    public void SetFans(AcerWmi.FanMode m)
    {
        if (!ControlAvailable) return;
        _fanCurve!.Stop();
        if (m == AcerWmi.FanMode.Turbo) _guard!.RequestTurbo(); else _guard!.RequestAuto();   // firmware nativo
        _settings.FanMode = m == AcerWmi.FanMode.Auto ? "Auto" : m == AcerWmi.FanMode.Turbo ? "Turbo" : "Custom";
        _settings.Save();
        Refresh();
    }

    public void SetFanCustom(int cpuPct, int gpuPct)
    {
        if (!ControlAvailable) return;
        _fanCurve!.Stop();
        _guard!.RequestCustom(cpuPct, gpuPct);
        _settings.FanMode = "Custom"; _settings.CpuFanPct = cpuPct; _settings.GpuFanPct = gpuPct;
        _settings.Save();
        Refresh();
    }

    public void SetBrain(bool on)
    {
        if (!ControlAvailable || _brain == null) return;
        _brainOn = on;
        if (on) _brain.Start(); else _brain.Stop();
        _settings.Brain = on; _settings.Save();
        Refresh();
    }

    public void SetBatteryLimiter(bool on)
    {
        if (_battery == null || !_battery.Available) return;
        _battery.SetLimiter(on); _settings.BatteryLimiter = on; _settings.Save(); Refresh();
    }

    /// <summary>Close PredatorSense's windows while this app is in control (its services always stay).</summary>
    public bool ClosePredatorSenseOn
    {
        get => _settings.ClosePredatorSense;
        set { _settings.ClosePredatorSense = value; _settings.Save(); }
    }

    // ---- keyboard light (4 zones). Not a fan write, so it does not go through the guard. ----
    public KbLightState? ReadKeyboard()
    {
        if (_wmi == null) return null;
        try { return KbZones.Read(_wmi, (AcerWmi.KbMode)_settings.KbMode); } catch { return null; }
    }

    /// <summary>Null = applied and confirmed by read-back; otherwise the reason.</summary>
    public string? ApplyKeyboard(KbLightState s)
    {
        if (_wmi == null) return "controle Acer indisponível neste PC";
        try
        {
            var problem = KbZones.Apply(_wmi, s, out bool modeAccepted);
            // The keyboard is running this mode even if a read-back field did not match.
            if (modeAccepted) { _settings.KbMode = (int)s.Mode; _settings.Save(); }
            return problem;
        }
        catch (Exception e) { return e.Message; }
    }

    private void Refresh() { try { Latest = Read(); Updated?.Invoke(Latest); } catch { } }

    /// <summary>Stops everything and hands the fans back to firmware Auto. Safe to call more than once.</summary>
    public void Dispose()
    {
        // Held for the whole body: a second caller (another exit hook) waits until the fans are released.
        lock (_disposeLock)
        {
            if (_disposed) return;
            _disposed = true;
            DisposeLocked();
        }
    }

    private void DisposeLocked()
    {
        _poll.Dispose();
        _fanCurve?.Dispose();
        _brain?.Dispose();
        _guard?.Stop();
        bool released = true;
        try { released = _guard?.Release() ?? true; } catch { released = false; }
        if (released) { _settings.CleanExit = true; _settings.Save(); }   // otherwise the next start recovers
        _guard?.Dispose();
        _battery?.Dispose();
        _sensors.Dispose();
        _wmi?.Dispose();
    }
}

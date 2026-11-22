namespace PredatorForge;

/// <summary>Live snapshot for the UI.</summary>
public record Snapshot(
    int CpuTemp, int GpuTemp, int CpuFan, int GpuFan,
    int CpuLoad, int GpuLoad, int GpuClock, int GpuHotspot, int Battery,
    AcerWmi.Profile Profile, AcerWmi.FanMode CpuFanMode, AcerWmi.FanMode GpuFanMode,
    IReadOnlyList<AcerWmi.Profile> Supported, bool BrainOn, bool? BatteryLimiter, string CurvePreset, string Status)
{
    /// <summary>"Auto", "Turbo", "Custom" (fixed %) or "Curve" (a fan profile is running).</summary>
    public string FanKind { get; init; } = "Auto";
    /// <summary>The guard forced Turbo because of temperature and still holds it.</summary>
    public bool Panicked { get; init; }
    /// <summary>False when the Acer firmware interface is missing (monitor mode).</summary>
    public bool Control { get; init; } = true;
    /// <summary>Duty each fan is being asked for in Custom/Curve (0 otherwise).</summary>
    public int CpuDuty { get; init; }
    public int GpuDuty { get; init; }
    /// <summary>Last write the firmware refused ("" = none), for the screen to show as an error state.</summary>
    public string WriteError { get; init; } = "";
}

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
    private readonly ZoneStreamer _light;
    private bool _brainOn;
    private int _polls;
    private bool _disposed;
    private string _writeError = "";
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
        _light = new ZoneStreamer(_wmi == null ? null : WriteZones);
        RepairFanProfiles();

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
            // Killed last time with the app driving the fans? Don't put that back unattended.
            if (!_settings.CleanExit && _settings.FanMode is "Custom" or "Curve") _settings.FanMode = "Auto";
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
        try
        {
            if (_settings.FanMode == "Custom") SetFanCustom(_settings.CpuFanPct, _settings.GpuFanPct);
            else if (_settings.FanMode == "Curve") SelectFanProfile(_settings.FanProfile);
            else SetFans(_settings.FanMode == "Turbo" ? AcerWmi.FanMode.Turbo : AcerWmi.FanMode.Auto);
        }
        catch { }
        try { if (_settings.BatteryLimiter) SetBatteryLimiter(true); } catch { }
        try { SetBrain(_settings.Brain); } catch { }
        // The keyboard keeps a fixed colour or its own effect by itself; an effect played by this app needs restarting.
        try { if (_settings.Light.Kind == "fx") ApplyLight(_settings.Light); } catch { }
    }

    private AcerWmi.FanMode FanModeNow => _guard?.Requested ?? AcerWmi.FanMode.Auto;
    private string FanKindNow => FanModeNow == AcerWmi.FanMode.Custom ? (_fanCurve?.Running == true ? "Curve" : "Custom") : FanModeNow.ToString();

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
                   : FanKindNow == "Auto" ? "Ventoinha: Automático (segue o perfil)"
                   : FanKindNow == "Turbo" ? "Ventoinha: Máximo"
                   : FanKindNow == "Curve" ? $"Ventoinha: curva {_settings.FanProfile}" : "Ventoinha: Personalizado";
        }
        else
        {
            var r = _sensors.Read();   // fallback de temperatura via LHM/thermal zone
            cpuT = (int)(r.CpuTemp ?? 0); gpuT = (int)(r.GpuTemp ?? gpu.Hotspot); cpuFan = 0; gpuFan = 0;
            supported = new List<AcerWmi.Profile>();
            status = "Modo monitor (controle Acer indisponível neste PC)";
        }

        bool driving = FanModeNow == AcerWmi.FanMode.Custom;
        return new Snapshot(
            cpuT, gpuT, cpuFan, gpuFan,
            Metrics.CpuLoad(), gpu.Load, gpu.ClockMHz, gpu.Hotspot, Metrics.Battery(),
            profile, FanModeNow, FanModeNow, supported,
            _brainOn, _battery?.GetLimiter(), _settings.FanProfile, status)
        {
            FanKind = FanKindNow, Panicked = _guard?.Panicked ?? false, Control = ControlAvailable,
            CpuDuty = driving ? _guard!.CpuPercent : 0, GpuDuty = driving ? _guard!.GpuPercent : 0, WriteError = _writeError,
        };
    }

    /// <summary>Full live sensor tree for the HWMonitor panel (always — monitor mode too).</summary>
    public List<SensorGroup> SensorTree() => _sensors.ReadAllGroups();

    public bool BatteryAvailable => _battery?.Available ?? false;

    /// <summary>Set when prefs.json could not be read: this session runs on defaults and saves nothing, so the file is not lost.</summary>
    public string? SettingsProblem => _settings.LoadProblem;

    // ---- control (UI calls these) — no-op em modo monitor ----

    /// <summary>Runs a firmware write; a refusal is kept for the screen instead of being swallowed.</summary>
    private void Write(string what, Action write)
    {
        try { write(); _writeError = ""; }
        catch (Exception e) { _writeError = $"{what}: {e.Message}"; }
    }

    public void SetProfile(AcerWmi.Profile p)
    {
        if (!ControlAvailable) return;
        Write("Perfil recusado pelo firmware", () => _guard!.SetProfile(p));
        if (_writeError == "") { _settings.Profile = (int)p; _settings.Save(); }
        Refresh();
    }

    /// <summary>
    /// Auto = Auto NATIVO do firmware (o mais quieto; respeita o perfil térmico). Turbo = firmware max.
    /// MEDIDO no PHN16-72: o firmware impõe piso de ~4100 rpm; SetFanSpeed custom só SOBE do piso,
    /// nunca baixa — então a curva própria deixava MAIS alto que o Auto. O ruído se controla pelo PERFIL.
    /// </summary>
    public void SetFans(AcerWmi.FanMode m)
    {
        if (!ControlAvailable) return;
        _fanCurve!.Stop();
        Write("Modo da ventoinha recusado pelo firmware", () => { if (m == AcerWmi.FanMode.Turbo) _guard!.RequestTurbo(); else _guard!.RequestAuto(); });
        _settings.FanMode = m == AcerWmi.FanMode.Auto ? "Auto" : m == AcerWmi.FanMode.Turbo ? "Turbo" : "Custom";
        _settings.Save();
        Refresh();
    }

    public void SetFanCustom(int cpuPct, int gpuPct)
    {
        if (!ControlAvailable) return;
        _fanCurve!.Stop();
        Write("Velocidade recusada pelo firmware", () => _guard!.RequestCustom(cpuPct, gpuPct));
        _settings.FanMode = "Custom"; _settings.CpuFanPct = cpuPct; _settings.GpuFanPct = gpuPct;
        _settings.Save();
        Refresh();
    }

    // ---- fan profiles (curves). Every write still goes through the guard. ----

    /// <summary>Lowest duty the guard lets through; curves cannot go below it.</summary>
    public int FanFloor => _guard?.FloorPercent ?? 25;
    /// <summary>Temperature at which the guard takes over with Turbo, and the one where it hands back.</summary>
    public (int critical, int recover) GuardTemps => ((int)(_guard?.CriticalTemp ?? 90f), (int)(_guard?.RecoverTemp ?? 80f));

    public IReadOnlyList<FanProfileData> FanProfiles => _settings.FanProfiles;
    public string ActiveFanProfile => _settings.FanProfile;
    public FanProfileData? FindFanProfile(string name) => _settings.FanProfiles.FirstOrDefault(p => p.Name == name);

    private void RepairFanProfiles()
    {
        int floor = FanFloor;
        if (_settings.FanProfiles.Count == 0) _settings.FanProfiles = FanCurve.DefaultProfiles();
        foreach (var p in _settings.FanProfiles) { p.Cpu = FanCurve.Repair(p.Cpu, floor); p.Gpu = FanCurve.Repair(p.Gpu, floor); }
        if (FindFanProfile(_settings.FanProfile) == null) _settings.FanProfile = _settings.FanProfiles[0].Name;
    }

    /// <summary>Starts running a profile's curves (fan mode becomes "Curve").</summary>
    public void SelectFanProfile(string name)
    {
        var p = FindFanProfile(name);
        if (p == null) return;
        _settings.FanProfile = p.Name; _settings.FanMode = "Curve"; _settings.Save();
        if (ControlAvailable) { _fanCurve!.Use(p); _fanCurve.Start(); }
        Refresh();
    }

    /// <summary>Moves a curve point within the safety rules; returns where it ended up. fan: "cpu" or "gpu".</summary>
    public (int temp, int duty) MoveFanPoint(string profile, string fan, int index, int temp, int duty)
    {
        var p = FindFanProfile(profile);
        if (p == null) return (0, 0);
        // Copy, move, then swap the reference: the curve controller reads these arrays from its own thread and
        // must never see a point half moved (new temperature with the old duty).
        var copy = (fan == "gpu" ? p.Gpu : p.Cpu).Select(q => (int[])q.Clone()).ToArray();
        var r = FanCurve.MovePoint(copy, index, temp, duty, FanFloor);
        if (fan == "gpu") p.Gpu = copy; else p.Cpu = copy;
        _settings.Save();
        if (_fanCurve?.Running == true && _settings.FanProfile == p.Name) _fanCurve.Use(p);
        return r;
    }

    /// <summary>Null on success, otherwise why not (shown to the user).</summary>
    public string? CreateFanProfile(string name, string copyFrom)
    {
        name = name.Trim();
        if (name.Length is 0 or > 24) return "O nome precisa ter de 1 a 24 caracteres.";
        if (FindFanProfile(name) != null) return "Já existe um perfil com esse nome.";
        if (_settings.FanProfiles.Count >= 12) return "Limite de 12 perfis: apague um para criar outro.";
        var source = FindFanProfile(copyFrom) ?? _settings.FanProfiles[0];
        var clone = source.Clone(name);
        _settings.Edit(x => x.FanProfiles.Add(clone));
        _settings.Save();
        return null;
    }

    public string? RenameFanProfile(string name, string newName)
    {
        newName = newName.Trim();
        var p = FindFanProfile(name);
        if (p == null) return "Perfil não encontrado.";
        if (p.BuiltIn) return "Perfis de fábrica não mudam de nome; duplique para ter um seu.";
        if (newName.Length is 0 or > 24) return "O nome precisa ter de 1 a 24 caracteres.";
        if (newName != name && FindFanProfile(newName) != null) return "Já existe um perfil com esse nome.";
        if (_settings.FanProfile == name) _settings.FanProfile = newName;
        p.Name = newName; _settings.Save();
        return null;
    }

    public string? DeleteFanProfile(string name)
    {
        var p = FindFanProfile(name);
        if (p == null) return "Perfil não encontrado.";
        if (p.BuiltIn) return "Perfis de fábrica não são apagados; use Restaurar para desfazer mudanças.";
        bool wasActive = _settings.FanProfile == name;
        _settings.Edit(x => x.FanProfiles.Remove(p));
        if (wasActive)
        {
            _settings.FanProfile = _settings.FanProfiles[0].Name;
            if (_settings.FanMode == "Curve") { SetFans(AcerWmi.FanMode.Auto); return null; }   // its curve was running: back to Auto
        }
        _settings.Save();
        return null;
    }

    /// <summary>Puts a factory profile back to its shipped curves (a user profile is left alone).</summary>
    public void RestoreFanProfile(string name)
    {
        var p = FindFanProfile(name);
        var factory = FanCurve.DefaultProfiles().FirstOrDefault(d => d.Name == name);
        if (p == null || factory == null) return;
        p.Cpu = factory.Cpu; p.Gpu = factory.Gpu; _settings.Save();
        if (_fanCurve?.Running == true && _settings.FanProfile == name) _fanCurve.Use(p);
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

    public bool KeyboardAvailable => _wmi != null;
    public LightConfig Light => _settings.Light;
    public IReadOnlyList<LightPreset> LightPresets => _settings.LightPresets;
    /// <summary>The colours of the frame being played (software effects), for the on-screen keyboard.</summary>
    public Rgb[] LightFrame() => _light.Latest();
    public bool LightPlaying => _light.Playing;
    public string LightStatus => _light.Status;

    public KbLightState? ReadKeyboard()
    {
        if (_wmi == null) return null;
        try { return KbZones.Read(_wmi, AcerWmi.KbMode.Static); } catch { return null; }
    }

    private bool WriteZones(Rgb[] zones)
    {
        if (_wmi == null) return false;
        for (int z = 0; z < zones.Length; z++) _wmi.SetZoneColor(z, zones[z].R, zones[z].G, zones[z].B);
        _wmi.SetKbBacklight(KbZones.StaticBacklight(_settings.Light.Brightness));
        return true;
    }

    /// <summary>
    /// Applies a lighting choice. Null = done and, where the firmware can tell, confirmed by read-back;
    /// otherwise the reason. Fixed colours and the keyboard's own effects stay on by themselves;
    /// "fx" effects are played by this app and stop when it closes (the last frame stays).
    /// </summary>
    public string? ApplyLight(LightConfig c)
    {
        if (!c.IsValid()) return "cor inválida";
        string? problem = null;
        if (_wmi != null)
        {
            try
            {
                if (c.Kind == "fx")
                {
                    var fx = c.Id == SequenceFx.FxId
                        ? new SequenceFx(_settings.Read(x => x.LightPresets.Where(p => p.Config.Kind == "static").Select(p => p.Config.Zones).ToList()))
                        : ZoneFx.Create(c.Id);
                    if (fx == null) return "efeito desconhecido";
                    if (fx is SequenceFx { FrameCount: < 2 }) return "salve pelo menos dois presets de cor fixa para montar a sequência";
                    var overlay = c.Overlay.Length > 0 && !fx.UsesKeys ? ZoneFx.Create(c.Overlay) : null;
                    var previous = _settings.Light;
                    _settings.Light = c.Clone();   // WriteZones reads the brightness from here, so it is set before the first frame...
                    try
                    {
                        _wmi.ShowStaticZones((byte)Math.Clamp(c.Brightness, 0, 100));
                        _light.Play(fx, overlay is { WorksAsOverlay: true } ? overlay : null,
                            new FxSettings { Color = Rgb.Parse(c.Color1), Color2 = Rgb.Parse(c.Color2), AutoColor = c.AutoColor, Speed = c.FxSpeed });
                    }
                    catch { _settings.Light = previous; throw; }   // ...and goes back if the keyboard refused, so a failed effect is never saved as the current one
                }
                else
                {
                    _light.Stop();
                    var mode = c.Kind == "builtin" && Enum.TryParse<AcerWmi.KbMode>(c.Id, out var m) ? m : AcerWmi.KbMode.Static;
                    problem = KbZones.Apply(_wmi, new KbLightState(c.Zones, mode, c.KbSpeed, c.Direction, c.Brightness), out _, c.Color1);
                }
            }
            catch (Exception e) { return e.Message; }
        }
        else return "controle Acer indisponível neste PC";
        _settings.Light = c.Clone(); _settings.Save();
        return problem;
    }

    /// <summary>Saves (or replaces) a named preset. Null on success.</summary>
    public string? SaveLightPreset(string name, LightConfig c)
    {
        name = name.Trim();
        if (name.Length is 0 or > 24) return "O nome precisa ter de 1 a 24 caracteres.";
        if (!c.IsValid()) return "cor inválida";
        string? refused = _settings.Read(x =>
        {
            var existing = x.LightPresets.FirstOrDefault(p => p.Name == name);
            if (existing != null) existing.Config = c.Clone();
            else if (x.LightPresets.Count >= 24) return "Limite de 24 presets: apague um para salvar outro.";
            else x.LightPresets.Add(new LightPreset { Name = name, Config = c.Clone() });
            return null;
        });
        if (refused != null) return refused;
        _settings.Save();
        return null;
    }

    public void DeleteLightPreset(string name)
    {
        _settings.Edit(x => x.LightPresets.RemoveAll(p => p.Name == name));
        _settings.Save();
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
        // The fans first. Each step is isolated: an exception or a slow step must never keep the Release() from running.
        void Step(Action a) { try { a(); } catch { } }
        Step(() => _poll.Dispose());
        Step(() => _fanCurve?.Dispose());   // waits at most FanCurveController.StopWaitMs for a tick stuck in the firmware
        Step(() => _brain?.Dispose());
        Step(() => _guard?.Stop());
        bool released = true;
        try { released = _guard?.Release() ?? true; } catch { released = false; }
        if (released) { _settings.CleanExit = true; _settings.Save(); }   // otherwise the next start recovers
        Step(() => _light.Dispose());       // up to 2 s of waiting: after the fans are back
        Step(() => _guard?.Dispose());
        Step(() => _battery?.Dispose());
        Step(() => _sensors.Dispose());
        Step(() => _wmi?.Dispose());
    }
}

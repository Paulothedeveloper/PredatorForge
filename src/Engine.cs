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
    /// <summary>True when no CPU temperature reading was available (neither WMI nor LHM/ACPI).</summary>
    public bool CpuTempMissing { get; init; }
    /// <summary>Read-only GPU throttle/limit reason reported by LHM ("" when none active).</summary>
    public string GpuLimit { get; init; } = "";
    public double RamUsedGb { get; init; }
    public double RamTotalGb { get; init; }
    public int RamPct { get; init; }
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
    private readonly FpsMonitor _fps = new();
    private bool _brainOn;
    private int _polls;
    private bool _disposed;
    private string _writeError = "";
    private readonly object _disposeLock = new();

    public bool ControlAvailable { get; }
    public Snapshot Latest { get; private set; }
    public event Action<Snapshot>? Updated;

    public Engine(Settings? settings = null)
    {
        StartupTrace.Mark("Engine: Sensors begin");
        _sensors = new Sensors();
        StartupTrace.Mark("Engine: Sensors done");
        _settings = settings ?? Settings.Load();
        StartupTrace.Mark("Engine: settings loaded");

        try
        {
            _wmi = new AcerWmi();
            _guard = new SafetyGuard(_wmi, _sensors);
            _brain = new ThermalBrain(_guard) { RulesProvider = () => _settings.Read(x => x.AppProfileRules.ToList()) };
            ApplyBrainSettings();
            _fanCurve = new FanCurveController(_wmi, _guard)
            {
                Source = _settings.FanCurveSource,
                HysteresisC = _settings.FanHysteresisC,
            };
            ControlAvailable = true;
        }
        catch { ControlAvailable = false; }   // sem firmware Acer → modo monitor

        StartupTrace.Mark("Engine: Acer WMI + guard done");
        try { _battery = new BatteryHealth(); } catch { _battery = null; }
        StartupTrace.Mark("Engine: battery done");
        _light = new ZoneStreamer(_wmi == null ? null : WriteZones);
        RepairFanProfiles();

        StartupTrace.Mark("Engine: first Read begin");
        Latest = Read();
        StartupTrace.Mark("Engine: first Read done");
        _poll = new System.Timers.Timer(1500) { AutoReset = true };
        _poll.Elapsed += (_, _) =>
        {
            try { Latest = Read(); Updated?.Invoke(Latest); } catch { }
            if (++_polls % 4 == 0) ClosePredatorSense();   // it relaunches at logon and from the Predator key
            if (++_ruleTick % 2 == 0) { try { EvaluateLightRules(); } catch { } }
        };
    }

    public void Start()
    {
        StartupTrace.Mark("Engine.Start begin");
        if (ControlAvailable)
        {
            ClosePredatorSense();
            StartupTrace.Mark("Start: ClosePredatorSense done");
            try { _guard!.RecoverOnStart(); } catch { }
            StartupTrace.Mark("Start: RecoverOnStart done");
            // Killed last time with the app driving the fans? Don't put that back unattended.
            if (!_settings.CleanExit && _settings.FanMode is "Custom" or "Curve") _settings.FanMode = "Auto";
            _settings.CleanExit = false; _settings.Save();
            ApplySaved();
            StartupTrace.Mark("Start: ApplySaved done");
            _guard!.Start();
        }
        _poll.Start();
        StartupTrace.Mark("Engine.Start done");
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
            else SetFans(_settings.FanMode == Loc.T("eng.turbo") ? AcerWmi.FanMode.Turbo : AcerWmi.FanMode.Auto);
        }
        catch { }
        try { if (_settings.BatteryLimiter) SetBatteryLimiter(true); } catch { }
        try { SetBrain(_settings.Brain); } catch { }
        // The keyboard keeps a fixed colour or its own effect by itself; an effect played by this app needs restarting.
        // Also fixed colours and the keyboard's own effects when "apply at start" is on: something may have changed them while this app was closed.
        try { if (_settings.StartupShow && _settings.LightOutput) PlayStartupShow(); else if (_settings.Light.Kind == "fx" || _settings.LightOnStart) ApplyLight(_settings.Light); } catch { }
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
            status = _guard!.Panicked ? Loc.T("eng.ventoinha_turbo_de_seguranca_volta")
                   : FanKindNow == "Auto" ? Loc.T("eng.ventoinha_automatico_segue_o_perfil")
                   : FanKindNow == Loc.T("eng.turbo") ? Loc.T("eng.ventoinha_maximo")
                   : FanKindNow == "Curve" ? Loc.T("eng.ventoinha_curva", (object)(_settings.FanProfile)) : Loc.T("eng.ventoinha_personalizado");
        }
        else
        {
            var r = _sensors.Read();   // fallback de temperatura via LHM/thermal zone
            cpuT = (int)(r.CpuTemp ?? 0); gpuT = (int)(r.GpuTemp ?? gpu.Hotspot); cpuFan = 0; gpuFan = 0;
            supported = new List<AcerWmi.Profile>();
            status = Loc.T("eng.modo_monitor_controle_acer_indisponivel");
        }

        bool driving = FanModeNow == AcerWmi.FanMode.Custom;
        var ram = Metrics.RamUsage();
        return new Snapshot(
            cpuT, gpuT, cpuFan, gpuFan,
            Metrics.CpuLoad(), gpu.Load, gpu.ClockMHz, gpu.Hotspot, Metrics.Battery(),
            profile, FanModeNow, FanModeNow, supported,
            _brainOn, _battery?.GetLimiter(), _settings.FanProfile, status)
        {
            FanKind = FanKindNow, Panicked = _guard?.Panicked ?? false, Control = ControlAvailable,
            CpuDuty = driving ? _guard!.CpuPercent : 0, GpuDuty = driving ? _guard!.GpuPercent : 0, WriteError = _writeError,
            CpuTempMissing = cpuT <= 0, GpuLimit = gpu.ThrottleReason,
            RamUsedGb = ram.usedGb, RamTotalGb = ram.totalGb, RamPct = ram.pct,
        };
    }

    /// <summary>Full live sensor tree for the HWMonitor panel (always — monitor mode too).</summary>
    public List<SensorGroup> SensorTree() => _sensors.ReadAllGroups();

    /// <summary>Resets recorded Min/Max values on all sensors (HWMonitor-style).</summary>
    public void ResetSensorsMinMax() => _sensors.ResetMinMax();

    public string FanCurveSource => _settings.FanCurveSource;
    public int FanHysteresisC => _settings.FanHysteresisC;
    public void UpdateFanCurveTuning(string source, int hysteresisC)
    {
        _settings.FanCurveSource = source is "cpu" or "gpu" ? source : "max";
        _settings.FanHysteresisC = Math.Clamp(hysteresisC, 0, 8);
        if (_fanCurve != null)
        {
            _fanCurve.Source = _settings.FanCurveSource;
            _fanCurve.HysteresisC = _settings.FanHysteresisC;
        }
        _settings.Save();
    }

    public bool HudVisible { get => _settings.HudVisible; set { _settings.HudVisible = value; _settings.Save(); } }
    public string HudLayout { get => _settings.HudLayout; set { _settings.HudLayout = value is "compact" ? "compact" : "pro"; _settings.Save(); } }
    public bool HudClickThrough { get => _settings.HudClickThrough; set { _settings.HudClickThrough = value; _settings.Save(); } }
    public int HudOpacity { get => _settings.HudOpacity; set { _settings.HudOpacity = Math.Clamp(value, 45, 100); _settings.Save(); } }
    public bool HudShowFps { get => _settings.HudShowFps; set { _settings.HudShowFps = value; _settings.Save(); } }
    public bool HudShowGraph { get => _settings.HudShowGraph; set { _settings.HudShowGraph = value; _settings.Save(); } }
    public bool HudShowCpu { get => _settings.HudShowCpu; set { _settings.HudShowCpu = value; _settings.Save(); } }
    public bool HudShowGpu { get => _settings.HudShowGpu; set { _settings.HudShowGpu = value; _settings.Save(); } }
    public bool HudShowRam { get => _settings.HudShowRam; set { _settings.HudShowRam = value; _settings.Save(); } }
    public bool HudShowFans { get => _settings.HudShowFans; set { _settings.HudShowFans = value; _settings.Save(); } }
    public bool HudShowPing { get => _settings.HudShowPing; set { _settings.HudShowPing = value; _settings.Save(); } }
    public bool HudShowProfile { get => _settings.HudShowProfile; set { _settings.HudShowProfile = value; _settings.Save(); } }
    public string HudAccentHex { get => _settings.HudAccentHex; set { _settings.HudAccentHex = KbZones.IsHex(value) ? value.ToUpperInvariant() : "F2542D"; _settings.Save(); } }
    public string HudScale { get => _settings.HudScale; set { _settings.HudScale = value is "small" or "large" ? value : "normal"; _settings.Save(); } }
    public (double? left, double? top) HudPosition => (_settings.HudLeft, _settings.HudTop);
    public void SaveHudPosition(double left, double top) { _settings.HudLeft = left; _settings.HudTop = top; _settings.Save(); }
    public bool TutorialCompleted { get => _settings.TutorialCompleted; set { _settings.TutorialCompleted = value; _settings.Save(); } }
    public bool AutoDisplayHz
    {
        get => _settings.AutoDisplayHz;
        set
        {
            _settings.AutoDisplayHz = value;
            _settings.Save();
            if (value) ApplyAutoDisplayHz();
        }
    }

    public void ApplyAutoDisplayHz()
    {
        if (!_settings.AutoDisplayHz) return;
        try
        {
            bool onAc = System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online;
            var (minHz, maxHz) = DisplayHz.GetMinMaxHz();
            int target = onAc ? maxHz : minHz;
            if (target >= 48 && DisplayHz.GetCurrentHz() != target)
                DisplayHz.SetHz(target);
        }
        catch { }
    }

    public void EnsureFpsMonitor(bool active) { if (active && !_fps.Running) _fps.Start(); }
    public FpsSnapshot ReadFps() => _fps.ReadSnapshot();
    public bool IsBenchmarkRecording => _fps.IsRecording;
    public void StartBenchmark() => _fps.StartRecording();
    public BenchmarkResult? StopBenchmark() => _fps.StopRecordingAndSave();

    /// <summary>True when LibreHardwareMonitor reported a direct CPU temperature sensor.</summary>
    public bool HasLhmCpuTemp => _sensors.HasLhmCpuTemp;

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
        Write(Loc.T("eng.perfil_recusado_pelo_firmware"), () => _guard!.SetProfile(p));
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
        Write(Loc.T("eng.modo_da_ventoinha_recusado_pelo"), () => { if (m == AcerWmi.FanMode.Turbo) _guard!.RequestTurbo(); else _guard!.RequestAuto(); });
        _settings.FanMode = m == AcerWmi.FanMode.Auto ? "Auto" : m == AcerWmi.FanMode.Turbo ? Loc.T("eng.turbo") : "Custom";
        _settings.Save();
        Refresh();
    }

    public void SetFanCustom(int cpuPct, int gpuPct)
    {
        if (!ControlAvailable) return;
        _fanCurve!.Stop();
        Write(Loc.T("eng.velocidade_recusada_pelo_firmware"), () => _guard!.RequestCustom(cpuPct, gpuPct));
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
        if (name.Length is 0 or > 24) return Loc.T("eng.o_nome_precisa_ter_de");
        if (FindFanProfile(name) != null) return Loc.T("eng.ja_existe_um_perfil_com");
        if (_settings.FanProfiles.Count >= 12) return Loc.T("eng.limite_de_12_perfis_apague");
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
        if (p == null) return Loc.T("eng.perfil_nao_encontrado");
        if (p.BuiltIn) return Loc.T("eng.perfis_de_fabrica_nao_mudam");
        if (newName.Length is 0 or > 24) return Loc.T("eng.o_nome_precisa_ter_de");
        if (newName != name && FindFanProfile(newName) != null) return Loc.T("eng.ja_existe_um_perfil_com");
        if (_settings.FanProfile == name) _settings.FanProfile = newName;
        p.Name = newName; _settings.Save();
        return null;
    }

    public string? DeleteFanProfile(string name)
    {
        var p = FindFanProfile(name);
        if (p == null) return Loc.T("eng.perfil_nao_encontrado");
        if (p.BuiltIn) return Loc.T("eng.perfis_de_fabrica_nao_sao");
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
    public IReadOnlyList<LightPreset> LightPresets => _settings.Read(x => x.LightPresets.ToList());
    public bool LightPlaying => _light.Playing;
    public string LightStatus => _light.Status;
    public bool StartupShowEnabled { get => _settings.StartupShow; set { _settings.StartupShow = value; _settings.Save(); } }
    public bool LightOnStart { get => _settings.LightOnStart; set { _settings.LightOnStart = value; _settings.Save(); } }
    public bool LightOutput => _settings.LightOutput;
    public string Language { get => _settings.Language; set { _settings.Language = value; _settings.Save(); } }
    public string KeyboardLayoutName { get => _settings.KeyboardLayoutName; set { _settings.KeyboardLayoutName = value; _settings.Save(); } }
    /// <summary>For the proof tool: the colours of the last frame the keyboard accepted.</summary>
    public Rgb[] LightLastWritten() => _light.LastWritten();
    internal void EvaluateLightRulesNow() => EvaluateLightRules();
    /// <summary>The automation's choice while a rule is active ("" = none), for the screen to say so.</summary>
    public string LightAutomationNow { get; private set; } = "";

    // The brightness the frames on their way to the keyboard are written with (the applied choice, or 100 during the show).
    private int _playBrightness = 100;
    private readonly ZoneStreamer _preview = new(null);   // same frame engine, no writer: what the screen shows for a draft
    private LightConfig? _previewConfig;
    private readonly object _lightLock = new();

    public KbLightState? ReadKeyboard()
    {
        if (_wmi == null) return null;
        try { return KbZones.Read(_wmi, AcerWmi.KbMode.Static); } catch { return null; }
    }

    private bool WriteZones(Rgb[] zones)
    {
        if (_wmi == null) return false;
        for (int z = 0; z < zones.Length; z++) _wmi.SetZoneColor(z, zones[z].R, zones[z].G, zones[z].B);
        return _wmi.CommitStaticZones((byte)_playBrightness);
    }

    private static bool Same(LightConfig a, LightConfig b) =>
        a.Kind == b.Kind && a.Id == b.Id && a.Zones.SequenceEqual(b.Zones) && a.Color1 == b.Color1 && a.Color2 == b.Color2 && a.AutoColor == b.AutoColor
        && a.FxSpeed == b.FxSpeed && a.KbSpeed == b.KbSpeed && a.Direction == b.Direction && a.Brightness == b.Brightness && a.Overlay == b.Overlay;

    /// <summary>The effect (and typing overlay) a choice plays in this app, or an error. Null effect = fixed colours / nothing to play.</summary>
    private (ZoneFx? fx, ZoneFx? overlay, FxSettings settings, string? error) BuildFx(LightConfig c, bool forPreview)
    {
        var settings = new FxSettings { Color = Rgb.Parse(c.Color1), Color2 = Rgb.Parse(c.Color2), AutoColor = c.AutoColor, Speed = c.FxSpeed, Direction = c.Direction };
        if (c.Kind == "fx")
        {
            ZoneFx? fx = c.Id == SequenceFx.FxId
                ? new SequenceFx(_settings.Read(x => x.LightPresets.Where(p => p.Config.Kind == "static").Select(p => p.Config.Zones).ToList()))
                : RaptorBridge.CreateAny(c.Id);
            if (fx == null) return (null, null, settings, Loc.T("eng.efeito_desconhecido"));
            if (fx is SequenceFx { FrameCount: < 2 }) return (null, null, settings, Loc.T("eng.salve_pelo_menos_dois_presets"));
            var overlay = c.Overlay.Length > 0 && !fx.UsesKeys ? RaptorBridge.CreateAny(c.Overlay) : null;
            return (fx, overlay is { WorksAsOverlay: true } ? overlay : null, settings, null);
        }
        if (forPreview && c.Kind == "builtin")
        {
            // The keyboard runs these itself; the screen shows a stand-in with the same colour, speed and direction.
            settings.Speed = 0.4 + 0.25 * Math.Clamp(c.KbSpeed, 1, 9);
            return (KbPreviewFx.For(c.Id), null, settings, null);
        }
        return (null, null, settings, null);
    }

    /// <summary>
    /// What the screen shows for a draft choice. Software effects are rendered by the same ZoneStreamer that writes to the keyboard
    /// (when the draft is what is applied and playing, the very frames being written); a fixed colour is shown as is;
    /// the keyboard's own effects get an approximation. Call often and cheaply: it only copies the newest frame.
    /// </summary>
    public Rgb[] LightFrame(LightConfig? draft = null)
    {
        draft ??= _settings.Light;
        if (draft.Kind == "fx" && _light.Playing && Same(draft, _settings.Light) && _light.Current?.Id == draft.Id) return _light.Latest();
        lock (_lightLock)
        {
            if (_preview.Playing && _previewConfig != null && Same(draft, _previewConfig)) return _preview.Latest();
        }
        return draft.Zones.Select(Rgb.Parse).ToArray();
    }

    /// <summary>Same as <see cref="LightFrame"/> but into a buffer of four, with no allocation (called on every rendered frame).</summary>
    public void CopyLightFrame(LightConfig draft, Rgb[] dest)
    {
        if (draft.Kind == "fx" && _light.Playing && Same(draft, _settings.Light) && _light.Current?.Id == draft.Id) { _light.CopyLatest(dest); return; }
        lock (_lightLock)
        {
            if (_preview.Playing && _previewConfig != null && Same(draft, _previewConfig)) { _preview.CopyLatest(dest); return; }
        }
        for (int z = 0; z < 4 && z < dest.Length; z++) dest[z] = Rgb.Parse(draft.Zones[z]);
    }

    /// <summary>Starts (or changes) the screen's preview of a draft. Does not touch the keyboard.</summary>
    public void SetLightPreview(LightConfig draft)
    {
        if (!draft.IsValid()) return;
        lock (_lightLock)
        {
            _previewConfig = draft.Clone();
            var (fx, overlay, settings, error) = BuildFx(draft, forPreview: true);
            if (fx == null || error != null) { _preview.Stop(); return; }
            _preview.Paused = false;
            _preview.Play(fx, overlay, settings);
        }
    }

    /// <summary>The window is hidden or minimised: stop rendering and release the sound/key capture a preview may hold.</summary>
    public void PausePreview()
    {
        lock (_lightLock) { _preview.Stop(); _previewConfig = null; }
    }

    /// <summary>
    /// Applies a lighting choice. Null = done and, where the firmware can tell, confirmed by read-back;
    /// otherwise the reason. Fixed colours and the keyboard's own effects stay on by themselves;
    /// "fx" effects are played by this app and stop when it closes (the last frame stays).
    /// With the output switched off (preview only) the choice is only remembered and previewed.
    /// remember = false is a temporary choice (an automation rule): the user's saved choice is not replaced.
    /// </summary>
    public string? ApplyLight(LightConfig c, bool remember = true)
    {
        if (!c.IsValid()) return Loc.T("eng.cor_invalida");
        if (_wmi == null) return Loc.T("eng.controle_acer_indisponivel_neste_pc");
        if (!_settings.LightOutput && remember) { _settings.Light = c.Clone(); _settings.Save(); return null; }
        string? problem = null;
        try
        {
            var (fx, overlay, settings, error) = BuildFx(c, forPreview: false);
            if (error != null) return error;
            if (c.Kind == "fx")
            {
                var previousBrightness = _playBrightness;
                _playBrightness = Math.Clamp(c.Brightness, 0, 100);   // WriteZones reads it, so it is set before the first frame...
                try
                {
                    _wmi.ShowStaticZones((byte)_playBrightness);
                    if (remember) _settings.Light = c.Clone();
                    _light.Play(fx!, overlay, settings);
                    // Continuous animations should not be blanked after 30s of idle by Acer's firmware timer.
                    if (!fx!.UsesKeys) _ = Task.Run(() => { try { if (AcerAgent.GetToggle("BACKLIGHT_30S") == true) AcerAgent.SetToggle("BACKLIGHT_30S", false); } catch { } });
                }
                catch { _playBrightness = previousBrightness; throw; }   // ...and goes back if the keyboard refused
            }
            else
            {
                _light.Stop();
                var mode = c.Kind == "builtin" && Enum.TryParse<AcerWmi.KbMode>(c.Id, out var m) ? m : AcerWmi.KbMode.Static;
                problem = KbZones.Apply(_wmi, new KbLightState(c.Zones, mode, c.KbSpeed, c.Direction, c.Brightness), out _, c.Color1);
                _playBrightness = Math.Clamp(c.Brightness, 0, 100);
            }
        }
        catch (Exception e) { return e.Message; }
        if (remember) { _settings.Light = c.Clone(); _settings.Save(); }
        return problem;
    }

    /// <summary>Preview only on/off. Turning it off stops what this app plays on the keyboard (the last frame stays); turning it on applies the saved choice again.</summary>
    public string? SetLightOutput(bool on)
    {
        _settings.LightOutput = on; _settings.Save();
        if (!on) { _light.Stop(); return null; }
        return ApplyLight(_settings.Light);
    }

    private static readonly string[] Dark = { "000000", "000000", "000000", "000000" };

    /// <summary>Every zone dark (what "Lights off" is). Remembered like any other choice.</summary>
    public string? LightsOff() => ApplyLight(new LightConfig { Kind = "static", Zones = (string[])Dark.Clone(), Brightness = _settings.Light.Brightness });

    /// <summary>Gives the keyboard back to its own factory effect (the rainbow wave), the way PredatorSense leaves it.</summary>
    public string? HandBackToKeyboard() =>
        ApplyLight(new LightConfig { Kind = "builtin", Id = "Wave", Color1 = "FFFFFF", KbSpeed = 5, Direction = 1, Brightness = 100, Zones = _settings.Light.Zones });

    /// <summary>The start-up show: a few seconds of party lights, then the user's saved choice comes back. Returns false when it cannot start.</summary>
    public bool PlayStartupShow()
    {
        if (_wmi == null || !_settings.LightOutput) return false;
        var show = new StartupShowFx();
        try
        {
            _playBrightness = 100;
            _wmi.ShowStaticZones(100);
            _light.Play(show, null, new FxSettings());
        }
        catch { return false; }
        Task.Run(async () =>
        {
            for (int i = 0; i < 400 && !show.Finished && _light.Current == show; i++) await Task.Delay(50);
            if (_light.Current == show && !_disposed) { try { ApplyLight(_settings.Light); } catch { } }   // untouched meanwhile: hand over to the user's choice
        });
        return true;
    }

    // ---- lighting rules, favorites & per-app thermal rules ----

    public IReadOnlyList<string> FavoriteEffects => _settings.Read(x => x.FavoriteEffects.ToList());
    public bool IsFavoriteEffect(string key) => _settings.Read(x => x.FavoriteEffects.Contains(key, StringComparer.OrdinalIgnoreCase));
    public void SetFavoriteEffect(string key, bool on)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        _settings.Edit(x =>
        {
            x.FavoriteEffects.RemoveAll(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase));
            if (on) x.FavoriteEffects.Add(key);
        });
        _settings.Save();
    }

    public string BrainBoostProfile => _settings.BrainBoostProfile;
    public string BrainCalmProfile => _settings.BrainCalmProfile;
    public int BrainLoadThreshold => _settings.BrainLoadThreshold;
    public int BrainCooldownSec => _settings.BrainCooldownSec;

    private void ApplyBrainSettings()
    {
        if (_brain == null) return;
        _brain.HeavyProfile = Enum.TryParse<AcerWmi.Profile>(_settings.BrainBoostProfile, true, out var hi) ? hi : AcerWmi.Profile.Performance;
        _brain.IdleProfile = Enum.TryParse<AcerWmi.Profile>(_settings.BrainCalmProfile, true, out var lo) ? lo : AcerWmi.Profile.Balanced;
        _brain.HighLoadPercent = Math.Clamp(_settings.BrainLoadThreshold, 40, 95);
        _brain.CooldownSeconds = Math.Clamp(_settings.BrainCooldownSec, 10, 120);
    }

    public void UpdateBrainConfig(string boostProfile, string calmProfile, int loadThresholdPct, int cooldownSec)
    {
        _settings.BrainBoostProfile = boostProfile is "Turbo" ? "Turbo" : "Performance";
        _settings.BrainCalmProfile = calmProfile is "Quiet" or "Eco" ? calmProfile : "Balanced";
        _settings.BrainLoadThreshold = Math.Clamp(loadThresholdPct, 40, 95);
        _settings.BrainCooldownSec = Math.Clamp(cooldownSec, 10, 120);
        ApplyBrainSettings();
        _settings.Save();
    }

    public IReadOnlyList<AppProfileRule> AppProfileRules => _settings.Read(x => x.AppProfileRules.ToList());
    public void SetAppProfileRules(IEnumerable<AppProfileRule> rules)
    {
        _settings.Edit(x => x.AppProfileRules = rules
            .Where(r => r != null && !string.IsNullOrWhiteSpace(r.ProfileName))
            .Take(24)
            .ToList());
        _settings.Save();
    }

    public IReadOnlyList<LightRule> LightRules => _settings.Read(x => x.LightRules.ToList());
    public void SetLightRules(IEnumerable<LightRule> rules)
    {
        _settings.Edit(x => x.LightRules = rules.Where(r => LightAutomation.Triggers.Contains(r.Trigger)).Take(12).ToList());
        _settings.Save();   // the next poll decides again; _ruleOutcome keeps what is applied now, so removing the active rule gives the keyboard back
    }

    private const string Unset = "@unset";
    private string? _ruleOutcome = Unset;
    private int _ruleTick;

    private void EvaluateLightRules()
    {
        if (_wmi == null || !_settings.LightOutput) return;
        var rules = _settings.Read(x => x.LightRules.Where(r => r.Enabled).ToList());
        string? outcome = null;
        if (rules.Count > 0)
        {
            var state = LightAutomation.Read(rules.Any(r => r.Trigger == "app"), rules.Any(r => r.Trigger == "sound"), rules.Any(r => r.Trigger == "idle"));
            outcome = LightAutomation.Decide(rules, state);
        }
        if (outcome == _ruleOutcome) return;
        if (_ruleOutcome == Unset && outcome == null) { _ruleOutcome = null; return; }   // first look, no rule wants anything: nothing to undo
        _ruleOutcome = outcome;
        LightAutomationNow = outcome == null ? "" : outcome == LightAutomation.LightsOff ? Loc.T("eng.luzes_apagadas") : outcome;
        if (outcome == null) { ApplyLight(_settings.Light); return; }   // no rule wants anything: the user's own choice is back
        if (outcome == LightAutomation.LightsOff) { ApplyLight(new LightConfig { Kind = "static", Zones = (string[])Dark.Clone(), Brightness = _settings.Light.Brightness }, remember: false); return; }
        var preset = _settings.Read(x => x.LightPresets.FirstOrDefault(p => p.Name == outcome)?.Config.Clone());
        if (preset != null) ApplyLight(preset, remember: false);
    }

    /// <summary>Saves (or replaces) a named preset. Null on success.</summary>
    public string? SaveLightPreset(string name, LightConfig c)
    {
        name = name.Trim();
        if (name.Length is 0 or > 24) return Loc.T("eng.o_nome_precisa_ter_de");
        if (!c.IsValid()) return Loc.T("eng.cor_invalida");
        string? refused = _settings.Read(x =>
        {
            var existing = x.LightPresets.FirstOrDefault(p => p.Name == name);
            if (existing != null) existing.Config = c.Clone();
            else if (x.LightPresets.Count >= 24) return Loc.T("eng.limite_de_24_presets_apague");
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
        Step(() => _preview.Dispose());
        Step(() => _light.Dispose());       // up to 2 s of waiting: after the fans are back
        Step(() => _fps.Dispose());
        Step(() => _guard?.Dispose());
        Step(() => _battery?.Dispose());
        Step(() => _sensors.Dispose());
        Step(() => _wmi?.Dispose());
    }
}

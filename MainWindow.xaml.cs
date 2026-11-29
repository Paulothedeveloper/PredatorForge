using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace PredatorForge;

public partial class MainWindow : Window
{
    private const int HistLen = 40;
    private readonly Engine? _engine;
    private readonly List<(ToggleButton btn, AcerWmi.Profile p)> _profileBtns = new();
    private readonly List<(ToggleButton btn, AcerWmi.FanMode m)> _fanBtns = new();
    private readonly List<(ToggleButton btn, string name)> _presetBtns = new();
    private readonly Queue<int> _cpuHist = new();
    private readonly Queue<int> _gpuHist = new();
    private readonly Queue<int> _cpuLoadHist = new();
    private readonly Queue<int> _gpuLoadHist = new();
    private string _graphMode = "temp";
    private bool _applying; // true while Apply() sets control states, so handlers don't fire writes

    // Paleta aprovada: Brasa e a unica cor forte; a segunda serie dos graficos usa o papel.
    private static readonly Brush AccentB = new SolidColorBrush(Color.FromRgb(0xF2, 0x54, 0x2D));
    private static readonly Brush CoolB = new SolidColorBrush(Color.FromRgb(0xEC, 0xE6, 0xDA));
    private static readonly Brush MutedB = new SolidColorBrush(Color.FromRgb(0x9C, 0x95, 0x88));
    private static readonly Brush GridB = new SolidColorBrush(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));

    private static string FanLabel(AcerWmi.FanMode m) => m == AcerWmi.FanMode.Auto ? Loc.T("win.automatico") : m == AcerWmi.FanMode.Turbo ? Loc.T("win.turbo") : Loc.T("win.personalizado");

    // ---- language: the selector in Settings, and what is built in code is rebuilt when it changes ----
    private bool _langInit;
    private void FillLanguages()
    {
        _langInit = true;
        var items = new List<string> { Loc.T("lang.auto") + "  [" + Loc.T("lang.detected", (object)Loc.Languages.First(l => l.Code == Loc.Detect(System.Globalization.CultureInfo.InstalledUICulture)).Name) + "]" };
        items.AddRange(Loc.Languages.Select(l => l.Name));
        LangBox.ItemsSource = items;
        string saved = _engine?.Language ?? "";
        int idx = saved == "" ? 0 : Array.FindIndex(Loc.Languages, l => l.Code == saved) + 1;
        LangBox.SelectedIndex = Math.Max(0, idx);
        _langInit = false;
    }

    private void LangBox_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_langInit || LangBox.SelectedIndex < 0) return;
        string code = LangBox.SelectedIndex == 0 ? "" : Loc.Languages[LangBox.SelectedIndex - 1].Code;
        if (_engine != null) _engine.Language = code;
        Loc.Set(code);   // live: XAML follows by binding; RefreshLanguage rebuilds what is made in code
    }

    private void RefreshLanguage()
    {
        foreach (var (btn, p) in _profileBtns) btn.Content = BuildProfileCardContent(p);
        foreach (var (btn, m) in _fanBtns) btn.Content = FanLabel(m);
        if (_lightBuilt && LightZones.Children.Count > 0 && (_engine == null || _engine.ControlAvailable))
        {
            LightZones.Children.Clear();
            LightZones.Children.Add(new LightingPanel(_engine, this));
        }
        if (_sysBuilt) { AgentList.Children.Clear(); AgentReadOnlyList.Children.Clear(); _sysBuilt = false; BuildSystemPanel(); }
        if (_engine?.SettingsProblem is { } problem) SettingsBannerText.Text = problem + Loc.T("win.o_arquivo_continua_como_estava");
        if (_engine != null) try { Apply(_engine.Latest); } catch { }
        BuildAppRules();
        FillBrainConfig();
        FillFanCurveTuning();
        FillHudConfig();
        FillLanguages();
        DrawGraph();
        SyncFanCurveEditor();
        if (_lastSensorGroups.Count > 0) RebuildSensorView(forceRebuild: true);
    }

    private static string ProfileLabel(AcerWmi.Profile p) => p switch
    {
        AcerWmi.Profile.Quiet => Loc.T("win.silencioso"),
        AcerWmi.Profile.Balanced => Loc.T("win.equilibrado"),
        AcerWmi.Profile.Performance => Loc.T("win.performance"),
        AcerWmi.Profile.Turbo => Loc.T("win.turbo"),
        AcerWmi.Profile.Eco => Loc.T("win.eco"),
        _ => p.ToString(),
    };

    private static string ProfileTagline(AcerWmi.Profile p) => p switch
    {
        AcerWmi.Profile.Quiet => Loc.T("fans.tag_quiet"),
        AcerWmi.Profile.Balanced => Loc.T("fans.tag_balanced"),
        AcerWmi.Profile.Performance => Loc.T("fans.tag_performance"),
        AcerWmi.Profile.Turbo => Loc.T("fans.tag_turbo"),
        AcerWmi.Profile.Eco => Loc.T("fans.tag_eco"),
        _ => "",
    };

    private static StackPanel BuildProfileCardContent(AcerWmi.Profile p)
    {
        var sp = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
        sp.Children.Add(new TextBlock { Text = ProfileLabel(p), FontSize = 14, FontWeight = FontWeights.Bold });
        sp.Children.Add(new TextBlock { Text = ProfileTagline(p), FontSize = 12, Opacity = 0.78, Margin = new Thickness(0, 2, 0, 0) });
        return sp;
    }

    public MainWindow(Engine? engine = null, Snapshot? demo = null, string? startPanel = null, List<SensorGroup>? demoSensors = null)
    {
        StartupTrace.Mark("MainWindow: InitializeComponent begin");
        InitializeComponent();
        try { var av = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; if (av != null) SideVersionTxt.Text = $"v{av.Major}.{av.Minor}.{av.Build}"; } catch { }
        StartupTrace.Mark("MainWindow: InitializeComponent done");
        _shownPanel = PanelDash;
        SensorsList.ItemsSource = _sensorRows;
        Loc.Changed += () => Dispatcher.BeginInvoke(new Action(RefreshLanguage));
        _engine = engine;
        if (demoSensors != null) { _lastSensorGroups = demoSensors; RebuildSensorView(forceRebuild: true); }

        var supported = engine?.Supported ?? demo?.Supported
            ?? new[] { AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco };

        var seg = (Style)FindResource("Seg");
        foreach (var p in supported)
        {
            var b = new ToggleButton
            {
                Content = BuildProfileCardContent(p), Style = seg,
                MinWidth = 152, Padding = new Thickness(14, 10, 14, 10),
                HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left,
            };
            var prof = p;
            b.Click += (_, _) => { CheckOnly(_profileBtns, b); _engine?.SetProfile(prof); };
            _profileBtns.Add((b, p));
            ProfilePanel.Children.Add(b);
        }

        foreach (var (label, mode) in new[]
        {
            (FanLabel(AcerWmi.FanMode.Auto), AcerWmi.FanMode.Auto), (FanLabel(AcerWmi.FanMode.Turbo), AcerWmi.FanMode.Turbo), (FanLabel(AcerWmi.FanMode.Custom), AcerWmi.FanMode.Custom)
        })
        {
            var b = new ToggleButton { Content = label, Style = seg };
            var m = mode;
            b.Click += (_, _) =>
            {
                CheckOnly(_fanBtns, b);
                CustomFanPanel.Visibility = m == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
                AutoNotePanel.Visibility = m == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
                if (m == AcerWmi.FanMode.Custom) _engine?.SetFanCustom((int)CpuFanSlider.Value, (int)GpuFanSlider.Value);
                else _engine?.SetFans(m);
                SyncFanCurveEditor(m == AcerWmi.FanMode.Custom);
            };
            _fanBtns.Add((b, m));
            FanPanel.Children.Add(b);
        }

        foreach (var name in (engine?.FanProfiles ?? FanCurve.DefaultProfiles()).Select(p => p.Name))
        {
            var b = new ToggleButton { Content = name, Style = seg };
            var n = name;
            b.Click += (_, _) => { CheckOnly(_presetBtns, b); _engine?.SelectFanProfile(n); SyncFanCurveEditor(); };
            _presetBtns.Add((b, name));
            PresetPanel.Children.Add(b);
        }
        SyncFanCurveEditor();

        CpuFanSlider.ValueChanged += (_, _) => CpuSliderLbl.Text = Loc.T("win.cpu", (object)((int)CpuFanSlider.Value));
        GpuFanSlider.ValueChanged += (_, _) => GpuSliderLbl.Text = Loc.T("win.gpu", (object)((int)GpuFanSlider.Value));

        BatterySwitch.Requested += want =>
        {
            if (_applying) return;
            try { _engine?.SetBatteryLimiter(want); BatterySwitch.IsOn = want; BatterySwitch.State = SwitchState.Idle; }
            catch (Exception ex) { BatterySwitch.State = SwitchState.Refused; SideStatus.Text = "bateria: " + ex.Message; }
        };
        BrainSwitch.Requested += want =>
        {
            if (_applying) return;
            _engine?.SetBrain(want);
            BrainSwitch.IsOn = want;
            FansBrainSwitch.IsOn = want;
        };
        FansBrainSwitch.Requested += want =>
        {
            if (_applying) return;
            _engine?.SetBrain(want);
            FansBrainSwitch.IsOn = want;
            BrainSwitch.IsOn = want;
        };
        BrainLoadSlider.ValueChanged += (_, _) =>
        {
            BrainLoadLbl.Text = Loc.T("fans.brain_load_val", (int)BrainLoadSlider.Value);
            if (!_brainInit) PushBrainConfig();
        };
        BrainCooldownSlider.ValueChanged += (_, _) =>
        {
            BrainCooldownLbl.Text = Loc.T("fans.brain_cooldown_val", (int)BrainCooldownSlider.Value);
            if (!_brainInit) PushBrainConfig();
        };
        FillBrainConfig();
        FillFanCurveTuning();
        FanHystSlider.ValueChanged += (_, _) =>
        {
            FanHystLbl.Text = Loc.T("fans.hysteresis_val", (int)FanHystSlider.Value);
            if (!_fanTuningInit) PushFanCurveTuning();
        };
        HudSwitch.Requested += want =>
        {
            if (_settingsInit) return;
            SetHudVisible(want);
        };
        HudClickThroughSwitch.Requested += want =>
        {
            if (_hudInit) return;
            if (_engine != null) _engine.HudClickThrough = want;
            HudClickThroughSwitch.IsOn = want;
            ApplyHudConfig();
        };
        HudOpacitySlider.ValueChanged += (_, _) =>
        {
            HudOpacityLbl.Text = Loc.T("hud.opacity_val", (int)HudOpacitySlider.Value);
            if (_hudInit) return;
            if (_engine != null) _engine.HudOpacity = (int)HudOpacitySlider.Value;
            ApplyHudConfig();
        };
        FillHudConfig();
        FillPowerDisplayControls();
        if (_engine?.HudVisible == true) SetHudVisible(true);
        if (_engine != null && !_engine.TutorialCompleted)
            Loaded += (_, _) => { if (WindowState != WindowState.Minimized && _engine is { TutorialCompleted: false }) OpenTutorial(); };
        AutostartSwitch.Requested += want =>
        {
            if (_settingsInit) return;
            try { if (want) Autostart.Enable(); else Autostart.Disable(); AutostartSwitch.IsOn = want; AutostartSwitch.State = SwitchState.Idle; }
            catch { AutostartSwitch.State = SwitchState.Refused; }
        };
        ClosePsSwitch.Requested += want =>
        {
            if (_settingsInit || _engine == null) return;
            _engine.ClosePredatorSenseOn = want;
            ClosePsSwitch.IsOn = want;
        };

        if (engine?.SettingsProblem is { } problem)
        {
            SettingsBannerText.Text = problem + Loc.T("win.o_arquivo_continua_como_estava");
            SettingsBanner.Visibility = Visibility.Visible;
        }

        FillLanguages();
        BuildAppRules();
        SourceInitialized += OnSourceInitializedPowerHook;
        Closed += OnClosedPowerHook;
        StartupTrace.Mark("MainWindow: controls built");
        IsVisibleChanged += (_, _) => { if (_graphDirty) DrawGraph(); };
        StateChanged += (_, _) =>
        {
            if (_graphDirty) DrawGraph();
            SyncWindowChromeState();
        };
        if (engine != null)
        {
            Apply(engine.Latest);
            engine.Updated += s => Dispatcher.BeginInvoke(new Action(() => Apply(s)));   // never block the poll thread on the UI thread
        }
        else if (demo != null)
        {
            for (int i = 0; i < HistLen; i++)
            {
                _cpuHist.Enqueue(62 + (int)(16 * Math.Sin(i / 3.0)));
                _gpuHist.Enqueue(55 + (int)(10 * Math.Sin(i / 4.0)));
                _cpuLoadHist.Enqueue(45 + (int)(35 * Math.Sin(i / 2.5)));
                _gpuLoadHist.Enqueue(60 + (int)(30 * Math.Sin(i / 3.5)));
            }
            Apply(demo);
        }

        if (startPanel != null)
        {
            var nav = startPanel switch
            {
                "Sensors" => NavSensors, "Fans" => NavFans, "Battery" => NavBattery,
                "Light" => NavLight, "System" => NavSystem, "Settings" => NavSettings, _ => NavDash
            };
            Nav_Click(nav, new RoutedEventArgs());
        }
    }

    /// <summary>For the measuring tools: shows a screen by its tag (with the usual transition) and feeds a snapshot.</summary>
    internal void GoToForTest(string tag) { var nb = tag switch { "Sensors" => NavSensors, "Fans" => NavFans, "Battery" => NavBattery, "Light" => NavLight, "System" => NavSystem, "Settings" => NavSettings, _ => NavDash }; Nav_Click(nb, new RoutedEventArgs()); }
    internal void ApplyForTest(Snapshot s) => Apply(s);

    private bool _starting;
    /// <summary>While the engine does its start-up firmware work the sidebar says so (the window is already usable).</summary>
    public void SetStarting(bool on) { _starting = on; if (on) SideStatus.Text = Loc.T("win.iniciando_lendo_o_firmware"); }

    private void Apply(Snapshot s)
    {
        _applying = true;
        EnsureMotion();
        _live = s.Control && _engine != null;
        if (s.CpuTempMissing || s.CpuTemp <= 0)
        {
            CpuTempTxt.Text = "--";
            FansCpuTempTxt.Text = "--";
            _cpuDialTw!.To(0);
            LiveMotion.ColorTo(_cpuHeat!, LiveMotion.HeatColor(0));
            CpuSubTxt.Text = Loc.T("diag.cpu_temp_missing");
            FanCurveView.LiveTemp = -1;
        }
        else
        {
            _cpuTempTw!.To(s.CpuTemp);
            _cpuDialTw!.To(s.CpuTemp);
            LiveMotion.ColorTo(_cpuHeat!, LiveMotion.HeatColor(s.CpuTemp));   // the band of the heat ruler, 250 ms between bands
            CpuSubTxt.Text = Loc.T("win.barra_carga_do_processador");
            FanCurveView.LiveTemp = s.CpuTemp;
        }
        FansCpuMark.Rpm = s.CpuFan;
        FansGpuMark.Rpm = s.GpuFan;
        FanCurveView.InvalidateVisual();
        SyncFanCurveEditor(s.CpuFanMode == AcerWmi.FanMode.Custom);
        _gpuTempTw!.To(s.GpuTemp);
        _gpuDialTw!.To(s.GpuTemp);
        _cpuBarTw!.To(s.CpuLoad); _gpuBarTw!.To(s.GpuLoad);
        _cpuLoadTw!.To(s.CpuLoad); _gpuLoadTw!.To(s.GpuLoad);
        _cpuFanTw!.To(s.CpuFan); _gpuFanTw!.To(s.GpuFan);
        LiveMotion.ColorTo(_gpuHeat!, LiveMotion.HeatColor(s.GpuTemp));
        string gpuSub = s.GpuHotspot > 0 ? Loc.T("win.mhz_ponto_mais_quente_c", (object)(s.GpuClock), (object)(s.GpuHotspot)) : $"{s.GpuClock} MHz";
        if (!string.IsNullOrEmpty(s.GpuLimit)) gpuSub += "   ·   " + Loc.T("diag.gpu_limit", s.GpuLimit);
        GpuSubTxt.Text = gpuSub;

        Push(_cpuHist, s.CpuTemp); Push(_gpuHist, s.GpuTemp);
        Push(_cpuLoadHist, s.CpuLoad); Push(_gpuLoadHist, s.GpuLoad);
        DrawGraph(slide: true);

        foreach (var (btn, p) in _profileBtns) btn.IsChecked = p == s.Profile;
        foreach (var (btn, m) in _fanBtns) btn.IsChecked = m == s.CpuFanMode;
        foreach (var (btn, name) in _presetBtns) btn.IsChecked = name == s.CurvePreset;
        CustomFanPanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
        AutoNotePanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
        BrainSwitch.IsOn = s.BrainOn;
        FansBrainSwitch.IsOn = s.BrainOn;
        if (s.BatteryLimiter is { } lim) BatterySwitch.IsOn = lim;
        BatterySwitch.State = _engine != null && !_engine.BatteryAvailable ? SwitchState.Locked : SwitchState.Idle;

        string fanLabel = s.CpuFanMode == AcerWmi.FanMode.Auto ? Loc.T("win.automatico")
                        : s.CpuFanMode == AcerWmi.FanMode.Turbo ? Loc.T("win.turbo") : Loc.T("win.personalizado");
        string batStr = s.Battery < 0 ? Loc.T("win.na_tomada") : $"{s.Battery}%";
        DashProfileTxt.Text = ProfileLabel(s.Profile);
        DashFanTxt.Text = fanLabel;
        DashBatteryTxt.Text = batStr;
        BatteryBigTxt.Text = batStr;
        string cpuStr = s.CpuTempMissing || s.CpuTemp <= 0 ? "--" : $"{s.CpuTemp}°C";
        TitleTelemetryTxt.Text = $"PHN16-72 · CPU {cpuStr} · GPU {s.GpuTemp}°C · {fanLabel}";
        if (SensorsCpuSummary != null)
        {
            SensorsCpuSummary.Text = $"{cpuStr} · {s.CpuLoad}%";
            SensorsGpuSummary.Text = $"{s.GpuTemp}°C · {s.GpuClock} MHz · {s.GpuLoad}%";
            SensorsFanSummary.Text = $"{s.CpuFan:N0} / {s.GpuFan:N0} rpm";
        }
        _hud?.UpdateSnapshot(s, ProfileLabel(s.Profile));
        if (!_starting) SideStatus.Text = s.Status;
        _applying = false;

        // Async virtualized Sensors refresh (throttled to 2.5s, paused when requested, never blocks UI thread)
        if (PanelSensors.Visibility == Visibility.Visible && _engine != null && !_sensorsPaused)
            RefreshSensorsAsync();
    }

    // ---- live motion (see LiveMotion): numbers roll, bars and arcs slide, colours pass between heat bands ----
    private LiveMotion.Tween? _cpuTempTw, _gpuTempTw, _cpuDialTw, _gpuDialTw, _cpuBarTw, _gpuBarTw, _cpuLoadTw, _gpuLoadTw, _cpuFanTw, _gpuFanTw;
    private SolidColorBrush? _cpuHeat, _gpuHeat;
    private bool _live;

    private void EnsureMotion()
    {
        if (_cpuTempTw != null) return;
        _cpuHeat = new SolidColorBrush(LiveMotion.HeatColor(0)); _gpuHeat = new SolidColorBrush(LiveMotion.HeatColor(0));
        CpuDial.Stroke = _cpuHeat; GpuDial.Stroke = _gpuHeat;
        CpuTempTxt.Foreground = _cpuHeat; GpuTempTxt.Foreground = _gpuHeat;
        FansCpuTempTxt.Foreground = _cpuHeat; FansGpuTempTxt.Foreground = _gpuHeat;
        _cpuTempTw = new(v => { string t = ((int)Math.Round(v)).ToString(); CpuTempTxt.Text = t; FansCpuTempTxt.Text = t; }, LiveMotion.NumberMs);
        _gpuTempTw = new(v => { string t = ((int)Math.Round(v)).ToString(); GpuTempTxt.Text = t; FansGpuTempTxt.Text = t; }, LiveMotion.NumberMs);
        _cpuDialTw = new(v => SetDial(CpuDial, v), LiveMotion.SlideMs);
        _gpuDialTw = new(v => SetDial(GpuDial, v), LiveMotion.SlideMs);
        _cpuBarTw = new(v => SetBar(CpuLoadBar, v), LiveMotion.SlideMs);
        _gpuBarTw = new(v => SetBar(GpuLoadBar, v), LiveMotion.SlideMs);
        _cpuLoadTw = new(v => { string l = $"{(int)Math.Round(v)} %"; CpuLoadTxt.Text = l; FansCpuLoadTxt.Text = l; }, LiveMotion.NumberMs);
        _gpuLoadTw = new(v => { string l = $"{(int)Math.Round(v)} %"; GpuLoadTxt.Text = l; FansGpuLoadTxt.Text = l; }, LiveMotion.NumberMs);
        _cpuFanTw = new(v => { string r = $"{Math.Round(v):N0} rpm"; CpuFanTxt.Text = r; FansCpuRpmTxt.Text = r; }, LiveMotion.NumberMs);
        _gpuFanTw = new(v => { string r = $"{Math.Round(v):N0} rpm"; GpuFanTxt.Text = r; FansGpuRpmTxt.Text = r; }, LiveMotion.NumberMs);
    }

    private static void Push(Queue<int> q, int v) { q.Enqueue(v); while (q.Count > HistLen) q.Dequeue(); }

    private void SaveLog_Click(object sender, RoutedEventArgs e)
    {
        var groups = _lastSensorGroups.Count > 0 ? _lastSensorGroups : _engine?.SensorTree();
        if (groups == null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            FileName = "predatorforge-sensores.csv", Filter = Loc.T("win.csv_csv_csv"), DefaultExt = ".csv",
        };
        if (dlg.ShowDialog() != true) return;
        var sb = new System.Text.StringBuilder("Grupo;Tipo;Sensor;Atual;Min;Max\r\n");
        foreach (var g in groups)
            foreach (var r in g.Rows)
                sb.AppendLine($"{g.Name};{g.Type};{r.Name};{r.Value};{r.Min};{r.Max}");
        try { System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), System.Text.Encoding.UTF8); } catch { }
    }

    private void Graph_SizeChanged(object sender, SizeChangedEventArgs e) => DrawGraph();

    private void GraphMode_Click(object sender, RoutedEventArgs e)
    {
        _graphMode = (string)((ToggleButton)sender).Tag;
        GraphTempBtn.IsChecked = _graphMode == "temp";
        GraphLoadBtn.IsChecked = _graphMode == "load";
        DrawGraph();
    }

    private bool _graphDirty;
    private bool GraphOnScreen => IsVisible && WindowState != WindowState.Minimized && PanelDash.Visibility == Visibility.Visible;

    /// <summary>
    /// Live history graph (CPU + GPU), temperature or load. Smooth (monotone) curve, the last 60 s fading in four steps,
    /// the newest point sliding in (400 ms, --e-std) and pulsing (1.0 to 1.15, 1200 ms) only while the readings are live.
    /// Nothing is drawn while the window is hidden or minimised, or the Dash screen is not the one shown.
    /// </summary>
    private void DrawGraph(bool slide = false)
    {
        var cv = GraphCanvas;
        if (cv == null || cv.ActualWidth < 20 || cv.ActualHeight < 20) return;
        if (!GraphOnScreen) { _graphDirty = true; return; }
        _graphDirty = false;
        cv.Children.Clear();
        bool load = _graphMode == "load";
        double W = cv.ActualWidth, H = cv.ActualHeight;
        const double padL = 34, padV = 6;
        double gw = W - padL, gh = H - padV * 2;
        int vMin = load ? 0 : 30, vMax = 100, step = load ? 20 : 10;
        string unit = load ? "%" : "°";
        double Y(double t) => padV + (vMax - Math.Clamp(t, vMin, vMax)) / (double)(vMax - vMin) * gh;

        for (int t = vMin; t <= vMax; t += step)
        {
            double y = Y(t);
            cv.Children.Add(new System.Windows.Shapes.Line { X1 = padL, X2 = W, Y1 = y, Y2 = y, Stroke = GridB, StrokeThickness = 1 });
            var lbl = new TextBlock { Text = $"{t}{unit}", Foreground = MutedB, FontSize = 10 };
            Canvas.SetLeft(lbl, 2); Canvas.SetTop(lbl, y - 7);
            cv.Children.Add(lbl);
        }

        // the traces live in one canvas, so a single transform slides them
        var traces = new Canvas { Width = W, Height = H, RenderTransform = new TranslateTransform() };
        DrawTrace(traces, load ? _gpuLoadHist : _gpuHist, CoolB, padL, gw, Y, pulse: false);
        DrawTrace(traces, load ? _cpuLoadHist : _cpuHist, AccentB, padL, gw, Y, pulse: _live && LiveMotion.Motion);
        cv.Children.Add(traces);
        if (slide && LiveMotion.Motion && _cpuHist.Count > 1)
        {
            double stepPx = gw / (HistLen - 1);
            var tt = (TranslateTransform)traces.RenderTransform;
            tt.X = stepPx;
            tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimationUsingKeyFrames
            {
                KeyFrames = { new SplineDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(LiveMotion.SlideMs)), new KeySpline(0.4, 0, 0.2, 1)) },
            });
        }
    }

    /// <summary>Fritsch-Carlson tangents: a curve through the samples that never overshoots them.</summary>
    private static double[] MonotoneTangents(double[] x, double[] y)
    {
        int n = x.Length;
        var d = new double[n - 1]; var m = new double[n];
        for (int i = 0; i < n - 1; i++) d[i] = (y[i + 1] - y[i]) / (x[i + 1] - x[i]);
        m[0] = d[0]; m[n - 1] = d[n - 2];
        for (int i = 1; i < n - 1; i++) m[i] = d[i - 1] * d[i] <= 0 ? 0 : (d[i - 1] + d[i]) / 2;
        for (int i = 0; i < n - 1; i++)
        {
            if (d[i] == 0) { m[i] = m[i + 1] = 0; continue; }
            double a = m[i] / d[i], b = m[i + 1] / d[i], h = a * a + b * b;
            if (h > 9) { double t = 3 / Math.Sqrt(h); m[i] = t * a * d[i]; m[i + 1] = t * b * d[i]; }
        }
        return m;
    }

    private static void DrawTrace(Canvas cv, Queue<int> hist, Brush stroke, double padL, double gw, Func<double, double> Y, bool pulse)
    {
        var arr = hist.ToArray();
        int n = arr.Length;
        if (n < 2) return;
        // samples are right-aligned: the newest is at the right edge, a short history starts part way in
        var xs = new double[n]; var ys = new double[n];
        for (int i = 0; i < n; i++) { xs[i] = padL + (HistLen - n + i) / (double)(HistLen - 1) * gw; ys[i] = Y(arr[i]); }
        var m = MonotoneTangents(xs, ys);
        // four steps of age: the oldest quarter is the faintest
        double[] fade = { 0.25, 0.45, 0.7, 1.0 };
        for (int q = 0; q < 4; q++)
        {
            int from = (int)Math.Floor((n - 1) * q / 4.0), to = (int)Math.Ceiling((n - 1) * (q + 1) / 4.0);
            if (to <= from) continue;
            var fig = new PathFigure { StartPoint = new Point(xs[from], ys[from]) };
            for (int i = from; i < to; i++)
            {
                double dx = (xs[i + 1] - xs[i]) / 3;
                fig.Segments.Add(new BezierSegment(new Point(xs[i] + dx, ys[i] + m[i] * dx), new Point(xs[i + 1] - dx, ys[i + 1] - m[i + 1] * dx), new Point(xs[i + 1], ys[i + 1]), true));
            }
            cv.Children.Add(new System.Windows.Shapes.Path { Data = new PathGeometry(new[] { fig }), Stroke = stroke, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round, Opacity = fade[q] });
        }
        // the current point
        var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Fill = stroke, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(1, 1) };
        Canvas.SetLeft(dot, xs[n - 1] - 4); Canvas.SetTop(dot, ys[n - 1] - 4);
        cv.Children.Add(dot);
        if (pulse)
        {
            var anim = new DoubleAnimation(1, 1.15, TimeSpan.FromMilliseconds(600)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            ((ScaleTransform)dot.RenderTransform).BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            ((ScaleTransform)dot.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }
    }

    /// <summary>Mostrador redondo: arco de Brasa a partir do topo, proporcional a 0-100.</summary>
    private static void SetDial(System.Windows.Shapes.Path arc, double pct)
    {
        const double c = 68, r = 62;   // o Path tem 136 px; o traco de 12 px fica centrado no raio 62
        pct = Math.Clamp(pct, 0, 100);
        if (pct == 0) { arc.Data = null; return; }
        double a = Math.Min(pct, 99.9) / 100.0 * 2 * Math.PI;
        var fig = new PathFigure { StartPoint = new Point(c, c - r), IsClosed = false };
        fig.Segments.Add(new ArcSegment(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new System.Windows.Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true));
        arc.Data = new PathGeometry(new[] { fig });
    }

    /// <summary>Fill a two-column bar grid to pct (0-100); col 0 holds the coloured fill.</summary>
    private static void SetBar(Grid bar, double pct)
    {
        pct = Math.Clamp(pct, 0, 100);
        bar.ColumnDefinitions[0].Width = new GridLength(pct, GridUnitType.Star);
        bar.ColumnDefinitions[1].Width = new GridLength(100 - pct, GridUnitType.Star);
    }

    private static void CheckOnly<T>(List<(ToggleButton btn, T val)> group, ToggleButton on)
    {
        foreach (var (btn, _) in group) btn.IsChecked = btn == on;
    }

    private void ApplyCustomFan(object sender, RoutedEventArgs e)
        => _engine?.SetFanCustom((int)CpuFanSlider.Value, (int)GpuFanSlider.Value);

    private bool _settingsInit;

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((ToggleButton)sender).Tag;
        foreach (var nb in new[] { NavDash, NavSensors, NavFans, NavBattery, NavLight, NavSystem, NavSettings }) nb.IsChecked = nb == sender;
        FrameworkElement target = tag switch
        {
            "Sensors" => PanelSensors, "Fans" => PanelFans, "Battery" => PanelBattery,
            "Light" => PanelLight, "System" => PanelSystem, "Settings" => PanelSettings, _ => PanelDash
        };
        var leaving = _shownPanel;
        _shownPanel = target;
        foreach (var panel in new FrameworkElement[] { PanelDash, PanelSensors, PanelFans, PanelBattery, PanelLight, PanelSystem, PanelSettings })
            panel.Visibility = panel == target || (panel == leaving && LiveMotion.Motion) ? Visibility.Visible : Visibility.Collapsed;

        if (tag == "Dash" && _graphDirty) Dispatcher.BeginInvoke(new Action(() => DrawGraph()), System.Windows.Threading.DispatcherPriority.Loaded);
        if (tag == "Sensors" && _engine != null)
        {
            if (_sensorRows.Count == 0) SensorsLoadingTxt.Visibility = Visibility.Visible;
            RefreshSensorsAsync();
        }
        if (tag == "System" && SystemList.ItemsSource == null) { try { SystemList.ItemsSource = SystemInfo.Read(); } catch { } }
        if (tag == "System") BuildSystemPanel();
        if (tag == "Battery") { try { BatteryStatsList.ItemsSource = BatteryInfo.Read(); } catch { } }
        if (tag == "Light") BuildLightPanel();
        if (tag == "Settings")
        {
            _settingsInit = true;
            _ = Task.Run(() => { try { return (bool?)Autostart.IsEnabled(); } catch { return null; } }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() => { _settingsInit = true; AutostartSwitch.IsOn = t.Result == true; _settingsInit = false; })));   // schtasks.exe: not on the UI thread
            ClosePsSwitch.IsOn = _engine?.ClosePredatorSenseOn ?? true;
            ClosePsSwitch.State = _engine != null ? SwitchState.Idle : SwitchState.Locked;
            HudSwitch.IsOn = _hud != null && _hud.IsVisible;
            BuildAppRules();
            try { var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; AboutVersionTxt.Text = Loc.T("win.predatorforge_v", v?.Major ?? 0, v?.Minor ?? 0, v?.Build ?? 0); } catch { }
            _settingsInit = false;
        }

        SwitchScreens(leaving, target);
    }

    private FrameworkElement? _shownPanel;
    private readonly Dictionary<FrameworkElement, LiveMotion.Tween> _screenTw = new();

    /// <summary>
    /// The screen that goes fades out in 100 ms (--e-in) while the new one comes in: opacity 0 to 1 and a rise of 8 px in 200 ms (--e-out).
    /// With "reduce motion" on the swap is immediate. A screen reached again before it finished leaving simply turns around.
    /// </summary>
    private void SwitchScreens(FrameworkElement? leaving, FrameworkElement entering)
    {
        // Skip translate/opacity animation when entering heavy virtualized Sensors table for instant 0-stutter switch.
        if (!LiveMotion.Motion || entering == PanelSensors)
        {
            if (leaving != null && leaving != entering) { leaving.Visibility = Visibility.Collapsed; leaving.Opacity = 1; }
            entering.Opacity = 1; entering.RenderTransform = Transform.Identity;
            return;
        }
        if (leaving != null && leaving != entering)
        {
            var old = leaving;
            var tw = new LiveMotion.Tween(v =>
            {
                if (old == _shownPanel) return;   // came back before it finished leaving
                old.Opacity = 1 - v;
                if (v >= 1 && old != _shownPanel) { old.Visibility = Visibility.Collapsed; old.Opacity = 1; }
            }, 100, LiveMotion.EaseIn);
            _screenTw[old] = tw;
            tw.To(0); tw.To(1);   // the first call places it, the second runs it
        }
        var move = new TranslateTransform(0, 8);
        entering.RenderTransform = move;
        entering.Opacity = 0;
        var inn = new LiveMotion.Tween(v => { entering.Opacity = v; move.Y = 8 * (1 - v); if (v >= 1) entering.RenderTransform = Transform.Identity; }, 200, LiveMotion.EaseOut);
        _screenTw[entering] = inn;
        inn.To(0); inn.To(1);
    }

    // ---- Iluminacao (RGB via LampArray onde existe; honesto onde nao) ----
    private bool _lightBuilt;
    private static readonly (string name, byte r, byte g, byte b)[] _swatches =
    {
        (Loc.T("win.brasa"), 242, 84, 45), ("Branco", 255, 255, 255), (Loc.T("win.vermelho"), 255, 0, 0), (Loc.T("win.amarelo"), 255, 200, 0),
        (Loc.T("win.verde"), 0, 255, 0), (Loc.T("win.ciano"), 0, 255, 255), (Loc.T("win.azul"), 0, 80, 255), (Loc.T("win.roxo"), 160, 0, 255),
        (Loc.T("win.rosa"), 255, 0, 160), (Loc.T("win.apagar"), 0, 0, 0),
    };

    private async void BuildLightPanel()
    {
        if (_lightBuilt) return;
        _lightBuilt = true;
        // Firmware Acer presente (ou modo demonstracao): teclado de 4 zonas. Senao, LampArray.
        if (_engine == null || _engine.ControlAvailable)
        {
            LightZones.Visibility = Visibility.Visible;
            LightZones.Children.Add(new LightingPanel(_engine, this));
            return;
        }
        Windows.Devices.Lights.LampArray? la = null;
        try { la = await KbLamp.GetKeyboardAsync(); } catch { }
        bool has = la != null && la.IsConnected;
        LightSwatches.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        LightFallback.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
        if (!has) return;

        LightStatus.Text = Loc.T("win.zonas", (object)(la!.LampCount), (object)(la.LampArrayKind));
        SwatchPanel.Children.Clear();
        foreach (var sw in _swatches)
        {
            var b = new System.Windows.Controls.Button
            {
                Width = 64, Height = 44, Margin = new Thickness(0, 0, 10, 10), Cursor = System.Windows.Input.Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(sw.r, sw.g, sw.b)),
                BorderBrush = (Brush)FindResource("Stroke"), BorderThickness = new Thickness(1),
                ToolTip = sw.name, Tag = sw, FocusVisualStyle = null,
            };
            b.Template = SwatchTemplate();
            b.Click += Swatch_Click;
            SwatchPanel.Children.Add(b);
        }
    }

    private static ControlTemplate SwatchTemplate()
    {
        var t = new ControlTemplate(typeof(System.Windows.Controls.Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        t.VisualTree = border;
        return t;
    }

    private async void Swatch_Click(object sender, RoutedEventArgs e)
    {
        var sw = ((((System.Windows.Controls.Button)sender).Tag) as (string name, byte r, byte g, byte b)?);
        if (sw is not { } c) return;
        try { var (ok, info) = await KbLamp.SetAllAsync(c.r, c.g, c.b); LightStatus.Text = ok ? $"Aplicado: {c.name}" : info; }
        catch (Exception ex) { LightStatus.Text = ex.Message; }
    }

    private void OpenPredator_Click(object sender, RoutedEventArgs e)
    {
        // UWP da Acer via AppsFolder (o URI predatorsense: abre a Store se nao tratado).
        const string aumid = "ULICTekInc.PredatorSenseforNotebook_nt9dgb7efx6bt!PredatorSense";
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{aumid}") { UseShellExecute = true }); }
        catch { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:personalization-lighting") { UseShellExecute = true }); } catch { } }
    }

    // ---- Fan Curve Editor (Forge UI v2 CurveEditor with safety floor + 90C thermal protection + live dot) ----
    private void SyncFanCurveEditor(bool? editableOverride = null)
    {
        if (FanCurveView == null) return;
        var prof = _engine?.FindFanProfile(_engine.ActiveFanProfile) ?? FanCurve.DefaultProfiles()[1];
        FanCurveView.Points = prof.Cpu.Select(p => new[] { p[0], p[1] }).ToArray();
        bool editable = editableOverride ?? (_engine?.Latest.CpuFanMode == AcerWmi.FanMode.Custom);
        FansCurveModeNote.Text = editable ? Loc.T("fans.curve_custom_note") : Loc.T("fans.curve_auto_note");
        FanCurveView.Move = editable && _engine != null
            ? (idx, temp, duty) =>
            {
                _engine.MoveFanPoint(_engine.ActiveFanProfile, "cpu", idx, temp, duty);
                var updated = _engine.FindFanProfile(_engine.ActiveFanProfile)?.Cpu;
                return updated != null && idx < updated.Length ? (updated[idx][0], updated[idx][1]) : (temp, duty);
            }
            : null;
        FanCurveView.InvalidateVisual();
    }

    private IntPtr _powerNotifyHandle;
    private System.Windows.Interop.HwndSource? _hwndSource;

    private const int HotkeyToggleHudId = 0x5046; // 'PF'
    private const int HotkeyBenchId = 0x5047;     // 'PG'
    private const uint ModControlShift = 0x0002 | 0x0004;
    private const uint VkO = 0x4F;
    private const uint VkR = 0x52;
    private const int WmHotkey = 0x0312;
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private void OnSourceInitializedPowerHook(object? sender, EventArgs e)
    {
        _hwndSource = System.Windows.Interop.HwndSource.FromVisual(this) as System.Windows.Interop.HwndSource;
        if (_hwndSource == null) return;
        _hwndSource.AddHook(PowerWndProc);
        _powerNotifyHandle = LightAutomation.RegisterDisplayPower(_hwndSource.Handle);
        try { RegisterHotKey(_hwndSource.Handle, HotkeyToggleHudId, ModControlShift, VkO); } catch { }
        try { RegisterHotKey(_hwndSource.Handle, HotkeyBenchId, ModControlShift, VkR); } catch { }
    }

    private void OnClosedPowerHook(object? sender, EventArgs e)
    {
        if (_hwndSource != null)
        {
            try { UnregisterHotKey(_hwndSource.Handle, HotkeyToggleHudId); } catch { }
            try { UnregisterHotKey(_hwndSource.Handle, HotkeyBenchId); } catch { }
        }
        LightAutomation.UnregisterDisplayPower(_powerNotifyHandle);
        _powerNotifyHandle = IntPtr.Zero;
        if (_hwndSource != null) { _hwndSource.RemoveHook(PowerWndProc); _hwndSource = null; }
    }

    private IntPtr PowerWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey)
        {
            int id = wParam.ToInt32();
            if (id == HotkeyToggleHudId) { SetHudVisible(_hud == null || !_hud.IsVisible); handled = true; return IntPtr.Zero; }
            if (id == HotkeyBenchId) { ToggleBenchmark(); handled = true; return IntPtr.Zero; }
        }
        LightAutomation.HandlePowerMessage(msg, wParam, lParam);
        return IntPtr.Zero;
    }

    // ---- Per-app thermal profile rules (Settings) ----
    private readonly List<AppProfileRule> _demoAppRules = new();
    private static readonly AcerWmi.Profile[] AllProfiles =
    {
        AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco,
    };

    private List<AppProfileRule> ReadAppRules() => _engine != null ? _engine.AppProfileRules.ToList() : _demoAppRules.ToList();
    private void SaveAppRules(List<AppProfileRule> list)
    {
        if (_engine != null) _engine.SetAppProfileRules(list);
        else { _demoAppRules.Clear(); _demoAppRules.AddRange(list); }
    }

    private void AddAppRule_Click(object sender, RoutedEventArgs e)
    {
        var list = ReadAppRules();
        if (list.Count >= 24) return;
        list.Add(new AppProfileRule("", AcerWmi.Profile.Performance.ToString(), Enabled: true));
        SaveAppRules(list);
        BuildAppRules();
    }

    private void BuildAppRules()
    {
        if (AppRulesList == null) return;
        AppRulesList.Children.Clear();
        var list = ReadAppRules();
        if (list.Count == 0)
        {
            AppRulesList.Children.Add(new TextBlock
            {
                Text = Loc.T("apprule.none"), Foreground = (Brush)FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 0, 0, 6),
            });
            return;
        }
        var profiles = (_engine?.Supported is { Count: > 0 } sup ? sup.ToArray() : AllProfiles);
        var profileLabels = profiles.Select(ProfileLabel).ToList();
        var ghost = (Style)FindResource("Ghost");
        for (int idx = 0; idx < list.Count; idx++)
        {
            int i = idx;
            var r = list[i];
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var sw = new RockerSwitch { IsOn = r.Enabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            System.Windows.Automation.AutomationProperties.SetName(sw, Loc.T("apprule.on"));
            sw.Requested += want => { list[i] = list[i] with { Enabled = want }; sw.IsOn = want; SaveAppRules(list); };

            var procBox = new System.Windows.Controls.TextBox
            {
                Text = r.ProcessName, MinWidth = 140, Margin = new Thickness(0, 0, 10, 0),
                ToolTip = Loc.T("apprule.process_hint"),
            };
            procBox.LostFocus += (_, _) => { list[i] = list[i] with { ProcessName = procBox.Text.Trim() }; SaveAppRules(list); };

            int selIdx = Array.FindIndex(profiles, p => string.Equals(p.ToString(), r.ProfileName, StringComparison.OrdinalIgnoreCase));
            var profBox = new System.Windows.Controls.ComboBox
            {
                ItemsSource = profileLabels, SelectedIndex = Math.Max(0, selIdx), MinWidth = 150, Margin = new Thickness(0, 0, 10, 0),
            };
            LiveMotion.AnimateDropdown(profBox);
            profBox.SelectionChanged += (_, _) =>
            {
                if (profBox.SelectedIndex >= 0 && profBox.SelectedIndex < profiles.Length)
                {
                    list[i] = list[i] with { ProfileName = profiles[profBox.SelectedIndex].ToString() };
                    SaveAppRules(list);
                }
            };

            var del = new System.Windows.Controls.Button { Content = Loc.T("light.remover"), Style = ghost, FontSize = 12 };
            del.Click += (_, _) => { list.RemoveAt(i); SaveAppRules(list); BuildAppRules(); };

            Grid.SetColumn(sw, 0); row.Children.Add(sw);
            Grid.SetColumn(procBox, 1); row.Children.Add(procBox);
            Grid.SetColumn(profBox, 2); row.Children.Add(profBox);
            Grid.SetColumn(del, 3); row.Children.Add(del);
            AppRulesList.Children.Add(row);
        }
    }

    // ---- Async Virtualized HWMonitor-style Sensors Table (zero UI-thread freeze, collapsible groups, Reset Min/Max) ----
    private readonly System.Collections.ObjectModel.ObservableCollection<SensorRowVm> _sensorRows = new();
    private readonly Dictionary<string, SensorRowVm> _sensorRowMap = new();
    private readonly HashSet<string> _collapsedSensorGroups = new(StringComparer.OrdinalIgnoreCase);
    private List<SensorGroup> _lastSensorGroups = new();
    private readonly List<(ToggleButton btn, string cat)> _sensorCatBtns = new();
    private string _sensorCatFilter = "all";
    private int _sensorsBusy;
    private bool _sensorsPaused;
    private long _lastSensorsFetchTick;

    private void SensorsSearch_Changed(object sender, TextChangedEventArgs e)
    {
        SensorsSearchHint.Visibility = string.IsNullOrEmpty(SensorsSearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        RebuildSensorView(forceRebuild: true);
    }

    private void SensorGroupHeader_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string gKey && !string.IsNullOrEmpty(gKey))
        {
            if (!_collapsedSensorGroups.Remove(gKey)) _collapsedSensorGroups.Add(gKey);
            RebuildSensorView(forceRebuild: true);
        }
    }

    private void SensorsResetMinMax_Click(object sender, RoutedEventArgs e)
    {
        if (_engine == null) return;
        _ = Task.Run(() => _engine.ResetSensorsMinMax()).ContinueWith(_ => Dispatcher.BeginInvoke(new Action(() => RefreshSensorsAsync(force: true))));
    }

    private void SensorsPause_Click(object sender, RoutedEventArgs e)
    {
        _sensorsPaused = SensorsPauseBtn.IsChecked == true;
        SensorsPauseBtn.Content = _sensorsPaused ? Loc.T("sensors.resume") : Loc.T("sensors.pause");
        if (!_sensorsPaused) RefreshSensorsAsync(force: true);
    }

    private void RefreshSensorsAsync(bool force = false)
    {
        if (_engine == null) return;
        long now = Environment.TickCount64;
        if (!force && _lastSensorsFetchTick != 0 && (now - _lastSensorsFetchTick) < 2500) return;
        if (Interlocked.CompareExchange(ref _sensorsBusy, 1, 0) != 0) return;
        _lastSensorsFetchTick = now;
        _ = Task.Run(() =>
        {
            try { return (_engine.SensorTree(), _engine.HasLhmCpuTemp); }
            catch { return (new List<SensorGroup>(), true); }
        }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                var (groups, hasCpu) = t.Result;
                _lastSensorGroups = groups;
                SensorsLoadingTxt.Visibility = Visibility.Collapsed;
                SensorsDiagBanner.Visibility = !hasCpu ? Visibility.Visible : Visibility.Collapsed;
                RebuildSensorCategories(groups);
                RebuildSensorView(forceRebuild: false);
            }
            finally { Interlocked.Exchange(ref _sensorsBusy, 0); }
        })));
    }

    private void RebuildSensorCategories(List<SensorGroup> groups)
    {
        var cats = groups.Select(g => g.Type).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existing = _sensorCatBtns.Skip(1).Select(x => x.cat).ToList();
        if (_sensorCatBtns.Count > 0 && existing.SequenceEqual(cats, StringComparer.OrdinalIgnoreCase)) return;

        var seg = (Style)FindResource("Seg");
        _sensorCatBtns.Clear();
        SensorsCatPanel.Children.Clear();
        void AddChip(string key, string label)
        {
            var k = key;
            var b = new ToggleButton { Content = label, Style = seg, FontSize = 12, Padding = new Thickness(12, 5, 12, 5), IsChecked = k == _sensorCatFilter };
            b.Click += (_, _) =>
            {
                _sensorCatFilter = k;
                foreach (var (btn, c) in _sensorCatBtns) btn.IsChecked = c == k;
                RebuildSensorView(forceRebuild: true);
            };
            _sensorCatBtns.Add((b, k));
            SensorsCatPanel.Children.Add(b);
        }
        AddChip("all", Loc.T("light.filter_all"));
        foreach (var c in cats) AddChip(c, c);
    }

    private void RebuildSensorView(bool forceRebuild)
    {
        string q = SensorsSearchBox?.Text.Trim() ?? "";
        var desired = new List<(string key, string name, string cat, bool isHeader, string val, string min, string max, float? tempC, string groupKey, bool expanded, int childCount)>();
        int dataCount = 0;

        foreach (var g in _lastSensorGroups)
        {
            if (_sensorCatFilter != "all" && !string.Equals(g.Type, _sensorCatFilter, StringComparison.OrdinalIgnoreCase)) continue;
            var rows = q.Length == 0
                ? g.Rows
                : g.Rows.Where(r => r.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || g.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || g.Type.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            if (rows.Count == 0) continue;
            bool expanded = q.Length > 0 || !_collapsedSensorGroups.Contains(g.Name);
            desired.Add(($"H:{g.Name}", g.Name, g.Type, true, "", "", "", null, g.Name, expanded, rows.Count));
            dataCount += rows.Count;
            if (!expanded) continue;
            foreach (var r in rows)
                desired.Add(($"D:{g.Name}:{r.Name}", r.Name, g.Type, false, r.Value, r.Min, r.Max, r.TempC, g.Name, true, 0));
        }

        SensorsCountTxt.Text = Loc.T("sensors.count", dataCount);

        bool sameStructure = !forceRebuild && desired.Count == _sensorRows.Count;
        if (sameStructure)
        {
            for (int i = 0; i < desired.Count; i++)
                if (_sensorRows[i].Key != desired[i].key) { sameStructure = false; break; }
        }

        if (sameStructure)
        {
            for (int i = 0; i < desired.Count; i++)
            {
                if (desired[i].isHeader) continue;
                var vm = _sensorRows[i];
                vm.Value = desired[i].val;
                vm.Min = desired[i].min;
                vm.Max = desired[i].max;
                vm.ValueBrush = SensorRowVm.BrushForTemp(desired[i].tempC);
            }
            return;
        }

        _sensorRows.Clear();
        _sensorRowMap.Clear();
        foreach (var d in desired)
        {
            var vm = new SensorRowVm(d.key, d.name, d.cat, d.isHeader, d.val, d.min, d.max, d.tempC, d.groupKey, d.expanded, d.childCount);
            _sensorRows.Add(vm);
            _sensorRowMap[d.key] = vm;
        }
    }

    // ---- Multi-Sensor Fan Curve Source + Hysteresis ----
    private bool _fanTuningInit;
    private static readonly string[] FanSourceCodes = { "max", "cpu", "gpu" };

    private void FillFanCurveTuning()
    {
        if (FanSourceBox == null || FanHystSlider == null) return;
        _fanTuningInit = true;
        FanSourceBox.ItemsSource = new[]
        {
            Loc.T("fans.source_max"),
            Loc.T("fans.source_cpu"),
            Loc.T("fans.source_gpu"),
        };
        string src = _engine?.FanCurveSource ?? "max";
        int idx = Array.IndexOf(FanSourceCodes, src);
        FanSourceBox.SelectedIndex = idx >= 0 ? idx : 0;
        int hyst = _engine?.FanHysteresisC ?? 3;
        FanHystSlider.Value = Math.Clamp(hyst, 0, 8);
        FanHystLbl.Text = Loc.T("fans.hysteresis_val", (int)FanHystSlider.Value);
        _fanTuningInit = false;
    }

    private void FanCurveTuning_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_fanTuningInit) PushFanCurveTuning();
    }

    private void PushFanCurveTuning()
    {
        if (_engine == null || FanSourceBox.SelectedIndex < 0) return;
        string src = FanSourceCodes[Math.Clamp(FanSourceBox.SelectedIndex, 0, FanSourceCodes.Length - 1)];
        _engine.UpdateFanCurveTuning(src, (int)FanHystSlider.Value);
    }

    // ---- Gaming FPS & Live Metrics Overlay (Forge UI v2 + ETW DXGI + Full User Customization) ----
    private HudWindow? _hud;
    private bool _hudInit;
    private static readonly string[] HudAccentHexes = { "F2542D", "4ADE80", "38BDF8", "E8B931", "ECE6DA" };
    private static readonly string[] HudScaleCodes = { "small", "normal", "large" };

    private void DashHudQuick_Click(object sender, RoutedEventArgs e) => SetHudVisible(_hud == null || !_hud.IsVisible);

    private void BenchToggle_Click(object sender, RoutedEventArgs e) => ToggleBenchmark();

    private void ToggleBenchmark()
    {
        if (_engine == null) return;
        if (!_engine.IsBenchmarkRecording)
        {
            if (_hud == null || !_hud.IsVisible) SetHudVisible(true);
            _engine.StartBenchmark();
            if (BenchToggleBtn != null) BenchToggleBtn.Content = "Parar Benchmark (Ctrl+Shift+R)";
            if (BenchResultTxt != null) { BenchResultTxt.Text = "Gravando sessão de FPS... pressione Ctrl+Shift+R para finalizar e salvar o CSV."; BenchResultTxt.Visibility = Visibility.Visible; }
        }
        else
        {
            var r = _engine.StopBenchmark();
            if (BenchToggleBtn != null) BenchToggleBtn.Content = "Gravar Benchmark (Ctrl+Shift+R)";
            if (r is { } res && BenchResultTxt != null)
            {
                BenchResultTxt.Text = res.FrameCount > 0
                    ? $"Salvo ({res.DurationSec:0.1}s · {res.FrameCount} quadros): Média {res.AvgFps} FPS · 1% Low {res.OnePctLow} · 0.1% Low {res.PointOnePctLow} · P99 {res.P99Ms:0.1} ms  [{System.IO.Path.GetFileName(res.CsvPath)}]"
                    : "Sessão encerrada sem quadros DXGI capturados (abra um jogo/app acelerado por GPU).";
                BenchResultTxt.Visibility = Visibility.Visible;
            }
        }
    }

    private void OpenBenchFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(FpsMonitor.BenchmarksDir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", FpsMonitor.BenchmarksDir) { UseShellExecute = true });
        }
        catch { }
    }

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (CheckUpdateBtn == null || UpdateStatusTxt == null) return;
        CheckUpdateBtn.IsEnabled = false;
        UpdateStatusTxt.Text = "Verificando...";
        try
        {
            var cur = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            string curTag = cur != null ? $"v{cur.Major}.{cur.Minor}.{cur.Build}" : "v2.5.0";
            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PredatorForge");
            var resp = await http.GetAsync("https://api.github.com/repos/Paulothedeveloper/PredatorForge/releases/latest");
            if (!resp.IsSuccessStatusCode)
            {
                UpdateStatusTxt.Text = $"Versão atual: {curTag} (repositório privado ou sem release pública).";
            }
            else
            {
                var json = await resp.Content.ReadAsStringAsync();
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                string latest = doc.RootElement.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? curTag) : curTag;
                UpdateStatusTxt.Text = string.Equals(latest, curTag, StringComparison.OrdinalIgnoreCase)
                    ? $"Você já está na última versão ({curTag})."
                    : $"Nova versão disponível: {latest} (atual: {curTag}).";
            }
        }
        catch
        {
            UpdateStatusTxt.Text = "Sem conexão para verificar atualizações agora.";
        }
        finally { CheckUpdateBtn.IsEnabled = true; }
    }

    private void FillHudConfig()
    {
        if (HudLayoutBox == null || HudOpacitySlider == null) return;
        _hudInit = true;
        HudLayoutBox.ItemsSource = new[] { Loc.T("hud.layout_pro"), Loc.T("hud.layout_compact") };
        HudLayoutBox.SelectedIndex = (_engine?.HudLayout ?? "pro") == "compact" ? 1 : 0;

        HudAccentBox.ItemsSource = new[] { "Brasa (#F2542D)", "Esmeralda (#4ADE80)", "Ciano (#38BDF8)", "Âmbar (#E8B931)", "Papel (#ECE6DA)" };
        int aIdx = Array.IndexOf(HudAccentHexes, _engine?.HudAccentHex ?? "F2542D");
        HudAccentBox.SelectedIndex = aIdx >= 0 ? aIdx : 0;

        HudScaleBox.ItemsSource = new[] { Loc.T("hud.scale_small"), Loc.T("hud.scale_normal"), Loc.T("hud.scale_large") };
        int sIdx = Array.IndexOf(HudScaleCodes, _engine?.HudScale ?? "normal");
        HudScaleBox.SelectedIndex = sIdx >= 0 ? sIdx : 1;

        HudClickThroughSwitch.IsOn = _engine?.HudClickThrough ?? false;
        int op = _engine?.HudOpacity ?? 92;
        HudOpacitySlider.Value = Math.Clamp(op, 45, 100);
        HudOpacityLbl.Text = Loc.T("hud.opacity_val", (int)HudOpacitySlider.Value);

        if (HudMetricChips != null)
        {
            HudMetricChips.Children.Clear();
            var seg = (Style)FindResource("Seg");
            void AddMetric(string label, Func<bool> get, Action<bool> set)
            {
                var b = new ToggleButton { Content = label, Style = seg, FontSize = 12, Padding = new Thickness(11, 5, 11, 5), IsChecked = get() };
                b.Click += (_, _) => { set(b.IsChecked == true); ApplyHudConfig(); };
                HudMetricChips.Children.Add(b);
            }
            AddMetric("FPS / 1% Low", () => _engine?.HudShowFps ?? true, v => { if (_engine != null) _engine.HudShowFps = v; });
            AddMetric("Frametime Graph", () => _engine?.HudShowGraph ?? true, v => { if (_engine != null) _engine.HudShowGraph = v; });
            AddMetric("CPU", () => _engine?.HudShowCpu ?? true, v => { if (_engine != null) _engine.HudShowCpu = v; });
            AddMetric("GPU", () => _engine?.HudShowGpu ?? true, v => { if (_engine != null) _engine.HudShowGpu = v; });
            AddMetric("RAM", () => _engine?.HudShowRam ?? true, v => { if (_engine != null) _engine.HudShowRam = v; });
            AddMetric("Fans", () => _engine?.HudShowFans ?? true, v => { if (_engine != null) _engine.HudShowFans = v; });
            AddMetric("Ping (ms)", () => _engine?.HudShowPing ?? true, v => { if (_engine != null) _engine.HudShowPing = v; });
            AddMetric("Perfil", () => _engine?.HudShowProfile ?? true, v => { if (_engine != null) _engine.HudShowProfile = v; });
        }
        _hudInit = false;
    }

    private void HudConfig_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_hudInit) return;
        if (_engine != null)
        {
            if (HudLayoutBox.SelectedIndex >= 0) _engine.HudLayout = HudLayoutBox.SelectedIndex == 1 ? "compact" : "pro";
            if (HudAccentBox.SelectedIndex >= 0) _engine.HudAccentHex = HudAccentHexes[Math.Clamp(HudAccentBox.SelectedIndex, 0, HudAccentHexes.Length - 1)];
            if (HudScaleBox.SelectedIndex >= 0) _engine.HudScale = HudScaleCodes[Math.Clamp(HudScaleBox.SelectedIndex, 0, HudScaleCodes.Length - 1)];
        }
        ApplyHudConfig();
    }

    private void ApplyHudConfig()
    {
        if (_hud == null) return;
        _hud.Configure(new HudOptions(
            Layout: _engine?.HudLayout ?? (HudLayoutBox?.SelectedIndex == 1 ? "compact" : "pro"),
            ClickThrough: _engine?.HudClickThrough ?? (HudClickThroughSwitch?.IsOn ?? false),
            OpacityPct: _engine?.HudOpacity ?? (int)(HudOpacitySlider?.Value ?? 92),
            ShowFps: _engine?.HudShowFps ?? true,
            ShowGraph: _engine?.HudShowGraph ?? true,
            ShowCpu: _engine?.HudShowCpu ?? true,
            ShowGpu: _engine?.HudShowGpu ?? true,
            ShowRam: _engine?.HudShowRam ?? true,
            ShowFans: _engine?.HudShowFans ?? true,
            ShowPing: _engine?.HudShowPing ?? true,
            ShowProfile: _engine?.HudShowProfile ?? true,
            AccentHex: _engine?.HudAccentHex ?? "F2542D",
            Scale: _engine?.HudScale ?? "normal"));
    }

    public void SetHudVisible(bool show)
    {
        if (_engine != null) _engine.HudVisible = show;
        if (HudSwitch != null) HudSwitch.IsOn = show;
        if (show)
        {
            _engine?.EnsureFpsMonitor(true);
            if (_hud == null)
            {
                var (left, top) = _engine?.HudPosition ?? ((double?)null, (double?)null);
                _hud = new HudWindow(left, top, _engine != null ? () => _engine.ReadFps() : null, (l, t) => _engine?.SaveHudPosition(l, t));
            }
            ApplyHudConfig();
            if (_engine != null) _hud.UpdateSnapshot(_engine.Latest, ProfileLabel(_engine.Latest.Profile));
            _hud.Show();
        }
        else
        {
            _hud?.Hide();
        }
    }

    public void CloseHud()
    {
        if (_hud != null) { _hud.Close(); _hud = null; }
    }

    // ---- Configurable Auto Performance (ThermalBrain) in Ventoinhas ----
    private bool _brainInit;
    private static readonly AcerWmi.Profile[] BoostChoices = { AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo };
    private static readonly AcerWmi.Profile[] CalmChoices = { AcerWmi.Profile.Balanced, AcerWmi.Profile.Quiet, AcerWmi.Profile.Eco };

    private void FillBrainConfig()
    {
        if (BrainBoostBox == null || BrainCalmBox == null) return;
        _brainInit = true;
        BrainBoostBox.ItemsSource = BoostChoices.Select(ProfileLabel).ToList();
        BrainCalmBox.ItemsSource = CalmChoices.Select(ProfileLabel).ToList();
        string boost = _engine?.BrainBoostProfile ?? "Performance";
        string calm = _engine?.BrainCalmProfile ?? "Balanced";
        int load = _engine?.BrainLoadThreshold ?? 70;
        int cool = _engine?.BrainCooldownSec ?? 30;
        BrainBoostBox.SelectedIndex = Math.Max(0, Array.FindIndex(BoostChoices, p => string.Equals(p.ToString(), boost, StringComparison.OrdinalIgnoreCase)));
        BrainCalmBox.SelectedIndex = Math.Max(0, Array.FindIndex(CalmChoices, p => string.Equals(p.ToString(), calm, StringComparison.OrdinalIgnoreCase)));
        BrainLoadSlider.Value = Math.Clamp(load, 40, 95);
        BrainCooldownSlider.Value = Math.Clamp(cool, 10, 120);
        BrainLoadLbl.Text = Loc.T("fans.brain_load_val", (int)BrainLoadSlider.Value);
        BrainCooldownLbl.Text = Loc.T("fans.brain_cooldown_val", (int)BrainCooldownSlider.Value);
        _brainInit = false;
    }

    private void BrainConfig_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_brainInit) PushBrainConfig();
    }

    private void PushBrainConfig()
    {
        if (_engine == null || BrainBoostBox.SelectedIndex < 0 || BrainCalmBox.SelectedIndex < 0) return;
        string boost = BoostChoices[Math.Clamp(BrainBoostBox.SelectedIndex, 0, BoostChoices.Length - 1)].ToString();
        string calm = CalmChoices[Math.Clamp(BrainCalmBox.SelectedIndex, 0, CalmChoices.Length - 1)].ToString();
        _engine.UpdateBrainConfig(boost, calm, (int)BrainLoadSlider.Value, (int)BrainCooldownSlider.Value);
    }

    private bool _powerDispInit;
    private void FillPowerDisplayControls()
    {
        _powerDispInit = true;
        var (minHz, maxHz) = DisplayHz.GetMinMaxHz();
        int curHz = DisplayHz.GetCurrentHz();
        if (SetMinHzBtn != null) SetMinHzBtn.Content = $"{minHz} Hz";
        if (SetMaxHzBtn != null) SetMaxHzBtn.Content = $"{maxHz} Hz";
        if (AutoHzStatusTxt != null)
            AutoHzStatusTxt.Text = $"Tela atual: {(curHz > 0 ? curHz + " Hz" : "--")} · Baixa automaticamente para {minHz} Hz na bateria e volta para {maxHz} Hz na tomada (API Win32 segura).";
        if (AutoHzSwitch != null)
        {
            AutoHzSwitch.IsOn = _engine?.AutoDisplayHz ?? false;
            AutoHzSwitch.Requested += want =>
            {
                if (_powerDispInit) return;
                if (_engine != null) _engine.AutoDisplayHz = want;
                AutoHzSwitch.IsOn = want;
                RefreshHzLabel();
            };
        }
        if (CpuBoostBox != null)
        {
            CpuBoostBox.ItemsSource = CpuBoost.Modes.Select(m => m.Label).ToList();
            int cur = CpuBoost.GetCurrentMode();
            int idx = Array.FindIndex(CpuBoost.Modes, m => m.Mode == cur);
            CpuBoostBox.SelectedIndex = idx >= 0 ? idx : CpuBoost.Modes.Length - 1;
        }
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;
        Closed += (_, _) => Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _powerDispInit = false;
    }

    private void OnPowerModeChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.StatusChange && _engine?.AutoDisplayHz == true)
        {
            _engine.ApplyAutoDisplayHz();
            Dispatcher.BeginInvoke(new Action(RefreshHzLabel));
        }
    }

    private void RefreshHzLabel()
    {
        var (minHz, maxHz) = DisplayHz.GetMinMaxHz();
        int curHz = DisplayHz.GetCurrentHz();
        if (AutoHzStatusTxt != null)
            AutoHzStatusTxt.Text = $"Tela atual: {(curHz > 0 ? curHz + " Hz" : "--")} · Baixa automaticamente para {minHz} Hz na bateria e volta para {maxHz} Hz na tomada (API Win32 segura).";
    }

    private void SetMinHz_Click(object sender, RoutedEventArgs e)
    {
        var (minHz, _) = DisplayHz.GetMinMaxHz();
        if (DisplayHz.SetHz(minHz)) RefreshHzLabel();
    }

    private void SetMaxHz_Click(object sender, RoutedEventArgs e)
    {
        var (_, maxHz) = DisplayHz.GetMinMaxHz();
        if (DisplayHz.SetHz(maxHz)) RefreshHzLabel();
    }

    private void CpuBoost_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_powerDispInit || CpuBoostBox.SelectedIndex < 0 || CpuBoostBox.SelectedIndex >= CpuBoost.Modes.Length) return;
        int mode = CpuBoost.Modes[CpuBoostBox.SelectedIndex].Mode;
        Task.Run(() => CpuBoost.SetMode(mode));
    }

    private void HudCorner_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.Tag is not string corner) return;
        if (_hud == null || !_hud.IsVisible) SetHudVisible(true);
        _hud?.SnapToCorner(corner);
    }

    private int _tutStep;
    private static readonly (string Title, string Body)[] TutorialSteps =
    {
        ("1. Controle real do Predator Helios Neo 16",
         "O PredatorForge conversa direto com o firmware Acer WMI sem serviços pesados em segundo plano.\n\nNo Painel você alterna Perfis Térmicos (Silencioso, Equilibrado, Desempenho, Turbo) e acompanha CPU, GPU, RAM e Ventoinhas ao vivo."),
        ("2. Teclado 4 Zonas com 149 efeitos compatíveis",
         "Na aba Iluminação você tem 8 animações exclusivas de 4 zonas + 16 efeitos Nitro 4Z + modos nativos e reativos ao som/teclas, todos projetados exatamente como aparecem no teclado físico.\n\nVocê pode criar cenas e regras automáticas (jogos, bateria, temperatura)."),
        ("3. Ventoinhas com Curva Mista + Histerese",
         "Em Ventoinhas você controla RPM manual, Turbo ou Curvas Personalizadas usando o maior sensor (CPU ou GPU) com histerese configurável para evitar sobe-e-desce de ruído.\n\nEm Sensores você vê a árvore completa estilo HWMonitor com Mín/Máx e pausa."),
        ("4. Overlay Gamer de FPS (Ctrl+Shift+O)",
         "Em Ajustes (ou no botão rápido do Painel e na bandeja), ative o Overlay nativo de FPS, 1% Low, Frametime, CPU/GPU/RAM/Fans e Ping — 100% seguro para anti-cheat (ETW DXGI sem injeção de DLL).\n\nUse os botões Sup. Esq / Dir / Inf. Esq / Dir para posicionar, ou desative Click-Through para arrastar livremente. Você pode rever este tutorial em Ajustes > Sobre.")
    };

    private void OpenTutorial()
    {
        _tutStep = 0;
        RenderTutorialStep();
        TutorialOverlay.Visibility = Visibility.Visible;
    }

    private void RenderTutorialStep()
    {
        var (title, body) = TutorialSteps[_tutStep];
        TutStepTag.Text = $"PASSO {_tutStep + 1} DE {TutorialSteps.Length}";
        TutTitleTxt.Text = title;
        TutBodyTxt.Text = body;
        TutPrevBtn.Visibility = _tutStep == 0 ? Visibility.Hidden : Visibility.Visible;
        TutNextBtn.Content = _tutStep == TutorialSteps.Length - 1 ? "Concluir" : "Próximo";
    }

    private void OpenTutorial_Click(object sender, RoutedEventArgs e) => OpenTutorial();
    private void TutPrev_Click(object sender, RoutedEventArgs e) { if (_tutStep > 0) { _tutStep--; RenderTutorialStep(); } }
    private void TutNext_Click(object sender, RoutedEventArgs e)
    {
        if (_tutStep < TutorialSteps.Length - 1) { _tutStep++; RenderTutorialStep(); }
        else CloseTutorial();
    }
    private void TutClose_Click(object sender, RoutedEventArgs e) => CloseTutorial();
    private void CloseTutorial()
    {
        TutorialOverlay.Visibility = Visibility.Collapsed;
        if (_engine != null) _engine.TutorialCompleted = true;
    }

    private void WinMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void WinMax_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void WinClose_Click(object sender, RoutedEventArgs e) => Close(); // interceptado pelo App -> bandeja

    private void SyncWindowChromeState()
    {
        bool max = WindowState == WindowState.Maximized;
        // WindowStyle=None extends slightly past screen bounds when maximized; 7px frame padding keeps content inside work area.
        WindowFrame.Padding = max ? new Thickness(7) : new Thickness(0);
        MaxGlyph.Data = Geometry.Parse(max
            ? "M2.5,0.5 L9.5,0.5 L9.5,7.5 M0.5,2.5 L7.5,2.5 L7.5,9.5 L0.5,9.5 Z"
            : "M0.5,0.5 L9.5,0.5 L9.5,9.5 L0.5,9.5 Z");
    }
}

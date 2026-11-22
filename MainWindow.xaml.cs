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

    private static readonly Dictionary<AcerWmi.Profile, string> ProfileLabels = new()
    {
        [AcerWmi.Profile.Quiet] = "Silencioso",
        [AcerWmi.Profile.Balanced] = "Equilibrado",
        [AcerWmi.Profile.Performance] = "Performance",
        [AcerWmi.Profile.Turbo] = "Turbo",
        [AcerWmi.Profile.Eco] = "Eco",
    };

    public MainWindow(Engine? engine = null, Snapshot? demo = null, string? startPanel = null, List<SensorGroup>? demoSensors = null)
    {
        StartupTrace.Mark("MainWindow: InitializeComponent begin");
        InitializeComponent();
        StartupTrace.Mark("MainWindow: InitializeComponent done");
        _engine = engine;
        if (demoSensors != null) SensorsList.ItemsSource = demoSensors;

        var supported = engine?.Supported ?? demo?.Supported
            ?? new[] { AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco };

        var seg = (Style)FindResource("Seg");
        foreach (var p in supported)
        {
            var b = new ToggleButton { Content = ProfileLabels.GetValueOrDefault(p, p.ToString()), Style = seg };
            var prof = p;
            b.Click += (_, _) => { CheckOnly(_profileBtns, b); _engine?.SetProfile(prof); };
            _profileBtns.Add((b, p));
            ProfilePanel.Children.Add(b);
        }

        foreach (var (label, mode) in new[]
        {
            ("Automático", AcerWmi.FanMode.Auto), ("Turbo", AcerWmi.FanMode.Turbo), ("Personalizado", AcerWmi.FanMode.Custom)
        })
        {
            var b = new ToggleButton { Content = label, Style = seg };
            var m = mode;
            b.Click += (_, _) =>
            {
                CheckOnly(_fanBtns, b);
                CustomFanPanel.Visibility = m == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
                AutoNotePanel.Visibility = m == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
                // Custom applies the current slider values immediately so the poll keeps it
                // selected (otherwise _fanMode stayed unchanged and the next refresh reverted it).
                if (m == AcerWmi.FanMode.Custom) _engine?.SetFanCustom((int)CpuFanSlider.Value, (int)GpuFanSlider.Value);
                else _engine?.SetFans(m);
            };
            _fanBtns.Add((b, m));
            FanPanel.Children.Add(b);
        }

        foreach (var name in (engine?.FanProfiles ?? FanCurve.DefaultProfiles()).Select(p => p.Name))
        {
            var b = new ToggleButton { Content = name, Style = seg };
            var n = name;
            b.Click += (_, _) => { CheckOnly(_presetBtns, b); _engine?.SelectFanProfile(n); DrawCurve(); };
            _presetBtns.Add((b, name));
            PresetPanel.Children.Add(b);
        }

        CpuFanSlider.ValueChanged += (_, _) => CpuSliderLbl.Text = $"CPU  {(int)CpuFanSlider.Value}%";
        GpuFanSlider.ValueChanged += (_, _) => GpuSliderLbl.Text = $"GPU  {(int)GpuFanSlider.Value}%";

        if (engine?.SettingsProblem is { } problem)
        {
            SettingsBannerText.Text = problem + " O arquivo continua como estava; corrija-o ou apague-o para voltar a salvar.";
            SettingsBanner.Visibility = Visibility.Visible;
        }

        StartupTrace.Mark("MainWindow: controls built");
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

    private bool _starting;
    /// <summary>While the engine does its start-up firmware work the sidebar says so (the window is already usable).</summary>
    public void SetStarting(bool on) { _starting = on; if (on) SideStatus.Text = "iniciando: lendo o firmware..."; }

    private void Apply(Snapshot s)
    {
        _applying = true;
        CpuTempTxt.Text = s.CpuTemp.ToString();
        GpuTempTxt.Text = s.GpuTemp.ToString();
        SetDial(CpuDial, s.CpuTemp);
        SetDial(GpuDial, s.GpuTemp);
        SetBar(CpuLoadBar, s.CpuLoad);
        SetBar(GpuLoadBar, s.GpuLoad);
        CpuLoadTxt.Text = $"{s.CpuLoad} %";
        GpuLoadTxt.Text = $"{s.GpuLoad} %";
        CpuFanTxt.Text = $"{s.CpuFan:N0} rpm";
        GpuFanTxt.Text = $"{s.GpuFan:N0} rpm";
        CpuSubTxt.Text = "Barra: carga do processador.";
        GpuSubTxt.Text = s.GpuHotspot > 0 ? $"{s.GpuClock} MHz   ·   ponto mais quente {s.GpuHotspot} °C" : $"{s.GpuClock} MHz";

        Push(_cpuHist, s.CpuTemp); Push(_gpuHist, s.GpuTemp);
        Push(_cpuLoadHist, s.CpuLoad); Push(_gpuLoadHist, s.GpuLoad);
        DrawGraph();

        foreach (var (btn, p) in _profileBtns) btn.IsChecked = p == s.Profile;
        foreach (var (btn, m) in _fanBtns) btn.IsChecked = m == s.CpuFanMode;
        foreach (var (btn, name) in _presetBtns) btn.IsChecked = name == s.CurvePreset;
        CustomFanPanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
        AutoNotePanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
        BrainChk.IsChecked = s.BrainOn;
        if (s.BatteryLimiter is { } lim) BatteryChk.IsChecked = lim;

        string fanLabel = s.CpuFanMode == AcerWmi.FanMode.Auto ? "Automático"
                        : s.CpuFanMode == AcerWmi.FanMode.Turbo ? "Turbo" : "Personalizado";
        string batStr = s.Battery < 0 ? "na tomada" : $"{s.Battery}%";
        DashProfileTxt.Text = ProfileLabels.GetValueOrDefault(s.Profile, s.Profile.ToString());
        DashFanTxt.Text = fanLabel;
        DashBatteryTxt.Text = batStr;
        BatteryBigTxt.Text = batStr;
        if (!_starting) SideStatus.Text = s.Status;
        _applying = false;

        // HWMonitor ao vivo: atualiza a árvore só quando a aba Sensores está visível (lazy)
        if (PanelSensors.Visibility == Visibility.Visible && _engine != null)
            try { SensorsList.ItemsSource = _engine.SensorTree(); } catch { }
    }

    private static void Push(Queue<int> q, int v) { q.Enqueue(v); while (q.Count > HistLen) q.Dequeue(); }

    private void SaveLog_Click(object sender, RoutedEventArgs e)
    {
        var groups = _engine?.SensorTree() ?? SensorsList.ItemsSource as IEnumerable<SensorGroup>;
        if (groups == null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            FileName = "predatorforge-sensores.csv", Filter = "CSV (*.csv)|*.csv", DefaultExt = ".csv",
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

    /// <summary>Live history graph (CPU+GPU), alterna Temperatura (°C 30-100) / Carga (% 0-100) — "melhor que HWMonitor".</summary>
    private void DrawGraph()
    {
        var cv = GraphCanvas;
        if (cv == null || cv.ActualWidth < 20 || cv.ActualHeight < 20) return;
        cv.Children.Clear();
        bool load = _graphMode == "load";
        double W = cv.ActualWidth, H = cv.ActualHeight;
        const double padL = 34, padV = 6;
        double gw = W - padL, gh = H - padV * 2;
        int vMin = load ? 0 : 30, vMax = 100, step = load ? 20 : 10;
        string unit = load ? "%" : "°";
        double Y(int t) => padV + (vMax - Math.Clamp(t, vMin, vMax)) / (double)(vMax - vMin) * gh;

        for (int t = vMin; t <= vMax; t += step)
        {
            double y = Y(t);
            cv.Children.Add(new System.Windows.Shapes.Line { X1 = padL, X2 = W, Y1 = y, Y2 = y, Stroke = GridB, StrokeThickness = 1 });
            var lbl = new TextBlock { Text = $"{t}{unit}", Foreground = MutedB, FontSize = 10 };
            Canvas.SetLeft(lbl, 2); Canvas.SetTop(lbl, y - 7);
            cv.Children.Add(lbl);
        }
        DrawTrace(cv, load ? _gpuLoadHist : _gpuHist, CoolB, padL, gw, Y);
        DrawTrace(cv, load ? _cpuLoadHist : _cpuHist, AccentB, padL, gw, Y);
    }

    private static void DrawTrace(Canvas cv, Queue<int> hist, Brush stroke, double padL, double gw, Func<int, double> Y)
    {
        var arr = hist.ToArray();
        if (arr.Length < 2) return;
        var pts = new PointCollection();
        for (int i = 0; i < arr.Length; i++)
            pts.Add(new Point(padL + (double)i / (arr.Length - 1) * gw, Y(arr[i])));
        cv.Children.Add(new Polyline { Points = pts, Stroke = stroke, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round });
    }

    /// <summary>Mostrador redondo: arco de Brasa a partir do topo, proporcional a 0-100.</summary>
    private static void SetDial(System.Windows.Shapes.Path arc, int pct)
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
    private static void SetBar(Grid bar, int pct)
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
    private void Autostart_Toggle(object sender, RoutedEventArgs e)
    {
        if (_settingsInit) return;
        try { if (AutostartChk.IsChecked == true) Autostart.Enable(); else Autostart.Disable(); } catch { }
    }

    private void ClosePs_Toggle(object sender, RoutedEventArgs e)
    {
        if (_settingsInit || _engine == null) return;
        _engine.ClosePredatorSenseOn = ClosePsChk.IsChecked == true;
    }

    private void Brain_Toggle(object sender, RoutedEventArgs e)
    {
        if (_applying) return;
        _engine?.SetBrain(BrainChk.IsChecked == true);
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((ToggleButton)sender).Tag;
        foreach (var nb in new[] { NavDash, NavSensors, NavFans, NavBattery, NavLight, NavSystem, NavSettings }) nb.IsChecked = nb == sender;
        PanelDash.Visibility = tag == "Dash" ? Visibility.Visible : Visibility.Collapsed;
        PanelSensors.Visibility = tag == "Sensors" ? Visibility.Visible : Visibility.Collapsed;
        PanelFans.Visibility = tag == "Fans" ? Visibility.Visible : Visibility.Collapsed;
        PanelBattery.Visibility = tag == "Battery" ? Visibility.Visible : Visibility.Collapsed;
        PanelLight.Visibility = tag == "Light" ? Visibility.Visible : Visibility.Collapsed;
        PanelSystem.Visibility = tag == "System" ? Visibility.Visible : Visibility.Collapsed;
        PanelSettings.Visibility = tag == "Settings" ? Visibility.Visible : Visibility.Collapsed;

        if (tag == "Sensors" && _engine != null) { try { SensorsList.ItemsSource = _engine.SensorTree(); } catch { } }
        if (tag == "System" && SystemList.ItemsSource == null) { try { SystemList.ItemsSource = SystemInfo.Read(); } catch { } }
        if (tag == "System") BuildSystemPanel();
        if (tag == "Battery") { try { BatteryStatsList.ItemsSource = BatteryInfo.Read(); } catch { } }
        if (tag == "Light") BuildLightPanel();
        if (tag == "Settings")
        {
            _settingsInit = true;
            _ = Task.Run(() => { try { return (bool?)Autostart.IsEnabled(); } catch { return null; } }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() => { _settingsInit = true; AutostartChk.IsChecked = t.Result; _settingsInit = false; })));   // schtasks.exe: not on the UI thread
            ClosePsChk.IsChecked = _engine?.ClosePredatorSenseOn ?? true;
            ClosePsChk.IsEnabled = _engine != null;
            try { var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; AboutVersionTxt.Text = $"PredatorForge v{v?.Major}.{v?.Minor}.{v?.Build}"; } catch { }
            _settingsInit = false;
        }

        FrameworkElement shown = tag switch
        {
            "Sensors" => PanelSensors, "Fans" => PanelFans, "Battery" => PanelBattery,
            "Light" => PanelLight, "System" => PanelSystem, "Settings" => PanelSettings, _ => PanelDash
        };
        if (SystemParameters.ClientAreaAnimation)  // honra "reduzir animações" do Windows (a11y)
            shown.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        else
            shown.Opacity = 1;
    }

    // ---- Iluminacao (RGB via LampArray onde existe; honesto onde nao) ----
    private bool _lightBuilt;
    private static readonly (string name, byte r, byte g, byte b)[] _swatches =
    {
        ("Brasa", 242, 84, 45), ("Branco", 255, 255, 255), ("Vermelho", 255, 0, 0), ("Amarelo", 255, 200, 0),
        ("Verde", 0, 255, 0), ("Ciano", 0, 255, 255), ("Azul", 0, 80, 255), ("Roxo", 160, 0, 255),
        ("Rosa", 255, 0, 160), ("Apagar", 0, 0, 0),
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

        LightStatus.Text = $"{la!.LampCount} zonas · {la.LampArrayKind}";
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

    // ---- editor gráfico da curva de fan ----
    private int _dragIndex = -1;
    private readonly List<(Point center, int index)> _handles = new();

    private (int t, int pct)[] ActiveCurve()
        => ((_engine?.FindFanProfile(_engine.ActiveFanProfile) ?? FanCurve.DefaultProfiles()[1]).Cpu).Select(p => (p[0], p[1])).ToArray();

    private void Curve_SizeChanged(object sender, SizeChangedEventArgs e) => DrawCurve();

    private void DrawCurve()
    {
        var cv = CurveCanvas;
        double w = cv.ActualWidth, h = cv.ActualHeight;
        if (w < 40 || h < 40) return;
        cv.Children.Clear();
        _handles.Clear();
        const double padL = 34, padR = 12, padT = 10, padB = 20;
        const int tMin = 35, tMax = 100;
        double PX(double t) => padL + (t - tMin) / (double)(tMax - tMin) * (w - padL - padR);
        double PY(double d) => padT + (1 - d / 100.0) * (h - padT - padB);

        Brush grid = new SolidColorBrush(Color.FromRgb(0x38, 0x33, 0x2C));
        Brush muted = MutedB;
        Brush accent = AccentB;

        foreach (int d in new[] { 0, 25, 50, 75, 100 })
        {
            double y = PY(d);
            cv.Children.Add(new Line { X1 = padL, Y1 = y, X2 = w - padR, Y2 = y, Stroke = grid, StrokeThickness = 1 });
            cv.Children.Add(Lbl($"{d}%", 2, y - 8, muted));
        }
        foreach (int t in new[] { 40, 55, 70, 85, 100 })
            cv.Children.Add(Lbl($"{t}°", PX(t) - 8, h - 15, muted));

        var pts = ActiveCurve();
        var poly = new Polyline { Stroke = accent, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
        foreach (var p in pts) poly.Points.Add(new Point(PX(p.t), PY(p.pct)));
        cv.Children.Add(poly);

        for (int i = 0; i < pts.Length; i++)
        {
            double x = PX(pts[i].t), y = PY(pts[i].pct);
            var e = new Ellipse { Width = 13, Height = 13, Fill = accent, Stroke = new SolidColorBrush(Color.FromRgb(0x12, 0x11, 0x10)), StrokeThickness = 2 };
            Canvas.SetLeft(e, x - 6.5); Canvas.SetTop(e, y - 6.5);
            cv.Children.Add(e);
            _handles.Add((new Point(x, y), i));
        }
    }

    private static TextBlock Lbl(string s, double x, double y, Brush b)
    {
        var t = new TextBlock { Text = s, Foreground = b, FontSize = 10 };
        Canvas.SetLeft(t, x); Canvas.SetTop(t, y); return t;
    }

    private void Curve_Down(object sender, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(CurveCanvas);
        foreach (var (c, i) in _handles)
            if ((c - p).Length <= 16) { _dragIndex = i; CurveCanvas.CaptureMouse(); break; }
    }

    private void Curve_Move(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_dragIndex < 0) return;
        double h = CurveCanvas.ActualHeight; const double padT = 10, padB = 20;
        double y = e.GetPosition(CurveCanvas).Y;
        int duty = (int)Math.Round((1 - (y - padT) / (h - padT - padB)) * 100);
        if (_engine != null) { var pts = ActiveCurve(); _engine.MoveFanPoint(_engine.ActiveFanProfile, "cpu", _dragIndex, pts[_dragIndex].t, duty); }
        DrawCurve();
    }

    private void Curve_Up(object sender, MouseButtonEventArgs e)
    {
        _dragIndex = -1;
        CurveCanvas.ReleaseMouseCapture();
    }

    private void WinMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void WinClose_Click(object sender, RoutedEventArgs e) => Close(); // interceptado pelo App -> bandeja

    private void Battery_Toggle(object sender, RoutedEventArgs e)
    {
        if (_applying) return;
        try { _engine?.SetBatteryLimiter(BatteryChk.IsChecked == true); }
        catch (Exception ex) { SideStatus.Text = "bateria: " + ex.Message; }
    }
}

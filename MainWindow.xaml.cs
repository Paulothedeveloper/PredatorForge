using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
    private bool _applying; // true while Apply() sets control states, so handlers don't fire writes

    private static readonly Brush Green = new SolidColorBrush(Color.FromRgb(0x22, 0xC5, 0x5E));
    private static readonly Brush Amber = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly Brush Red = new SolidColorBrush(Color.FromRgb(0xE2, 0x23, 0x1A));

    private static readonly Dictionary<AcerWmi.Profile, string> ProfileLabels = new()
    {
        [AcerWmi.Profile.Quiet] = "Silencioso",
        [AcerWmi.Profile.Balanced] = "Equilibrado",
        [AcerWmi.Profile.Performance] = "Desempenho",
        [AcerWmi.Profile.Turbo] = "Turbo",
        [AcerWmi.Profile.Eco] = "Eco",
    };

    public MainWindow(Engine? engine = null, Snapshot? demo = null, string? startPanel = null, List<SensorGroup>? demoSensors = null)
    {
        InitializeComponent();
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
                CurvePresetPanel.Visibility = m == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
                // Custom applies the current slider values immediately so the poll keeps it
                // selected (otherwise _fanMode stayed unchanged and the next refresh reverted it).
                if (m == AcerWmi.FanMode.Custom) _engine?.SetFanCustom((int)CpuFanSlider.Value, (int)GpuFanSlider.Value);
                else _engine?.SetFans(m);
            };
            _fanBtns.Add((b, m));
            FanPanel.Children.Add(b);
        }

        foreach (var name in FanCurveController.Presets.Keys)
        {
            var b = new ToggleButton { Content = name, Style = seg };
            var n = name;
            b.Click += (_, _) => { CheckOnly(_presetBtns, b); _engine?.SetCurvePreset(n); };
            _presetBtns.Add((b, name));
            PresetPanel.Children.Add(b);
        }

        CpuFanSlider.ValueChanged += (_, _) => CpuSliderLbl.Text = $"CPU  {(int)CpuFanSlider.Value}%";
        GpuFanSlider.ValueChanged += (_, _) => GpuSliderLbl.Text = $"GPU  {(int)GpuFanSlider.Value}%";

        if (engine != null)
        {
            Apply(engine.Latest);
            engine.Updated += s => Dispatcher.Invoke(() => Apply(s));
            engine.Start();
        }
        else if (demo != null)
        {
            for (int i = 0; i < HistLen; i++)
            {
                _cpuHist.Enqueue(62 + (int)(16 * Math.Sin(i / 3.0)));
                _gpuHist.Enqueue(55 + (int)(10 * Math.Sin(i / 4.0)));
            }
            Apply(demo);
        }

        if (startPanel != null)
        {
            var nav = startPanel switch
            {
                "Sensors" => NavSensors, "Fans" => NavFans, "Battery" => NavBattery,
                "System" => NavSystem, "Settings" => NavSettings, _ => NavDash
            };
            Nav_Click(nav, new RoutedEventArgs());
        }
    }

    private void Apply(Snapshot s)
    {
        _applying = true;
        CpuTempTxt.Text = s.CpuTemp.ToString();
        GpuTempTxt.Text = s.GpuTemp.ToString();
        CpuTempFill.Background = TempBrush(s.CpuTemp);
        GpuTempFill.Background = TempBrush(s.GpuTemp);
        SetBar(CpuTempBar, s.CpuTemp);
        SetBar(GpuTempBar, s.GpuTemp);
        SetBar(CpuLoadBar, s.CpuLoad);
        SetBar(GpuLoadBar, s.GpuLoad);
        CpuSubTxt.Text = $"carga {s.CpuLoad}%   ·   fan {s.CpuFan} rpm";
        GpuSubTxt.Text = s.GpuHotspot > 0
            ? $"carga {s.GpuLoad}%   ·   fan {s.GpuFan} rpm   ·   {s.GpuClock} MHz   ·   hotspot {s.GpuHotspot}°C"
            : $"carga {s.GpuLoad}%   ·   fan {s.GpuFan} rpm   ·   {s.GpuClock} MHz";

        Push(_cpuHist, s.CpuTemp); Push(_gpuHist, s.GpuTemp);
        UpdateSpark(CpuSpark, _cpuHist);
        UpdateSpark(GpuSpark, _gpuHist);

        foreach (var (btn, p) in _profileBtns) btn.IsChecked = p == s.Profile;
        foreach (var (btn, m) in _fanBtns) btn.IsChecked = m == s.CpuFanMode;
        foreach (var (btn, name) in _presetBtns) btn.IsChecked = name == s.CurvePreset;
        CustomFanPanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
        CurvePresetPanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Auto ? Visibility.Visible : Visibility.Collapsed;
        BrainChk.IsChecked = s.BrainOn;
        if (s.BatteryLimiter is { } lim) BatteryChk.IsChecked = lim;

        string fanLabel = s.CpuFanMode == AcerWmi.FanMode.Auto ? $"Automático · {s.CurvePreset}"
                        : s.CpuFanMode == AcerWmi.FanMode.Turbo ? "Turbo" : "Personalizado";
        string batStr = s.Battery < 0 ? "na tomada" : $"{s.Battery}%";
        DashProfileTxt.Text = ProfileLabels.GetValueOrDefault(s.Profile, s.Profile.ToString());
        DashFanTxt.Text = fanLabel;
        DashBatteryTxt.Text = batStr;
        BatteryBigTxt.Text = batStr;
        SideStatus.Text = s.Status;
        _applying = false;

        // HWMonitor ao vivo: atualiza a árvore só quando a aba Sensores está visível (lazy)
        if (PanelSensors.Visibility == Visibility.Visible && _engine != null)
            try { SensorsList.ItemsSource = _engine.SensorTree(); } catch { }
    }

    private static void Push(Queue<int> q, int v) { q.Enqueue(v); while (q.Count > HistLen) q.Dequeue(); }

    private static void UpdateSpark(Polyline pl, Queue<int> hist)
    {
        const double w = 360, h = 32;
        var arr = hist.ToArray();
        var pts = new PointCollection();
        for (int i = 0; i < arr.Length; i++)
        {
            double x = arr.Length == 1 ? 0 : (double)i / (arr.Length - 1) * w;
            double y = h - Math.Clamp(arr[i], 0, 100) / 100.0 * h;
            pts.Add(new Point(x, y));
        }
        pl.Points = pts;
    }

    /// <summary>Fill a two-column bar grid to pct (0-100); col 0 holds the coloured fill.</summary>
    private static void SetBar(Grid bar, int pct)
    {
        pct = Math.Clamp(pct, 0, 100);
        bar.ColumnDefinitions[0].Width = new GridLength(pct, GridUnitType.Star);
        bar.ColumnDefinitions[1].Width = new GridLength(100 - pct, GridUnitType.Star);
    }

    private static Brush TempBrush(int t) => t >= 85 ? Red : t >= 70 ? Amber : Green;

    private static void CheckOnly<T>(List<(ToggleButton btn, T val)> group, ToggleButton on)
    {
        foreach (var (btn, _) in group) btn.IsChecked = btn == on;
    }

    private void ApplyCustomFan(object sender, RoutedEventArgs e)
        => _engine?.SetFanCustom((int)CpuFanSlider.Value, (int)GpuFanSlider.Value);

    private void Brain_Toggle(object sender, RoutedEventArgs e)
    {
        if (_applying) return;
        _engine?.SetBrain(BrainChk.IsChecked == true);
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((ToggleButton)sender).Tag;
        foreach (var nb in new[] { NavDash, NavSensors, NavFans, NavBattery, NavSystem, NavSettings }) nb.IsChecked = nb == sender;
        PanelDash.Visibility = tag == "Dash" ? Visibility.Visible : Visibility.Collapsed;
        PanelSensors.Visibility = tag == "Sensors" ? Visibility.Visible : Visibility.Collapsed;
        PanelFans.Visibility = tag == "Fans" ? Visibility.Visible : Visibility.Collapsed;
        PanelBattery.Visibility = tag == "Battery" ? Visibility.Visible : Visibility.Collapsed;
        PanelSystem.Visibility = tag == "System" ? Visibility.Visible : Visibility.Collapsed;
        PanelSettings.Visibility = tag == "Settings" ? Visibility.Visible : Visibility.Collapsed;

        if (tag == "Sensors" && _engine != null) { try { SensorsList.ItemsSource = _engine.SensorTree(); } catch { } }
        if (tag == "System" && SystemList.ItemsSource == null) { try { SystemList.ItemsSource = SystemInfo.Read(); } catch { } }

        FrameworkElement shown = tag switch
        {
            "Sensors" => PanelSensors, "Fans" => PanelFans, "Battery" => PanelBattery,
            "System" => PanelSystem, "Settings" => PanelSettings, _ => PanelDash
        };
        if (SystemParameters.ClientAreaAnimation)  // honra "reduzir animações" do Windows (a11y)
            shown.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        else
            shown.Opacity = 1;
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

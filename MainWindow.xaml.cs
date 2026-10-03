using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PredatorForge;

public partial class MainWindow : Window
{
    private readonly Engine? _engine;
    private readonly List<(ToggleButton btn, AcerWmi.Profile p)> _profileBtns = new();
    private readonly List<(ToggleButton btn, AcerWmi.FanMode m)> _fanBtns = new();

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

    public MainWindow(Engine? engine = null, Snapshot? demo = null)
    {
        InitializeComponent();
        _engine = engine;

        var supported = engine?.Supported ?? demo?.Supported
            ?? new[] { AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco };

        foreach (var p in supported)
        {
            var b = new ToggleButton { Content = ProfileLabels.GetValueOrDefault(p, p.ToString()) };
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
            var b = new ToggleButton { Content = label };
            var m = mode;
            b.Click += (_, _) =>
            {
                CheckOnly(_fanBtns, b);
                CustomFanPanel.Visibility = m == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
                if (m != AcerWmi.FanMode.Custom) _engine?.SetFans(m);
            };
            _fanBtns.Add((b, m));
            FanPanel.Children.Add(b);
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
            Apply(demo);
        }
    }

    private void Apply(Snapshot s)
    {
        CpuTempTxt.Text = s.CpuTemp.ToString();
        GpuTempTxt.Text = s.GpuTemp.ToString();
        CpuTempFill.Background = TempBrush(s.CpuTemp);
        GpuTempFill.Background = TempBrush(s.GpuTemp);
        SetBar(CpuTempBar, s.CpuTemp);
        SetBar(GpuTempBar, s.GpuTemp);
        SetBar(CpuLoadBar, s.CpuLoad);
        SetBar(GpuLoadBar, s.GpuLoad);
        CpuSubTxt.Text = $"carga {s.CpuLoad}%   ·   fan {s.CpuFan} rpm";
        GpuSubTxt.Text = $"carga {s.GpuLoad}%   ·   fan {s.GpuFan} rpm   ·   {s.GpuClock} MHz";

        foreach (var (btn, p) in _profileBtns) btn.IsChecked = p == s.Profile;
        foreach (var (btn, m) in _fanBtns) btn.IsChecked = m == s.CpuFanMode;
        CustomFanPanel.Visibility = s.CpuFanMode == AcerWmi.FanMode.Custom ? Visibility.Visible : Visibility.Collapsed;
        BrainChk.IsChecked = s.BrainOn;
        StatusTxt.Text = s.Status;
        BatteryTxt.Text = s.Battery < 0 ? "na tomada" : $"bateria {s.Battery}%";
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
        if (_engine != null) _engine.SetBrain(BrainChk.IsChecked == true);
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace PredatorForge;

public partial class MainWindow : Window
{
    private readonly Engine? _engine;
    private readonly List<(ToggleButton btn, AcerWmi.Profile p)> _profileBtns = new();
    private readonly List<(ToggleButton btn, AcerWmi.FanMode m)> _fanBtns = new();

    private static readonly Dictionary<AcerWmi.Profile, string> ProfileLabels = new()
    {
        [AcerWmi.Profile.Quiet] = "Silencioso",
        [AcerWmi.Profile.Balanced] = "Equilibrado",
        [AcerWmi.Profile.Performance] = "Desempenho",
        [AcerWmi.Profile.Turbo] = "Turbo",
        [AcerWmi.Profile.Eco] = "Eco",
    };

    /// <param name="engine">null = preview/demo (no hardware calls).</param>
    /// <param name="demo">snapshot to show when engine is null.</param>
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

        foreach (var (label, mode) in new[] { ("Automático", AcerWmi.FanMode.Auto), ("Turbo", AcerWmi.FanMode.Turbo) })
        {
            var b = new ToggleButton { Content = label };
            var m = mode;
            b.Click += (_, _) => { CheckOnly(_fanBtns, b); _engine?.SetFans(m); };
            _fanBtns.Add((b, m));
            FanPanel.Children.Add(b);
        }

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
        CpuFanTxt.Text = s.CpuFan.ToString();
        GpuFanTxt.Text = s.GpuFan.ToString();
        foreach (var (btn, p) in _profileBtns) btn.IsChecked = p == s.Profile;
        foreach (var (btn, m) in _fanBtns) btn.IsChecked = m == s.CpuFanMode;
        BrainChk.IsChecked = s.BrainOn;
        StatusTxt.Text = s.Status;
    }

    private static void CheckOnly<T>(List<(ToggleButton btn, T val)> group, ToggleButton on)
    {
        foreach (var (btn, _) in group) btn.IsChecked = btn == on;
    }

    private void Brain_Toggle(object sender, RoutedEventArgs e)
    {
        if (_engine != null) _engine.SetBrain(BrainChk.IsChecked == true);
    }
}

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace PredatorForge;

/// <summary>
/// Always-on-top Gaming FPS &amp; Live Metrics Overlay (Forge UI v2 charcoal + Brasa).
/// Supports two layouts ("pro" vertical panel with real-time Frametime sparkline graph, or "compact" horizontal bar),
/// click-through mode (WS_EX_TRANSPARENT) for borderless games, configurable opacity, and live ETW DXGI FPS polling.
/// </summary>
public partial class HudWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;

    private readonly Action<double, double>? _onMoved;
    private readonly Func<FpsSnapshot>? _readFps;
    private readonly DispatcherTimer _fpsTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private bool _clickThrough;

    public HudWindow(double? left, double? top, Func<FpsSnapshot>? readFps = null, Action<double, double>? onMoved = null)
    {
        InitializeComponent();
        _readFps = readFps;
        _onMoved = onMoved;
        if (left is double l && top is double t && !double.IsNaN(l) && !double.IsNaN(t) &&
            l >= SystemParameters.VirtualScreenLeft - 40 &&
            l <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 60 &&
            t >= SystemParameters.VirtualScreenTop - 20 &&
            t <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 40)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = l;
            Top = t;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = SystemParameters.WorkArea.Left + 18;
            Top = SystemParameters.WorkArea.Top + 18;
        }

        SourceInitialized += (_, _) => ApplyWindowExStyle();
        _fpsTimer.Tick += (_, _) => UpdateFps();
        IsVisibleChanged += (_, _) => { if (IsVisible) _fpsTimer.Start(); else _fpsTimer.Stop(); };
        Closed += (_, _) => _fpsTimer.Stop();
    }

    public void Configure(string layout, bool clickThrough, int opacityPct)
    {
        bool compact = layout == "compact";
        ProPanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        CompactPanel.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
        _clickThrough = clickThrough;
        Opacity = Math.Clamp(opacityPct, 45, 100) / 100.0;
        ApplyWindowExStyle();
    }

    private void ApplyWindowExStyle()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        int ex = GetWindowLong(hwnd, GwlExStyle) | WsExToolWindow;
        ex = _clickThrough ? (ex | WsExTransparent) : (ex & ~WsExTransparent);
        SetWindowLong(hwnd, GwlExStyle, ex);
    }

    public void UpdateSnapshot(Snapshot s, string profileLabel)
    {
        string cpuC = s.CpuTempMissing || s.CpuTemp <= 0 ? "--" : $"{s.CpuTemp}°C";
        string gpuC = s.GpuTemp <= 0 ? "--" : $"{s.GpuTemp}°C";
        var cpuBrush = new SolidColorBrush(LiveMotion.HeatColor(s.CpuTempMissing ? 0 : s.CpuTemp));
        var gpuBrush = new SolidColorBrush(LiveMotion.HeatColor(s.GpuTemp));
        int maxRpm = Math.Max(s.CpuFan, s.GpuFan);

        // Compact bar
        HudCpuTxt.Text = cpuC;
        HudCpuTxt.Foreground = cpuBrush;
        HudGpuTxt.Text = gpuC;
        HudGpuTxt.Foreground = gpuBrush;
        HudRamTxt.Text = s.RamPct > 0 ? $"{s.RamPct}%" : "--%";
        HudFanTxt.Text = maxRpm > 0 ? $"{maxRpm:N0} rpm" : "--";
        HudProfileTxt.Text = profileLabel;

        // Gamer Pro vertical panel
        ProProfileTxt.Text = profileLabel;
        ProCpuTxt.Text = $"{cpuC} · {s.CpuLoad}%";
        ProCpuTxt.Foreground = cpuBrush;
        ProGpuTxt.Text = s.GpuClock > 0 ? $"{gpuC} · {s.GpuLoad}% · {s.GpuClock} MHz" : $"{gpuC} · {s.GpuLoad}%";
        ProGpuTxt.Foreground = gpuBrush;
        ProRamTxt.Text = s.RamTotalGb > 0 ? $"{s.RamUsedGb:0.0} / {s.RamTotalGb:0.0} GB ({s.RamPct}%)" : "--";
        ProFanTxt.Text = $"{s.CpuFan:N0} / {s.GpuFan:N0} rpm";
    }

    private void UpdateFps()
    {
        if (_readFps == null) return;
        var f = _readFps();
        if (f.Active && f.Fps > 0)
        {
            var fpsColor = f.Fps >= 60 ? Color.FromRgb(0x6B, 0xD1, 0x8F)
                         : f.Fps >= 30 ? Color.FromRgb(0xE8, 0xB9, 0x31)
                         : Color.FromRgb(0xF2, 0x54, 0x2D);
            var brush = new SolidColorBrush(fpsColor);
            ProFpsTxt.Text = f.Fps.ToString();
            ProFpsTxt.Foreground = brush;
            ProLowTxt.Text = f.OnePercentLow > 0 ? f.OnePercentLow.ToString() : "--";
            ProMsTxt.Text = $"{f.FrametimeMs:0.0} ms";
            ProProcTxt.Text = string.IsNullOrWhiteSpace(f.ProcessName) ? "DIRECTX / DXGI" : f.ProcessName.ToUpperInvariant();
            HudFpsTxt.Text = $"{f.Fps} FPS";
            HudFpsTxt.Foreground = brush;
            DrawFrametimeGraph(f.HistoryMs);
        }
        else
        {
            ProFpsTxt.Text = "--";
            ProFpsTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x9C, 0x95, 0x88));
            ProLowTxt.Text = "--";
            ProMsTxt.Text = "-- ms";
            ProProcTxt.Text = string.IsNullOrWhiteSpace(f.ProcessName) ? "AGUARDANDO JOGO" : f.ProcessName.ToUpperInvariant();
            HudFpsTxt.Text = "-- FPS";
            HudFpsTxt.Foreground = new SolidColorBrush(Color.FromRgb(0x9C, 0x95, 0x88));
            FrametimeLine.Points = new PointCollection();
        }
    }

    private void DrawFrametimeGraph(double[] hist)
    {
        if (hist == null || hist.Length < 2) { FrametimeLine.Points = new PointCollection(); return; }
        double w = 230, h = 30;
        double maxMs = Math.Max(33.3, hist.Max() * 1.15);
        var pts = new PointCollection(hist.Length);
        for (int i = 0; i < hist.Length; i++)
        {
            double x = i * w / (hist.Length - 1);
            double norm = Math.Clamp(hist[i] / maxMs, 0, 1);
            double y = h - norm * (h - 2) + 1;
            pts.Add(new Point(x, y));
        }
        FrametimeLine.Points = pts;
    }

    private void Hud_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_clickThrough || e.ChangedButton != MouseButton.Left) return;
        try { DragMove(); _onMoved?.Invoke(Left, Top); } catch { }
    }

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}

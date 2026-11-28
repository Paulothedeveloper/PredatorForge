using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace PredatorForge;

public readonly record struct HudOptions(
    string Layout,
    bool ClickThrough,
    int OpacityPct,
    bool ShowFps,
    bool ShowGraph,
    bool ShowCpu,
    bool ShowGpu,
    bool ShowRam,
    bool ShowFans,
    bool ShowPing,
    bool ShowProfile,
    string AccentHex,
    string Scale);

/// <summary>
/// Always-on-top Gaming FPS &amp; Live Metrics Overlay (Forge UI v2).
/// Fully user-customizable: layout (Pro / Compact), per-metric visibility, accent color, scale, opacity,
/// click-through mode, proactive thermal alert (CPU &gt;= 88C / GPU &gt;= 83C), live ETW DXGI FPS + 1% Low + Frametime graph, and async network ping.
/// </summary>
public partial class HudWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;

    private readonly Action<double, double>? _onMoved;
    private readonly Func<FpsSnapshot>? _readFps;
    private readonly DispatcherTimer _fpsTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer _pingTimer = new() { Interval = TimeSpan.FromMilliseconds(2500) };
    private bool _clickThrough;
    private bool _showPing = true;
    private int _pingBusy;
    private SolidColorBrush _accentBrush = new(Color.FromRgb(0xF2, 0x54, 0x2D));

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
        _pingTimer.Tick += (_, _) => PollPingAsync();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) { _fpsTimer.Start(); if (_showPing) { _pingTimer.Start(); PollPingAsync(); } }
            else { _fpsTimer.Stop(); _pingTimer.Stop(); }
        };
        Closed += (_, _) => { _fpsTimer.Stop(); _pingTimer.Stop(); };
    }

    public void Configure(HudOptions o)
    {
        bool compact = o.Layout == "compact";
        ProPanel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        CompactPanel.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;

        // Per-metric visibility
        ProFpsRow.Visibility = o.ShowFps ? Visibility.Visible : Visibility.Collapsed;
        HudFpsTxt.Visibility = o.ShowFps ? Visibility.Visible : Visibility.Collapsed;
        ProGraphBox.Visibility = (o.ShowFps && o.ShowGraph) ? Visibility.Visible : Visibility.Collapsed;
        ProCpuRow.Visibility = o.ShowCpu ? Visibility.Visible : Visibility.Collapsed;
        CompactCpu.Visibility = o.ShowCpu ? Visibility.Visible : Visibility.Collapsed;
        ProGpuRow.Visibility = o.ShowGpu ? Visibility.Visible : Visibility.Collapsed;
        CompactGpu.Visibility = o.ShowGpu ? Visibility.Visible : Visibility.Collapsed;
        ProRamRow.Visibility = o.ShowRam ? Visibility.Visible : Visibility.Collapsed;
        CompactRam.Visibility = o.ShowRam ? Visibility.Visible : Visibility.Collapsed;
        ProFanRow.Visibility = o.ShowFans ? Visibility.Visible : Visibility.Collapsed;
        CompactFan.Visibility = o.ShowFans ? Visibility.Visible : Visibility.Collapsed;
        ProPingRow.Visibility = o.ShowPing ? Visibility.Visible : Visibility.Collapsed;
        CompactPing.Visibility = o.ShowPing ? Visibility.Visible : Visibility.Collapsed;
        ProProfileBadge.Visibility = o.ShowProfile ? Visibility.Visible : Visibility.Collapsed;
        CompactProfileBadge.Visibility = o.ShowProfile ? Visibility.Visible : Visibility.Collapsed;

        _showPing = o.ShowPing;
        if (IsVisible && _showPing) { if (!_pingTimer.IsEnabled) { _pingTimer.Start(); PollPingAsync(); } }
        else _pingTimer.Stop();

        // Accent color
        var rgb = Rgb.Parse(KbZones.IsHex(o.AccentHex) ? o.AccentHex : "F2542D");
        _accentBrush = new SolidColorBrush(Color.FromRgb(rgb.R, rgb.G, rgb.B));
        ProDot.Fill = _accentBrush;
        CompactDot.Fill = _accentBrush;
        ProProfileTxt.Foreground = _accentBrush;
        HudProfileTxt.Foreground = _accentBrush;
        ProMsTxt.Foreground = _accentBrush;
        FrametimeLine.Stroke = _accentBrush;

        // Scale
        double sc = o.Scale == "small" ? 0.86 : o.Scale == "large" ? 1.18 : 1.0;
        HudScaleTransform.ScaleX = sc;
        HudScaleTransform.ScaleY = sc;

        _clickThrough = o.ClickThrough;
        Opacity = Math.Clamp(o.OpacityPct, 45, 100) / 100.0;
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
        bool hot = (!s.CpuTempMissing && s.CpuTemp >= 88) || s.GpuTemp >= 83;

        ProAlertBadge.Visibility = hot ? Visibility.Visible : Visibility.Collapsed;
        CompactAlertBadge.Visibility = hot ? Visibility.Visible : Visibility.Collapsed;

        HudCpuTxt.Text = cpuC;
        HudCpuTxt.Foreground = cpuBrush;
        HudGpuTxt.Text = gpuC;
        HudGpuTxt.Foreground = gpuBrush;
        HudRamTxt.Text = s.RamPct > 0 ? $"{s.RamPct}%" : "--%";
        HudFanTxt.Text = maxRpm > 0 ? $"{maxRpm:N0} rpm" : "--";
        HudProfileTxt.Text = profileLabel;

        ProProfileTxt.Text = profileLabel;
        ProCpuTxt.Text = $"{cpuC} · {s.CpuLoad}%";
        ProCpuTxt.Foreground = cpuBrush;
        ProGpuTxt.Text = s.GpuClock > 0 ? $"{gpuC} · {s.GpuLoad}% · {s.GpuClock} MHz" : $"{gpuC} · {s.GpuLoad}%";
        ProGpuTxt.Foreground = gpuBrush;
        ProRamTxt.Text = s.RamTotalGb > 0 ? $"{s.RamUsedGb:0.0} / {s.RamTotalGb:0.0} GB ({s.RamPct}%)" : "--";
        ProFanTxt.Text = $"{s.CpuFan:N0} / {s.GpuFan:N0} rpm";
    }

    private void PollPingAsync()
    {
        if (!_showPing || Interlocked.CompareExchange(ref _pingBusy, 1, 0) != 0) return;
        _ = Task.Run(() =>
        {
            try
            {
                using var p = new Ping();
                var r = p.Send("1.1.1.1", 900);
                return r.Status == IPStatus.Success ? (long?)r.RoundtripTime : null;
            }
            catch { return null; }
        }).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                if (t.Result is long ms)
                {
                    var col = ms <= 35 ? Color.FromRgb(0x6B, 0xD1, 0x8F)
                            : ms <= 80 ? Color.FromRgb(0xE8, 0xB9, 0x31)
                            : Color.FromRgb(0xF2, 0x54, 0x2D);
                    var b = new SolidColorBrush(col);
                    ProPingTxt.Text = $"{ms} ms";
                    ProPingTxt.Foreground = b;
                    HudPingTxt.Text = $"{ms} ms";
                    HudPingTxt.Foreground = b;
                }
                else
                {
                    ProPingTxt.Text = "offline";
                    HudPingTxt.Text = "--";
                }
            }
            finally { Interlocked.Exchange(ref _pingBusy, 0); }
        })));
    }

    private void UpdateFps()
    {
        if (_readFps == null) return;
        var f = _readFps();
        ProRecBadge.Visibility = f.Recording ? Visibility.Visible : Visibility.Collapsed;
        if (f.Recording)
        {
            var ts = TimeSpan.FromSeconds(f.RecordingSec);
            ProRecTxt.Text = $"REC {(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }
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
        double w = 238, h = 30;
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

    public void SnapToCorner(string corner)
    {
        UpdateLayout();
        var wa = SystemParameters.WorkArea;
        double w = ActualWidth > 20 ? ActualWidth : 280;
        double h = ActualHeight > 20 ? ActualHeight : 160;
        const double pad = 18;
        switch (corner)
        {
            case "tr": Left = wa.Right - w - pad; Top = wa.Top + pad; break;
            case "bl": Left = wa.Left + pad; Top = wa.Bottom - h - pad; break;
            case "br": Left = wa.Right - w - pad; Top = wa.Bottom - h - pad; break;
            default:   Left = wa.Left + pad; Top = wa.Top + pad; break;
        }
        _onMoved?.Invoke(Left, Top);
    }

    private void Hud_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_clickThrough || e.ChangedButton != MouseButton.Left) return;
        try { DragMove(); _onMoved?.Invoke(Left, Top); } catch { }
    }

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}

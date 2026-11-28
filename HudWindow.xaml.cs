using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PredatorForge;

/// <summary>
/// Compact always-on-top telemetry Mini-HUD (Forge UI v2 charcoal + Brasa).
/// Draggable anywhere on screen, remembers position in Settings, updates live from Engine snapshots.
/// </summary>
public partial class HudWindow : Window
{
    private readonly Action<double, double>? _onMoved;

    public HudWindow(double? left, double? top, Action<double, double>? onMoved = null)
    {
        InitializeComponent();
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
            Left = Math.Max(16, SystemParameters.WorkArea.Right - 360);
            Top = SystemParameters.WorkArea.Top + 16;
        }
    }

    public void UpdateSnapshot(Snapshot s, string profileLabel)
    {
        HudCpuTxt.Text = s.CpuTempMissing || s.CpuTemp <= 0 ? "--" : $"{s.CpuTemp}°C";
        HudCpuTxt.Foreground = new SolidColorBrush(LiveMotion.HeatColor(s.CpuTempMissing ? 0 : s.CpuTemp));
        HudGpuTxt.Text = s.GpuTemp <= 0 ? "--" : $"{s.GpuTemp}°C";
        HudGpuTxt.Foreground = new SolidColorBrush(LiveMotion.HeatColor(s.GpuTemp));
        int maxRpm = Math.Max(s.CpuFan, s.GpuFan);
        HudFanTxt.Text = maxRpm > 0 ? $"{maxRpm:N0} rpm" : "--";
        HudProfileTxt.Text = profileLabel;
    }

    private void Hud_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        try { DragMove(); _onMoved?.Invoke(Left, Top); } catch { }
    }
}

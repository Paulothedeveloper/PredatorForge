using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PredatorForge;

/// <summary>
/// --i18ncheck: every screen in every language at 1024, 1280 and 1440 px wide. Walks the visual tree and counts text that does not fit:
/// a text that cannot wrap and is wider than the room it was given (it would be cut), or a wrapped one taller than its box.
/// Log: %TEMP%\predatorforge-kb\i18ncheck.txt. Exit code = number of overflows.
/// </summary>
public static class I18nProof
{
    public static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.AppendLine($"I18nCheck {DateTime.Now:o}");
        var supported = new[] { AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco };
        // long content on purpose: a four-digit fan speed, a 3-digit temperature
        var demo = new Snapshot(100, 100, 6120, 5980, 100, 100, 2580, 100, 100, AcerWmi.Profile.Performance, AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto,
            supported, true, true, "Equilibrado", Loc.T("eng.ventoinha_turbo_de_seguranca_volta")) { Control = true };
        int total = 0;
        foreach (var (code, name, _) in Loc.Languages)
        {
            Loc.Set(code);
            foreach (var width in new[] { 1024, 1280, 1440 })
            {
                int overflows = 0; var examples = new List<string>();
                foreach (var tag in new[] { "Dash", "Sensors", "Fans", "Battery", "Light", "System", "Settings" })
                {
                    var w = new MainWindow(null, demo, tag) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = 0, ShowInTaskbar = false, Width = width, Height = 800 };
                    w.Show();
                    var until = DateTime.UtcNow.AddMilliseconds(tag is "Light" or "System" ? 1800 : 500);
                    while (DateTime.UtcNow < until) { w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); Thread.Sleep(30); }
                    w.UpdateLayout();
                    Walk(w, tag, ref overflows, examples);
                    w.Close();
                }
                total += overflows;
                sb.AppendLine($"{name,-20} {width,5}px  textos que nao cabem: {overflows}");
                foreach (var e in examples.Take(8)) sb.AppendLine("      " + e);
            }
        }
        sb.AppendLine($"TOTAL: {total}");
        File.WriteAllText(Path.Combine(dir, "i18ncheck.txt"), sb.ToString());
        Environment.ExitCode = total;
    }

    private static void Walk(DependencyObject d, string screen, ref int count, List<string> examples)
    {
        if (d is TextBlock tb && tb.IsVisible && tb.ActualWidth > 0 && !string.IsNullOrWhiteSpace(tb.Text))
        {
            bool clippedWide = tb.TextWrapping == TextWrapping.NoWrap && tb.TextTrimming == TextTrimming.None && tb.DesiredSize.Width > tb.ActualWidth + 1.5;
            // wrapped text whose box is shorter than the text (inside a fixed height) is cut as well
            bool clippedTall = tb.TextWrapping != TextWrapping.NoWrap && tb.DesiredSize.Height > tb.ActualHeight + 1.5;
            if (clippedWide || clippedTall)
            {
                count++;
                examples.Add($"[{screen}] {(clippedWide ? "largura" : "altura")} {tb.DesiredSize.Width:0}/{tb.ActualWidth:0} x {tb.DesiredSize.Height:0}/{tb.ActualHeight:0}: {tb.Text.Replace("\n", " ")[..Math.Min(60, tb.Text.Length)]}");
            }
        }
        int n = VisualTreeHelper.GetChildrenCount(d);
        for (int i = 0; i < n; i++) Walk(VisualTreeHelper.GetChild(d, i), screen, ref count, examples);
    }
}

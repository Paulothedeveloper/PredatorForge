using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;

namespace PredatorForge;

/// <summary>
/// Button background of the approved design: a rounded box at rest (Cut = 0) and a box with the
/// top-left and bottom-right corners cut off when it is the active/primary action (Cut > 0).
/// </summary>
public sealed class Chamfer : Decorator
{
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(Chamfer),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(nameof(Stroke), typeof(Brush), typeof(Chamfer),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty CutProperty = DependencyProperty.Register(nameof(Cut), typeof(double), typeof(Chamfer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(nameof(Radius), typeof(double), typeof(Chamfer),
        new FrameworkPropertyMetadata(8.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 1 || h <= 1) return;
        var pen = Stroke == null ? null : new System.Windows.Media.Pen(Stroke, 1);
        if (Cut <= 0)
        {
            dc.DrawRoundedRectangle(Fill ?? System.Windows.Media.Brushes.Transparent, pen, new Rect(0.5, 0.5, w - 1, h - 1), Radius, Radius);
            return;
        }
        double c = Math.Min(Cut, Math.Min(w, h) / 2);
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            x.BeginFigure(new Point(c, 0), true, true);
            x.PolyLineTo(new[] { new Point(w, 0), new Point(w, h - c), new Point(w - c, h), new Point(0, h), new Point(0, c) }, true, false);
        }
        g.Freeze();
        dc.DrawGeometry(Fill, pen, g);
    }
}

/// <summary>Panel border with the slanted accent tab on its top edge (the mark every panel carries in the approved design).</summary>
public sealed class TileBorder : Border
{
    private static readonly Brush Tab = Frozen(0xF2, 0x54, 0x2D);

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var br = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        br.Freeze();
        return br;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (ActualWidth < 120) return;
        const double x = 28, w = 64, h = 4, slant = 3;
        var g = new StreamGeometry();
        using (var s = g.Open())
        {
            s.BeginFigure(new Point(x + slant, 0), true, true);
            s.PolyLineTo(new[] { new Point(x + w + slant, 0), new Point(x + w, h), new Point(x, h) }, true, false);
        }
        g.Freeze();
        dc.DrawGeometry(Tab, null, g);
    }
}

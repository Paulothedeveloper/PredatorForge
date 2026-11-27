using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace PredatorForge.Ui;

/// <summary>Reads the design tokens (Themes/Tokens.xaml) from code, so drawn elements use the same values as XAML.</summary>
public static class Tok
{
    public static Brush B(string token) => (Brush)System.Windows.Application.Current.FindResource("T." + token);
    public static double N(string token) => (double)System.Windows.Application.Current.FindResource("T." + token);
    public static FontFamily Font => (FontFamily)System.Windows.Application.Current.FindResource("T.font");
    /// <summary>Windows' "show animations" switch: off means nothing moves, values just change.</summary>
    public static bool Motion => SystemParameters.ClientAreaAnimation;

    public static FormattedText Text(string s, double size, Brush brush, FontWeight weight, Visual on) =>
        new(s, CultureInfo.GetCultureInfo("pt-BR"), System.Windows.FlowDirection.LeftToRight,
            new Typeface(Font, FontStyles.Normal, weight, FontStretches.Normal), size, brush,
            VisualTreeHelper.GetDpi(on).PixelsPerDip);

    /// <summary>The brand shape: top-left and bottom-right corners cut at 45 degrees, the other two rounded.</summary>
    public static Geometry Chamfer(Rect r, double cut, double radius)
    {
        cut = Math.Max(0, Math.Min(cut, Math.Min(r.Width, r.Height) / 2));
        radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new Point(r.Left + cut, r.Top), true, true);
            c.LineTo(new Point(r.Right - radius, r.Top), true, false);
            if (radius > 0) c.ArcTo(new Point(r.Right, r.Top + radius), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(r.Right, r.Bottom - cut), true, false);
            c.LineTo(new Point(r.Right - cut, r.Bottom), true, false);
            c.LineTo(new Point(r.Left + radius, r.Bottom), true, false);
            if (radius > 0) c.ArcTo(new Point(r.Left, r.Bottom - radius), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
            c.LineTo(new Point(r.Left, r.Top + cut), true, false);
        }
        g.Freeze();
        return g;
    }

    /// <summary>Diagonal two-tone stripes for a blocked zone (the tokens' hazard pair).</summary>
    public static Brush Hazard()
    {
        var a = B("hazard-a"); var b = B("hazard-b");
        var d = new DrawingGroup();
        using (var c = d.Open())
        {
            c.DrawRectangle(b, null, new Rect(0, 0, 8, 8));
            var stripe = new StreamGeometry();
            using (var s = stripe.Open())
            {
                s.BeginFigure(new Point(0, 8), true, true); s.PolyLineTo(new[] { new Point(4, 8), new Point(8, 4), new Point(8, 0) }, true, false);
                s.BeginFigure(new Point(0, 4), true, true); s.PolyLineTo(new[] { new Point(0, 0), new Point(4, 0) }, true, false);
            }
            c.DrawGeometry(a, null, stripe);
        }
        var brush = new DrawingBrush(d) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None };
        brush.Freeze();
        return brush;
    }
}

/// <summary>Background of panels and controls: fill and outline in the chamfered brand shape.</summary>
public sealed class ChamferBox : System.Windows.Controls.Decorator
{
    private static DependencyProperty Reg<T>(string name, T def) => DependencyProperty.Register(name, typeof(T), typeof(ChamferBox),
        new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FillProperty = Reg<Brush?>(nameof(Fill), null);
    public static readonly DependencyProperty StrokeProperty = Reg<Brush?>(nameof(Stroke), null);
    public static readonly DependencyProperty StrokeWidthProperty = Reg(nameof(StrokeWidth), 1.0);
    public static readonly DependencyProperty CutProperty = Reg(nameof(Cut), 12.0);
    public static readonly DependencyProperty RadiusProperty = Reg(nameof(Radius), 10.0);
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public double StrokeWidth { get => (double)GetValue(StrokeWidthProperty); set => SetValue(StrokeWidthProperty, value); }
    public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 2 || ActualHeight < 2) return;
        double h = StrokeWidth / 2;
        dc.DrawGeometry(Fill, Stroke == null ? null : new Pen(Stroke, StrokeWidth),
            Tok.Chamfer(new Rect(h, h, ActualWidth - StrokeWidth, ActualHeight - StrokeWidth), Cut, Radius));
    }
}

/// <summary>
/// Segmented arc gauge (270 degrees, blocks with a 2 degree gap) with a limit mark. The number is
/// drawn by the host next to it: the gauge never is the only carrier of the value.
/// </summary>
public sealed class SegmentGauge : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(0.0, (d, e) => ((SegmentGauge)d).Animate((double)e.NewValue)));
    private static readonly DependencyProperty ShownProperty = DependencyProperty.Register("Shown", typeof(double), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty LimitProperty = DependencyProperty.Register(nameof(Limit), typeof(double), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SegmentsProperty = DependencyProperty.Register(nameof(Segments), typeof(int), typeof(SegmentGauge),
        new FrameworkPropertyMetadata(27, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Limit { get => (double)GetValue(LimitProperty); set => SetValue(LimitProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public int Segments { get => (int)GetValue(SegmentsProperty); set => SetValue(SegmentsProperty, value); }

    private void Animate(double to)
    {
        if (!Tok.Motion || !IsLoaded) { BeginAnimation(ShownProperty, null); SetValue(ShownProperty, to); return; }
        BeginAnimation(ShownProperty, new DoubleAnimation(to, (Duration)FindResource("T.d-data")) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight), thick = Tok.N("w-gauge");
        if (size < thick * 3) return;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        double r = size / 2 - thick / 2 - 1;
        const double start = 135, sweep = 270, gap = 2;
        int n = Math.Max(3, Segments);
        double per = sweep / n, range = Math.Max(1e-6, Maximum - Minimum);
        double shown = Math.Clamp(((double)GetValue(ShownProperty) - Minimum) / range, 0, 1);
        var on = new Pen(Tok.B("accent"), thick); var off = new Pen(Tok.B("stroke"), thick);
        for (int i = 0; i < n; i++)
        {
            double a0 = start + i * per + gap / 2, a1 = start + (i + 1) * per - gap / 2;
            bool lit = (i + 0.5) / n <= shown || (i == 0 && shown > 0);
            dc.DrawGeometry(null, lit ? on : off, Arc(center, r, a0, a1));
        }
        if (!double.IsNaN(Limit))
        {
            double a = (start + Math.Clamp((Limit - Minimum) / range, 0, 1) * sweep) * Math.PI / 180;
            var dir = new Vector(Math.Cos(a), Math.Sin(a));
            dc.DrawLine(new Pen(Tok.B("paper"), Tok.N("w-line")), center + dir * (r - thick / 2 - 6), center + dir * (r + thick / 2 + 1));
        }
    }

    private static Geometry Arc(Point c, double r, double a0, double a1)
    {
        Point P(double deg) => new(c.X + r * Math.Cos(deg * Math.PI / 180), c.Y + r * Math.Sin(deg * Math.PI / 180));
        var g = new StreamGeometry();
        using (var s = g.Open())
        {
            s.BeginFigure(P(a0), false, false);
            s.ArcTo(P(a1), new Size(r, r), 0, a1 - a0 > 180, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }
}

/// <summary>
/// The approved brand mark: a hexagonal nut with three fan blades cut out of it. The blades turn at a
/// speed proportional to the rpm given; with Windows animations off (or rpm 0) they stand still.
/// </summary>
public sealed class FanMark : FrameworkElement
{
    private const string HexData = "M128.0 24.0 L218.1 76.0 L218.1 180.0 L128.0 232.0 L37.9 180.0 L37.9 76.0 Z";
    private const string BladeData = "M147.1 117.0 A60 60 0 0 1 193.4 118.8 A66 66 0 0 1 168.6 180.0 A44 44 0 0 0 147.1 139.0 A22 22 0 0 0 147.1 117.0 Z M128.0 150.0 A60 60 0 0 1 103.3 189.2 A66 66 0 0 1 62.6 137.2 A44 44 0 0 0 108.9 139.0 A22 22 0 0 0 128.0 150.0 Z M108.9 117.0 A60 60 0 0 1 87.4 76.0 A66 66 0 0 1 152.7 66.8 A44 44 0 0 0 128.0 106.0 A22 22 0 0 0 108.9 117.0 Z";
    private static readonly Geometry Hex = Frozen(HexData), Blades = Frozen(BladeData);
    private static Geometry Frozen(string d) { var g = Geometry.Parse(d); g.Freeze(); return g; }

    public static readonly DependencyProperty RpmProperty = DependencyProperty.Register(nameof(Rpm), typeof(double), typeof(FanMark), new PropertyMetadata(0.0));
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(FanMark),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty HoleProperty = DependencyProperty.Register(nameof(Hole), typeof(Brush), typeof(FanMark),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    /// <summary>Real rpm of the fan this mark stands for; 0 = stopped.</summary>
    public double Rpm { get => (double)GetValue(RpmProperty); set => SetValue(RpmProperty, value); }
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    /// <summary>Colour of the blade cut-outs: the surface the mark sits on.</summary>
    public Brush? Hole { get => (Brush?)GetValue(HoleProperty); set => SetValue(HoleProperty, value); }

    /// <summary>
    /// Milliseconds per visible turn, from the design system: 1 800 000 / rpm, kept between 250 and
    /// 2000 (4000 rpm = 450 ms a turn). A real fan turns too fast to read; this keeps "faster fan,
    /// faster mark" visible. Stopped at rpm 0.
    /// </summary>
    public static double TurnMs(double rpm) => rpm <= 0 ? double.PositiveInfinity : Math.Clamp(1_800_000.0 / rpm, 250, 2000);

    private double _angle, _rpmShown, _lastDrawn = -1;
    private Action? _stopTicker;

    public FanMark()
    {
        // The shared motion ticker (one time source for the whole app). The shown rpm eases toward the real one (time constant 350 ms),
        // so the mark speeds up and slows down instead of jumping; it stops being driven when the control is not on screen.
        void Start() { if (_stopTicker == null && IsVisible) _stopTicker = LiveMotion.OnEveryFrame(Tick); }
        void Stop() { _stopTicker?.Invoke(); _stopTicker = null; }
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
        IsVisibleChanged += (_, _) => { if (IsVisible) Start(); else Stop(); };
    }

    private void Tick(double now, double dt)
    {
        if (!Tok.Motion) { _rpmShown = Rpm; if (_lastDrawn != 0) { _lastDrawn = 0; InvalidateVisual(); } return; }
        dt = Math.Min(dt, 100);
        _rpmShown += (Rpm - _rpmShown) * (1 - Math.Exp(-dt / 350.0));
        if (_rpmShown < 1) { if (_rpmShown < 1 && Rpm <= 0) _rpmShown = 0; return; }
        _angle = (_angle + dt / TurnMs(_rpmShown) * 360) % 360;
        if (Math.Abs(_angle - _lastDrawn) >= 0.4) { _lastDrawn = _angle; InvalidateVisual(); }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size < 4) return;
        double k = size / 208.0;   // the mark's own box is 208 units tall (24..232)
        dc.PushTransform(new TranslateTransform((ActualWidth - 256 * k) / 2, (ActualHeight - 256 * k) / 2));
        dc.PushTransform(new ScaleTransform(k, k));
        dc.DrawGeometry(Fill ?? Tok.B("accent"), null, Hex);
        dc.PushTransform(new RotateTransform(_angle, 128, 128));
        dc.DrawGeometry(Hole ?? Tok.B("ink"), null, Blades);
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}

/// <summary>
/// Fan curve editor: temperature (35 to 100 C) against duty (0 to 100 %). Points are dragged with the
/// mouse or moved with the keyboard; every move is offered to <see cref="Move"/>, which applies the
/// safety rules and answers where the point may go, so the editor cannot draw a curve the rules refuse.
/// Draws the blocked zone under the guard's floor, the zone where the thermal protection takes over,
/// and a live marker at the current temperature.
/// Keyboard: Left/Right temperature, Up/Down duty (Shift = 5 at a time), PageUp/PageDown next/previous point.
/// </summary>
public sealed class CurveEditor : FrameworkElement
{
    private const double PadL = 44, PadR = 16, PadT = 16, PadB = 30, Hit = 14;
    private int[][] _points = Array.Empty<int[]>();
    private int _selected, _drag = -1;

    public CurveEditor() { Focusable = true; FocusVisualStyle = null; Cursor = System.Windows.Input.Cursors.Cross; MinHeight = 200; }

    /// <summary>(index, wanted temperature, wanted duty) → where the point ended up. Null = read-only.</summary>
    public Func<int, int, int, (int temp, int duty)>? Move { get; set; }
    public event Action? Changed;

    public int[][] Points { get => _points; set { _points = value ?? Array.Empty<int[]>(); _selected = Math.Clamp(_selected, 0, Math.Max(0, _points.Length - 1)); InvalidateVisual(); } }
    public int Floor { get; set; } = 25;
    public int CriticalTemp { get; set; } = 90;
    /// <summary>Current temperature of this fan's sensor; negative = no reading (no marker).</summary>
    public int LiveTemp { get; set; } = -1;
    public string Unit { get; set; } = "CPU";
    public int Selected => _selected;

    private double X(double t) => PadL + (t - FanCurve.MinTemp) / (FanCurve.MaxTemp - FanCurve.MinTemp) * (ActualWidth - PadL - PadR);
    private double Y(double d) => PadT + (1 - d / 100.0) * (ActualHeight - PadT - PadB);
    private int TempAt(double x) => (int)Math.Round(FanCurve.MinTemp + (x - PadL) / Math.Max(1, ActualWidth - PadL - PadR) * (FanCurve.MaxTemp - FanCurve.MinTemp));
    private int DutyAt(double y) => (int)Math.Round((1 - (y - PadT) / Math.Max(1, ActualHeight - PadT - PadB)) * 100);

    /// <summary>For automated proof: the on-screen centre of a point, in this element's coordinates.</summary>
    public Point PointCenter(int index) => new(X(_points[index][0]), Y(_points[index][1]));

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 160 || h < 120) return;
        var plot = new Rect(PadL, PadT, w - PadL - PadR, h - PadT - PadB);
        dc.DrawRectangle(Tok.B("pit"), null, new Rect(0, 0, w, h));
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));   // whole area takes the mouse

        var hair = new Pen(Tok.B("line"), Tok.N("w-hair")); var muted = Tok.B("muted"); double small = Tok.N("t-small") - 1;
        foreach (int d in new[] { 0, 25, 50, 75, 100 })
        {
            dc.DrawLine(hair, new Point(plot.Left, Y(d)), new Point(plot.Right, Y(d)));
            var ft = Tok.Text($"{d}%", small, muted, FontWeights.Medium, this);
            dc.DrawText(ft, new Point(plot.Left - ft.Width - 8, Y(d) - ft.Height / 2));
        }
        for (int t = 40; t <= 100; t += 10)
        {
            dc.DrawLine(hair, new Point(X(t), plot.Top), new Point(X(t), plot.Bottom));
            var ft = Tok.Text($"{t}°", small, muted, FontWeights.Medium, this);
            dc.DrawText(ft, new Point(X(t) - ft.Width / 2, plot.Bottom + 8));
        }

        // zona bloqueada: abaixo do piso da protecao nenhuma curva passa
        var hazard = Tok.Hazard();
        var floorRect = new Rect(plot.Left, Y(Floor), plot.Width, plot.Bottom - Y(Floor));
        dc.DrawRectangle(hazard, null, floorRect);
        dc.DrawLine(new Pen(Tok.B("control-stroke"), Tok.N("w-hair")), floorRect.TopLeft, floorRect.TopRight);
        var fl = Tok.Text(Loc.T("curve.floor", (object)Floor), Tok.N("t-label") - 1, muted, FontWeights.SemiBold, this);
        if (fl.Width + 16 < floorRect.Width && fl.Height + 4 < floorRect.Height) dc.DrawText(fl, new Point(floorRect.Right - fl.Width - 8, floorRect.Bottom - fl.Height - 3));

        // zona em que a protecao termica assume
        if (CriticalTemp is > FanCurve.MinTemp and < FanCurve.MaxTemp)
        {
            var danger = new Pen(Tok.B("danger"), Tok.N("w-hair")) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
            dc.DrawLine(danger, new Point(X(CriticalTemp), plot.Top), new Point(X(CriticalTemp), plot.Bottom));
            var dl = Tok.Text(Loc.T("curve.guard", (object)CriticalTemp), Tok.N("t-label") - 1, Tok.B("danger"), FontWeights.SemiBold, this);
            double lx = X(CriticalTemp) - dl.Width - 6;
            if (lx > plot.Left) dc.DrawText(dl, new Point(lx, plot.Top + 4));
        }

        if (_points.Length < 2) return;
        // a curva: plana ate o primeiro ponto, reta entre pontos, plana depois do ultimo
        var line = new StreamGeometry();
        using (var s = line.Open())
        {
            s.BeginFigure(new Point(plot.Left, Y(_points[0][1])), false, false);
            foreach (var p in _points) s.LineTo(new Point(X(p[0]), Y(p[1])), true, true);
            s.LineTo(new Point(plot.Right, Y(_points[^1][1])), true, true);
        }
        line.Freeze();
        dc.DrawGeometry(null, new Pen(Tok.B("accent"), Tok.N("w-bold")) { LineJoin = PenLineJoin.Miter }, line);

        // marcador ao vivo: onde a temperatura atual cai na curva
        if (LiveTemp >= 0)
        {
            int lt = Math.Clamp(LiveTemp, FanCurve.MinTemp, FanCurve.MaxTemp), duty = FanCurve.Target(_points, lt);
            var at = new Point(X(lt), Y(duty));
            dc.DrawLine(new Pen(Tok.B("paper"), Tok.N("w-hair")), new Point(at.X, plot.Top), new Point(at.X, plot.Bottom));
            dc.DrawEllipse(Tok.B("paper"), new Pen(Tok.B("pit"), 2), at, 5, 5);
            var ll = Tok.Text($"{Unit} {LiveTemp} °C → {duty} %", small, Tok.B("paper"), FontWeights.SemiBold, this);
            double tx = at.X + 10 + ll.Width > plot.Right ? at.X - 10 - ll.Width : at.X + 10;
            dc.DrawRectangle(Tok.B("pit"), null, new Rect(tx - 3, plot.Top + 22, ll.Width + 6, ll.Height + 2));
            dc.DrawText(ll, new Point(tx, plot.Top + 23));
        }

        // pontos: losango; o escolhido ganha contorno de papel e o valor ao lado
        for (int i = 0; i < _points.Length; i++)
        {
            var c = new Point(X(_points[i][0]), Y(_points[i][1]));
            bool sel = i == _selected && Move != null;
            double r = sel ? 8 : 6;
            var diamond = new StreamGeometry();
            using (var s = diamond.Open())
            {
                s.BeginFigure(new Point(c.X, c.Y - r), true, true);
                s.PolyLineTo(new[] { new Point(c.X + r, c.Y), new Point(c.X, c.Y + r), new Point(c.X - r, c.Y) }, true, false);
            }
            diamond.Freeze();
            dc.DrawGeometry(Tok.B("accent"), new Pen(sel ? Tok.B("paper") : Tok.B("pit"), 2), diamond);
            if (!sel) continue;
            var vl = Tok.Text($"{_points[i][0]} °C · {_points[i][1]} %", small, Tok.B("paper"), FontWeights.Bold, this);
            double vx = c.X + 12 + vl.Width > plot.Right ? c.X - 12 - vl.Width : c.X + 12;
            double vy = c.Y - 12 - vl.Height < plot.Top ? c.Y + 10 : c.Y - 12 - vl.Height;
            dc.DrawRectangle(Tok.B("pit"), new Pen(Tok.B("stroke"), 1), new Rect(vx - 4, vy - 2, vl.Width + 8, vl.Height + 4));
            dc.DrawText(vl, new Point(vx, vy));
        }

        if (IsKeyboardFocused)   // foco: anel duplo dos tokens
        {
            dc.DrawRectangle(null, new Pen(Tok.B("ink"), 2), new Rect(1, 1, w - 2, h - 2));
            dc.DrawRectangle(null, new Pen(Tok.B("paper"), 2), new Rect(3, 3, w - 6, h - 6));
        }
    }

    private void Offer(int index, int temp, int duty)
    {
        if (Move == null || index < 0 || index >= _points.Length) return;
        var (t, d) = Move(index, temp, duty);
        _points[index][0] = t; _points[index][1] = d;
        InvalidateVisual();
        Changed?.Invoke();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        var p = e.GetPosition(this);
        int best = -1; double bestD = Hit;
        for (int i = 0; i < _points.Length; i++)
        {
            double d = (PointCenter(i) - p).Length;
            if (d <= bestD) { best = i; bestD = d; }
        }
        if (best < 0) return;
        _selected = best;
        if (Move != null) { _drag = best; CaptureMouse(); }
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        if (_drag < 0) return;
        var p = e.GetPosition(this);
        Offer(_drag, TempAt(p.X), DutyAt(p.Y));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (_drag >= 0) { _drag = -1; ReleaseMouseCapture(); } }
    protected override void OnLostMouseCapture(System.Windows.Input.MouseEventArgs e) => _drag = -1;
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (_points.Length == 0) return;
        int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 1;
        var (t, d) = (_points[_selected][0], _points[_selected][1]);
        switch (e.Key)
        {
            case Key.Left: Offer(_selected, t - step, d); break;
            case Key.Right: Offer(_selected, t + step, d); break;
            case Key.Up: Offer(_selected, t, d + step); break;
            case Key.Down: Offer(_selected, t, d - step); break;
            case Key.PageDown: _selected = Math.Min(_points.Length - 1, _selected + 1); InvalidateVisual(); break;
            case Key.PageUp: _selected = Math.Max(0, _selected - 1); InvalidateVisual(); break;
            default: return;
        }
        e.Handled = true;
    }
}

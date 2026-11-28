using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace PredatorForge;

/// <summary>
/// 60 fps Forge UI v2 gamer turbine spool-up opening (pure WPF CompositionTarget.Rendering, zero gradients):
///   Stage 1 (0.00 -> 0.45s): Ignition - slow spin (80 deg/s), scale 0.88, cool blue (#5FA8D3), 0 -> 900 RPM.
///   Stage 2 (0.45 -> 1.35s): Turbo Spool-Up - exponential spin up to 2400 deg/s, turbine grows 0.88 -> 1.16,
///                            24-segment RPM arc sweeps all 4 heat bands, 18 geometric radial streaks fire outward,
///                            corner L-brackets expand.
///   Stage 3 (1.35 -> 1.75s+): Peak Lock-In - 6.200 RPM, PREDATORFORGE v2.1.0 + CALOR SOB COMANDO. lock in sharply.
/// Respects Windows Reduce Motion (ClientAreaAnimation == false) by showing the crisp locked-in frame immediately.
/// </summary>
public partial class SplashWindow : Window
{
    private const double Cx = 280, Cy = 146, ArcR = 76;
    private const int SegCount = 24, StreakCount = 18;

    private static readonly Color HeatBlue = Color.FromRgb(0x5F, 0xA8, 0xD3);
    private static readonly Color HeatWarn = Color.FromRgb(0xE8, 0xB9, 0x31);
    private static readonly Color HeatBrasa = Color.FromRgb(0xF2, 0x54, 0x2D);
    private static readonly Color HeatRed = Color.FromRgb(0xFF, 0x3B, 0x30);
    private static readonly Color DimSeg = Color.FromRgb(0x24, 0x21, 0x1D);
    private static readonly Color Paper = Color.FromRgb(0xEC, 0xE6, 0xDA);
    private static readonly Color BracketIdle = Color.FromRgb(0x51, 0x4B, 0x42);

    private readonly Path[] _segments = new Path[SegCount];
    private readonly SolidColorBrush[] _segBrushes = new SolidColorBrush[SegCount];
    private readonly Path[] _brackets = new Path[4];
    private readonly SolidColorBrush _bracketBrush = new(BracketIdle);
    private readonly SolidColorBrush _nutBrush = new(HeatBlue);
    private readonly SolidColorBrush _rpmBrush = new(HeatBlue);

    private sealed class Streak
    {
        public Line Visual = null!;
        public double Angle, Radius, Speed, Length;
    }

    private readonly Streak[] _streaks = new Streak[StreakCount];
    private readonly Stopwatch _clock = new();
    private double _lastSec, _bladeAngle;
    private bool _subscribed;

    public SplashWindow()
    {
        InitializeComponent();
        HexNut.Fill = _nutBrush;
        RpmTxt.Foreground = _rpmBrush;
        BuildVectorScene();

        Loaded += (_, _) =>
        {
            if (!SystemParameters.ClientAreaAnimation)
            {
                ShowStaticFinal();
                return;
            }
            _clock.Start();
            _lastSec = 0;
            _subscribed = true;
            CompositionTarget.Rendering += OnFrame;
        };

        Closed += (_, _) =>
        {
            if (_subscribed)
            {
                CompositionTarget.Rendering -= OnFrame;
                _subscribed = false;
            }
            _clock.Stop();
        };
    }

    private void BuildVectorScene()
    {
        // 1. 18 radial geometric airflow/spark streaks (placed behind the arc & turbine)
        var streakColors = new[] { HeatBrasa, HeatWarn, Paper };
        for (int i = 0; i < StreakCount; i++)
        {
            double ang = (i * (360.0 / StreakCount) + (i % 3) * 5.0) * Math.PI / 180.0;
            var line = new Line
            {
                Stroke = new SolidColorBrush(streakColors[i % streakColors.Length]),
                StrokeThickness = i % 3 == 0 ? 2.0 : 1.4,
                Opacity = 0,
            };
            FxCanvas.Children.Add(line);
            _streaks[i] = new Streak
            {
                Visual = line,
                Angle = ang,
                Radius = 66 + (i * 19 % 95),
                Speed = 140 + (i % 5) * 45,
                Length = 12 + (i % 4) * 6,
            };
        }

        // 2. 24-segment circular RPM arc (270 deg sweep, from 135 deg to 405 deg)
        const double startDeg = 135, sweepDeg = 270, gapDeg = 2.4;
        double per = sweepDeg / SegCount;
        for (int i = 0; i < SegCount; i++)
        {
            double a0 = startDeg + i * per + gapDeg / 2;
            double a1 = startDeg + (i + 1) * per - gapDeg / 2;
            var brush = new SolidColorBrush(DimSeg);
            var seg = new Path
            {
                Data = MakeArc(Cx, Cy, ArcR, a0, a1),
                Stroke = brush,
                StrokeThickness = 7,
                StrokeStartLineCap = PenLineCap.Flat,
                StrokeEndLineCap = PenLineCap.Flat,
            };
            _segBrushes[i] = brush;
            _segments[i] = seg;
            FxCanvas.Children.Add(seg);
        }

        // 3. 4 corner mounting L-brackets
        for (int i = 0; i < 4; i++)
        {
            var p = new Path { Stroke = _bracketBrush, StrokeThickness = 1.5 };
            _brackets[i] = p;
            FxCanvas.Children.Add(p);
        }
        UpdateBrackets(34);
    }

    private void UpdateBrackets(double inset)
    {
        const double leg = 16, w = 560, h = 360;
        _brackets[0].Data = Geometry.Parse($"M{inset},{inset + leg} L{inset},{inset} L{inset + leg},{inset}");
        _brackets[1].Data = Geometry.Parse($"M{w - inset - leg},{inset} L{w - inset},{inset} L{w - inset},{inset + leg}");
        _brackets[2].Data = Geometry.Parse($"M{inset},{h - inset - leg} L{inset},{h - inset} L{inset + leg},{h - inset}");
        _brackets[3].Data = Geometry.Parse($"M{w - inset - leg},{h - inset} L{w - inset},{h - inset} L{w - inset},{h - inset - leg}");
    }

    private static Color SegmentHeatColor(int i) =>
        i < 6 ? HeatBlue : i < 12 ? HeatWarn : i < 18 ? HeatBrasa : HeatRed;

    private static Color Mix(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromRgb(
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    private static double EaseOut(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return 1 - Math.Pow(1 - t, 3);
    }

    private void ShowStaticFinal()
    {
        TurbineScale.ScaleX = 1.12;
        TurbineScale.ScaleY = 1.12;
        _nutBrush.Color = HeatBrasa;
        _rpmBrush.Color = HeatBrasa;
        _bracketBrush.Color = HeatBrasa;
        for (int i = 0; i < SegCount; i++) _segBrushes[i].Color = SegmentHeatColor(i);
        UpdateBrackets(18);
        RpmTxt.Text = "6.200 RPM";
        BrandBlock.Opacity = 1;
        BrandSlide.Y = 0;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        double t = _clock.Elapsed.TotalSeconds;
        double dt = Math.Clamp(t - _lastSec, 0.001, 0.05);
        _lastSec = t;

        // 3-Stage kinetic curve:
        //   0.00 -> 0.45s : Ignition (slow spin 80 -> 140 deg/s, scale 0.88, 0 -> 900 RPM)
        //   0.45 -> 1.35s : Turbo Spool-Up (exponential 140 -> 2400 deg/s, scale 0.88 -> 1.16, 900 -> 6200 RPM)
        //   1.35 -> 1.75s+: Peak Lock-In (2400 deg/s, scale 1.16, 6.200 RPM, brand lockup)
        double degPerSec, scale, rpm, heatT, bracketInset, streakIntensity;
        if (t < 0.45)
        {
            double u = t / 0.45;
            degPerSec = 80 + 60 * u;
            scale = 0.88;
            rpm = 900 * u;
            heatT = u * 0.2;
            bracketInset = 34 - 2 * u;
            streakIntensity = 0;
        }
        else if (t < 1.35)
        {
            double u = (t - 0.45) / 0.90;
            double exp = Math.Pow(u, 2.35);
            degPerSec = 140 + 2260 * exp;
            scale = 0.88 + 0.28 * EaseOut(u);   // grows smoothly 0.88 -> 1.16
            rpm = 900 + 5300 * Math.Pow(u, 1.6);
            heatT = 0.2 + 0.8 * u;
            bracketInset = 32 - 14 * EaseOut(u);
            streakIntensity = Math.Clamp((u - 0.08) / 0.65, 0, 1);
        }
        else
        {
            double u = Math.Clamp((t - 1.35) / 0.35, 0, 1);
            degPerSec = 2400;
            scale = 1.16;
            rpm = 6200;
            heatT = 1.0;
            bracketInset = 18;
            streakIntensity = 1.0 - 0.35 * u;
        }

        // Spin blades & grow turbine
        _bladeAngle = (_bladeAngle + degPerSec * dt) % 360.0;
        BladeRotate.Angle = _bladeAngle;
        TurbineScale.ScaleX = scale;
        TurbineScale.ScaleY = scale;

        // Heat-band color progression on nut, RPM text, and brackets
        Color curHeat = heatT < 0.35
            ? Mix(HeatBlue, HeatWarn, heatT / 0.35)
            : heatT < 0.78
                ? Mix(HeatWarn, HeatBrasa, (heatT - 0.35) / 0.43)
                : Mix(HeatBrasa, HeatRed, (heatT - 0.78) / 0.22);
        _nutBrush.Color = t >= 1.35 ? HeatBrasa : curHeat;
        _rpmBrush.Color = t >= 1.35 ? HeatBrasa : curHeat;
        _bracketBrush.Color = Mix(BracketIdle, HeatBrasa, Math.Clamp((heatT - 0.3) / 0.7, 0, 1));
        UpdateBrackets(bracketInset);

        // 24-segment RPM arc
        int litSegs = (int)Math.Round(Math.Clamp(rpm / 6200.0, 0, 1) * SegCount);
        for (int i = 0; i < SegCount; i++)
            _segBrushes[i].Color = i < litSegs ? SegmentHeatColor(i) : DimSeg;

        // Live tabular RPM text (Brazilian dot thousands separator or culture-neutral clean format)
        RpmTxt.Text = $"{(int)Math.Round(rpm):N0} RPM";

        // 18 radial geometric airflow/spark streaks
        double speedMult = 0.5 + 2.4 * streakIntensity;
        for (int i = 0; i < StreakCount; i++)
        {
            var st = _streaks[i];
            if (streakIntensity <= 0.01)
            {
                st.Visual.Opacity = 0;
                continue;
            }
            st.Radius += st.Speed * speedMult * dt;
            if (st.Radius > 178) st.Radius = 64 + (i * 7 % 18);
            double r0 = st.Radius;
            double r1 = r0 + st.Length * (0.7 + 1.1 * streakIntensity);
            double cos = Math.Cos(st.Angle), sin = Math.Sin(st.Angle);
            st.Visual.X1 = Cx + cos * r0;
            st.Visual.Y1 = Cy + sin * r0;
            st.Visual.X2 = Cx + cos * r1;
            st.Visual.Y2 = Cy + sin * r1;
            double fade = 1.0 - Math.Clamp((r0 - 64) / 114.0, 0, 1);
            st.Visual.Opacity = streakIntensity * fade * 0.9;
        }

        // Brand lockup enters cleanly during late spool-up / peak lock-in (1.05s -> 1.45s)
        double brandT = EaseOut(Math.Clamp((t - 1.05) / 0.40, 0, 1));
        BrandBlock.Opacity = brandT;
        BrandSlide.Y = 10 * (1 - brandT);
    }

    private static Geometry MakeArc(double cx, double cy, double r, double a0Deg, double a1Deg)
    {
        Point P(double deg) => new(cx + r * Math.Cos(deg * Math.PI / 180.0), cy + r * Math.Sin(deg * Math.PI / 180.0));
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(P(a0Deg), false, false);
            c.ArcTo(P(a1Deg), new Size(r, r), 0, a1Deg - a0Deg > 180, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }
}

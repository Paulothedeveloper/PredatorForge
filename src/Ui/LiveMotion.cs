using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Color = System.Windows.Media.Color;

namespace PredatorForge;

/// <summary>
/// Motion of live readings, as in the design handoff (HANDOFF-PREDATORFORGE.md, "Telemetria"): a number rolls to its new value in 250 ms,
/// a bar or arc slides to it in 400 ms, both with --e-std (cubic-bezier 0.4, 0, 0.2, 1); the colour passes between heat bands in 250 ms
/// (steps, never a gradient). With "reduce motion" on, everything jumps. One shared ticker drives all tweens and listens to
/// CompositionTarget.Rendering only while something is moving.
/// </summary>
public static class LiveMotion
{
    public const double NumberMs = 250, SlideMs = 400, HeatMs = 250;
    public static bool Motion => SystemParameters.ClientAreaAnimation;

    /// <summary>--e-std: cubic-bezier(0.4, 0, 0.2, 1), solved for x by bisection.</summary>
    public static double EaseStd(double x)
    {
        if (x <= 0) return 0; if (x >= 1) return 1;
        double lo = 0, hi = 1, t = x;
        for (int i = 0; i < 24; i++)
        {
            t = (lo + hi) / 2;
            double bx = 3 * (1 - t) * (1 - t) * t * 0.4 + 3 * (1 - t) * t * t * 0.2 + t * t * t;
            if (bx < x) lo = t; else hi = t;
        }
        return 3 * (1 - t) * (1 - t) * t * 0 + 3 * (1 - t) * t * t * 1 + t * t * t;
    }

    /// <summary>Generic cubic-bezier easing (the handoff's curves): Std 0.4,0,0.2,1 · Out 0.16,1,0.3,1 · Snap 0.3,1.4,0.5,1 (the switch only) · In 0.7,0,0.84,0.</summary>
    public static double Bezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0) return 0; if (x >= 1) return 1;
        double lo = 0, hi = 1, t = x;
        for (int i = 0; i < 20; i++)
        {
            t = (lo + hi) / 2;
            double bx = 3 * (1 - t) * (1 - t) * t * x1 + 3 * (1 - t) * t * t * x2 + t * t * t;
            if (bx < x) lo = t; else hi = t;
        }
        return 3 * (1 - t) * (1 - t) * t * y1 + 3 * (1 - t) * t * t * y2 + t * t * t;
    }
    public static double EaseOut(double x) => Bezier(0.16, 1, 0.3, 1, x);
    public static double EaseIn(double x) => Bezier(0.7, 0, 0.84, 0, x);
    public static double EaseSnap(double x) => Bezier(0.3, 1.4, 0.5, 1, x);

    // ---- frame listeners: things that animate continuously (the fan mark) share the same single time source ----
    private static readonly List<Action<double, double>> Listeners = new();
    private static double _lastFrameMs;
    /// <summary>Calls back (nowMs, dtMs) on every rendered frame until the returned action is called. Costs nothing while nobody listens.</summary>
    public static Action OnEveryFrame(Action<double, double> tick)
    {
        Listeners.Add(tick);
        _lastFrameMs = Clock.Elapsed.TotalMilliseconds;
        Subscribe(true);
        return () => { Listeners.Remove(tick); if (Active.Count == 0 && Listeners.Count == 0) Subscribe(false); };
    }

    /// <summary>Every drop-down opens with the same motion: 140 ms, a rise of 6 px and opacity 0 to 1 (--e-out). Closing cannot be animated: the popup is gone at once.</summary>
    public static void AnimateDropdown(System.Windows.Controls.ComboBox cb)
    {
        cb.DropDownOpened += (_, _) =>
        {
            if (!Motion) return;
            if (cb.Template?.FindName("PART_Popup", cb) is System.Windows.Controls.Primitives.Popup pop && pop.Child is FrameworkElement child)
            {
                var move = new TranslateTransform(0, -6);
                child.RenderTransform = move; child.Opacity = 0;
                var tw = new Tween(v => { child.Opacity = v; move.Y = -6 * (1 - v); }, 140, EaseOut);
                tw.To(0); tw.To(1);
            }
        };
    }

    // ---- heat bands (--heat-1..4: info, warn, accent, danger) ----
    private static readonly Color[] Heat =
    {
        Color.FromRgb(0xB9, 0xC4, 0xCC), Color.FromRgb(0xE8, 0xB9, 0x31), Color.FromRgb(0xF2, 0x54, 0x2D), Color.FromRgb(0xFF, 0x6B, 0x5A),
    };
    public static int HeatBand(double celsius) => celsius < 55 ? 0 : celsius < 70 ? 1 : celsius < 85 ? 2 : 3;
    public static Color HeatColor(double celsius) => Heat[HeatBand(celsius)];

    /// <summary>Moves a brush to a new colour in <see cref="HeatMs"/> (the brush must not be frozen).</summary>
    public static void ColorTo(SolidColorBrush brush, Color to)
    {
        if (brush.Color == to) return;
        if (!Motion) { brush.BeginAnimation(SolidColorBrush.ColorProperty, null); brush.Color = to; return; }
        brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(to, TimeSpan.FromMilliseconds(HeatMs)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
    }

    // ---- tweens ----
    private static readonly List<Tween> Active = new();
    private static bool _subscribed;
    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

    private static void Subscribe(bool on)
    {
        if (on == _subscribed) return;
        _subscribed = on;
        if (on) CompositionTarget.Rendering += OnFrame; else CompositionTarget.Rendering -= OnFrame;
    }

    private static void OnFrame(object? sender, EventArgs e)
    {
        double now = Clock.Elapsed.TotalMilliseconds, dt = now - _lastFrameMs;
        _lastFrameMs = now;
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            var t = Active[i];
            if (t.Step(now)) Active.RemoveAt(i);
        }
        for (int i = Listeners.Count - 1; i >= 0; i--) Listeners[i](now, dt);
        if (Active.Count == 0 && Listeners.Count == 0) Subscribe(false);
    }

    /// <summary>A value that glides to its target. <c>Show</c> is called with each intermediate value (only when the shown value changed).</summary>
    public sealed class Tween
    {
        private readonly Action<double> _show;
        private readonly double _ms;
        private double _from, _to, _start, _current;
        private bool _running, _hasValue;

        private readonly Func<double, double> _ease;
        public Tween(Action<double> show, double ms, Func<double, double>? ease = null) { _show = show; _ms = ms; _ease = ease ?? EaseStd; }
        public double Current => _current;
        public double Target => _to;

        public void To(double target)
        {
            if (_hasValue && target == _to) return;
            if (!_hasValue || !Motion) { _hasValue = true; _from = _to = _current = target; _running = false; _show(target); return; }
            _from = _current; _to = target; _start = Clock.Elapsed.TotalMilliseconds;
            if (!_running) { _running = true; Active.Add(this); Subscribe(true); }
        }

        internal bool Step(double now)
        {
            double t = Math.Clamp((now - _start) / _ms, 0, 1);
            _current = _from + (_to - _from) * _ease(t);
            _show(_current);
            if (t < 1) return false;
            _running = false; _current = _to;
            return true;
        }
    }
}

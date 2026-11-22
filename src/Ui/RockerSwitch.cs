using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;

using Point = System.Windows.Point;
using Size = System.Windows.Size;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using ComboBox = System.Windows.Controls.ComboBox;
using TextBox = System.Windows.Controls.TextBox;
using Button = System.Windows.Controls.Button;

using Brush = System.Windows.Media.Brush;
using Pen = System.Windows.Media.Pen;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using FlowDirection = System.Windows.FlowDirection;
using Orientation = System.Windows.Controls.Orientation;
using PredatorForge.Ui;

namespace PredatorForge;

public enum SwitchState { Idle, Pending, Refused, Locked }

/// <summary>
/// The approved rocker switch (docs/ui-codex/v2/rascunhos/interruptor.html, viewBox 64 x 32): two key halves, the left "O", the right "I".
/// Clicking does NOT change the value: it raises <see cref="Requested"/> and the owner sets <see cref="IsOn"/> only after the hardware
/// read-back, going through <see cref="SwitchState.Pending"/> (warn face, fixed) and ending in Idle or <see cref="SwitchState.Refused"/>.
/// Locked = read only on this model. This is the only on/off control of the app: no check boxes, no toggle buttons.
/// </summary>
public sealed class RockerSwitch : FrameworkElement
{
    public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(nameof(IsOn), typeof(bool), typeof(RockerSwitch),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((RockerSwitch)d).Sync()));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(SwitchState), typeof(RockerSwitch),
        new FrameworkPropertyMetadata(SwitchState.Idle, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((RockerSwitch)d).Sync()));

    public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }
    public SwitchState State { get => (SwitchState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>The value the user asked for.</summary>
    public event Action<bool>? Requested;

    private bool _hover, _down;
    private double _pos = double.NaN;      // 0 = off, 1 = on: the keys travel between them (160 ms, --e-snap: passes 4 % and settles)
    private double _press;                  // 0..1 how far both halves are pushed flat (70 ms, --e-out)
    private LiveMotion.Tween? _posTw, _pressTw;

    private void AnimateTo(bool on)
    {
        _posTw ??= new LiveMotion.Tween(v => { _pos = v; InvalidateVisual(); }, 160, LiveMotion.EaseSnap);
        _posTw.To(on ? 1 : 0);
    }

    private void Press(bool down)
    {
        _pressTw ??= new LiveMotion.Tween(v => { _press = v; InvalidateVisual(); }, 70, LiveMotion.EaseOut);
        _pressTw.To(down ? 1 : 0);
    }

    public RockerSwitch()
    {
        Focusable = true; Cursor = Cursors.Hand; Width = 52; Height = 26;
        FocusVisualStyle = null;
        Sync();
    }

    private void Sync() { AnimateTo(IsOn); AutomationProperties.SetName(this, AutomationProperties.GetName(this)); IsEnabled = State != SwitchState.Locked; Cursor = State == SwitchState.Locked ? Cursors.No : Cursors.Hand; }

    protected override Size MeasureOverride(Size a) => new(Width, Height);

    private void Ask() { if (State is SwitchState.Pending or SwitchState.Locked) return; Requested?.Invoke(!IsOn); }

    protected override void OnMouseEnter(MouseEventArgs e) { _hover = true; InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { _hover = false; _down = false; Press(false); InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); _down = true; Press(true); InvalidateVisual(); e.Handled = true; }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { bool go = _down; _down = false; Press(false); InvalidateVisual(); if (go) Ask(); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Key is Key.Space or Key.Enter) { Ask(); e.Handled = true; } base.OnKeyDown(e); }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double k = Math.Min(ActualWidth / 64, ActualHeight / 32);
        dc.PushTransform(new ScaleTransform(k, k));
        bool on = IsOn, pend = State == SwitchState.Pending, locked = State == SwitchState.Locked, refused = State == SwitchState.Refused;
        if (double.IsNaN(_pos)) _pos = on ? 1 : 0;
        double flat = locked ? 1 : _press;

        if (IsKeyboardFocused)
        {
            dc.DrawRoundedRectangle(null, new Pen(Tok.B("paper"), 1.5), new Rect(-2.5, -2.5, 69, 37), 3, 3);
            dc.DrawRoundedRectangle(null, new Pen(Tok.B("accent"), 1.5), new Rect(-1, -1, 66, 34), 2, 2);
        }
        var outline = refused ? Tok.B("danger") : _hover && !locked ? Tok.B("paper") : locked ? Tok.B("stroke") : Tok.B("control-stroke");
        var shell = new PathGeometry(new[] { new PathFigure(new Point(6, .75), new PathSegment[]
        {
            new LineSegment(new Point(61.25, .75), true), new LineSegment(new Point(63.25, 2.75), true), new LineSegment(new Point(63.25, 26), true),
            new LineSegment(new Point(58, 31.25), true), new LineSegment(new Point(2.75, 31.25), true), new LineSegment(new Point(.75, 29.25), true),
            new LineSegment(new Point(.75, 6), true),
        }, true) });
        dc.DrawGeometry(Tok.B("pit"), new Pen(outline, 1.5), shell);

        // The left half is sunk while off (pos 0) and rises as the switch goes on; the right one is the mirror. Both pass through
        // the level plane in the middle of the travel, as the approved piece does.
        double dLeft = 1 - Math.Clamp(_pos, 0, 1.04), dRight = Math.Clamp(_pos, 0, 1.04);
        double glow = Math.Clamp((_pos - 0.6) / 0.4, 0, 1);
        Half(dc, left: true, dLeft, flat, glow: 0, pend, locked);
        Half(dc, left: false, dRight, flat, glow, pend, locked);
        dc.DrawRectangle(Tok.B("pit"), null, new Rect(31, 4, 2, 25));   // the crease
        if (locked) DrawLock(dc);
        dc.Pop();
    }

    private static Point Mix(Point a, Point b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    private static Color MixC(Color a, Color b, double t) =>
        Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    private static Color C(string token) => ((SolidColorBrush)Tok.B(token)).Color;

    /// <param name="d">0 raised .. 1 sunk (may overshoot a little on the snap)</param>
    private void Half(DrawingContext dc, bool left, double d, double flat, double glow, bool pending, bool locked)
    {
        Point[] up = { new(4, 3), new(31, 4), new(31, 28), new(4, 29) }, sunk = { new(4, 5), new(31, 4), new(31, 28), new(4, 27) }, level = { new(4, 5), new(31, 5), new(31, 29), new(4, 29) };
        var pts = new Point[4];
        // through the level plane in the middle: raised -> level (first half) -> sunk (second half)
        for (int i = 0; i < 4; i++)
        {
            var travel = d < 0.5 ? Mix(up[i], level[i], d * 2) : Mix(level[i], sunk[i], (d - 0.5) * 2);
            pts[i] = Mix(travel, level[i], flat);
        }
        if (!left) for (int i = 0; i < 4; i++) pts[i] = new Point(64 - pts[i].X, pts[i].Y);
        var raised = C("raised"); var control = C("control");
        Color face = MixC(raised, control, Math.Clamp(d, 0, 1));
        if (!left && glow > 0) face = MixC(face, C("accent"), glow);
        if (pending) face = C("warn");
        if (locked) face = C("hazard-b");
        var g = new PathGeometry(new[] { new PathFigure(pts[0], pts.Skip(1).Select(p => (PathSegment)new LineSegment(p, true)).ToArray(), true) });
        if (!left && glow > 0.05 && !pending && !locked) dc.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(0x55 * glow), 0xF2, 0x54, 0x2D)), null, new Rect(34, 6, 28, 26));
        dc.DrawGeometry(new SolidColorBrush(face), null, g);
        double wall = Math.Clamp(1 - d * 2, 0, 1) * (1 - flat);
        if (wall > 0.02)
        {
            var bevel = C("bevel-light");
            var wg = new PathGeometry(new[] { new PathFigure(left ? new Point(4, 3) : new Point(60, 3), new PathSegment[]
            { new LineSegment(left ? new Point(8, 3.15) : new Point(56, 3.15), true), new LineSegment(left ? new Point(8, 28.85) : new Point(56, 28.85), true), new LineSegment(left ? new Point(4, 29) : new Point(60, 29), true) }, true) });
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(255 * wall), bevel.R, bevel.G, bevel.B)), null, wg);
        }
        bool active = left ? d < 0.5 : d > 0.5;   // the half that is "on top" of the choice
        Brush mark = pending ? Tok.B("ink") : (!left && glow > 0.5) ? Tok.B("accent-ink") : active ? Tok.B("paper") : Tok.B("muted");
        var pen = new Pen(mark, 2);
        double dy = flat > 0.5 ? 1 : 0;
        if (left)
        {
            var o = new PathGeometry(new[] { new PathFigure(new Point(16, 11 + dy), new PathSegment[]
            { new LineSegment(new Point(20, 11 + dy), true), new LineSegment(new Point(23, 14 + dy), true), new LineSegment(new Point(23, 18 + dy), true),
              new LineSegment(new Point(20, 21 + dy), true), new LineSegment(new Point(16, 21 + dy), true), new LineSegment(new Point(13, 18 + dy), true), new LineSegment(new Point(13, 14 + dy), true) }, true) });
            dc.DrawGeometry(null, pen, o);
        }
        else dc.DrawLine(pen, new Point(46, 11 + dy), new Point(46, 21 + dy));
    }

    private static void DrawLock(DrawingContext dc)
    {
        var pen = new Pen(Tok.B("muted"), 1.5);
        dc.DrawRectangle(null, pen, new Rect(28, 16, 8, 7));
        dc.DrawGeometry(null, pen, Geometry.Parse("M29,16 L29,12 L30,11 L34,11 L35,12 L35,16"));
    }
}

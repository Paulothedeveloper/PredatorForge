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

    public RockerSwitch()
    {
        Focusable = true; Cursor = Cursors.Hand; Width = 52; Height = 26;
        FocusVisualStyle = null;
        Sync();
    }

    private void Sync() { AutomationProperties.SetName(this, AutomationProperties.GetName(this)); IsEnabled = State != SwitchState.Locked; Cursor = State == SwitchState.Locked ? Cursors.No : Cursors.Hand; }

    protected override Size MeasureOverride(Size a) => new(Width, Height);

    private void Ask() { if (State is SwitchState.Pending or SwitchState.Locked) return; Requested?.Invoke(!IsOn); }

    protected override void OnMouseEnter(MouseEventArgs e) { _hover = true; InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { _hover = false; _down = false; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); _down = true; InvalidateVisual(); e.Handled = true; }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { bool go = _down; _down = false; InvalidateVisual(); if (go) Ask(); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Key is Key.Space or Key.Enter) { Ask(); e.Handled = true; } base.OnKeyDown(e); }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double k = Math.Min(ActualWidth / 64, ActualHeight / 32);
        dc.PushTransform(new ScaleTransform(k, k));
        bool on = IsOn, pend = State == SwitchState.Pending, locked = State == SwitchState.Locked, refused = State == SwitchState.Refused;
        bool flat = _down || locked;

        if (IsKeyboardFocused)
        {
            dc.DrawRoundedRectangle(null, new Pen(Tok.B("paper"), 1.5), new Rect(-2.5, -2.5, 69, 37), 3, 3);
            dc.DrawRoundedRectangle(null, new Pen(Tok.B("accent"), 1.5), new Rect(-1, -1, 66, 34), 2, 2);
        }
        var outline = refused ? Tok.B("danger") : _hover && !locked ? Tok.B("paper") : locked ? Tok.B("stroke") : Tok.B("control-stroke");
        // The shell: chamfered lower right corner.
        var shell = new PathGeometry(new[] { new PathFigure(new Point(6, .75), new PathSegment[]
        {
            new LineSegment(new Point(61.25, .75), true), new LineSegment(new Point(63.25, 2.75), true), new LineSegment(new Point(63.25, 26), true),
            new LineSegment(new Point(58, 31.25), true), new LineSegment(new Point(2.75, 31.25), true), new LineSegment(new Point(.75, 29.25), true),
            new LineSegment(new Point(.75, 6), true),
        }, true) });
        dc.DrawGeometry(Tok.B("pit"), new Pen(outline, 1.5), shell);

        Half(dc, left: true, down: !on, flat, on, pend, locked);
        Half(dc, left: false, down: on, flat, on, pend, locked);
        dc.DrawRectangle(Tok.B("pit"), null, new Rect(31, 4, 2, 25));   // the crease
        if (locked) DrawLock(dc);
        dc.Pop();
    }

    private void Half(DrawingContext dc, bool left, bool down, bool flat, bool on, bool pending, bool locked)
    {
        Point[] up = { new(4, 3), new(31, 4), new(31, 28), new(4, 29) }, sunk = { new(4, 5), new(31, 4), new(31, 28), new(4, 27) }, level = { new(4, 5), new(31, 5), new(31, 29), new(4, 29) };
        var pts = flat ? level : down ? sunk : up;
        if (!left) pts = pts.Select(p => new Point(64 - p.X, p.Y)).ToArray();
        bool lit = !left && on && !pending && !locked;   // the one glow: only under the sunk right face when really on
        Brush face = pending ? Tok.B("warn") : lit ? Tok.B("accent") : down || flat ? Tok.B("control") : Tok.B("raised");
        if (locked) face = Tok.B("hazard-b");
        var g = new PathGeometry(new[] { new PathFigure(pts[0], pts.Skip(1).Select(p => (PathSegment)new LineSegment(p, true)).ToArray(), true) });
        if (lit) dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0x55, 0xF2, 0x54, 0x2D)), null, new Rect(34, 6, 28, 26));
        dc.DrawGeometry(face, null, g);
        if (!down && !flat)
        {
            // Raised key: a wall on the outer side.
            var wall = new PathGeometry(new[] { new PathFigure(left ? new Point(4, 3) : new Point(60, 3), new PathSegment[]
            { new LineSegment(left ? new Point(8, 3.15) : new Point(56, 3.15), true), new LineSegment(left ? new Point(8, 28.85) : new Point(56, 28.85), true), new LineSegment(left ? new Point(4, 29) : new Point(60, 29), true) }, true) });
            dc.DrawGeometry(Tok.B("bevel-light"), null, wall);
        }
        Brush mark = pending ? Tok.B("ink") : lit ? Tok.B("accent-ink") : on == !left ? Tok.B("paper") : Tok.B("muted");
        var pen = new Pen(mark, 2);
        double dy = flat ? 1 : 0;
        if (left)
        {
            var o = new PathGeometry(new[] { new PathFigure(new Point(16, 11 + dy), new PathSegment[]
            { new LineSegment(new Point(20, 11 + dy), true), new LineSegment(new Point(23, 14 + dy), true), new LineSegment(new Point(23, 18 + dy), true),
              new LineSegment(new Point(20, 21 + dy), true), new LineSegment(new Point(16, 21 + dy), true), new LineSegment(new Point(13, 18 + dy), true), new LineSegment(new Point(13, 14 + dy), true) }, true) });
            dc.DrawGeometry(null, pen, o);
        }
        else dc.DrawLine(pen, new Point(46, 11 + dy), new Point(46, 21 + dy));   // the bar of the right half (mirrored x = 64 - 18)
    }

    private static void DrawLock(DrawingContext dc)
    {
        var pen = new Pen(Tok.B("muted"), 1.5);
        dc.DrawRectangle(null, pen, new Rect(28, 16, 8, 7));
        dc.DrawGeometry(null, pen, Geometry.Parse("M29,16 L29,12 L30,11 L34,11 L35,12 L35,16"));
    }
}

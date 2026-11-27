// Interactive HSV color wheel in WPF (WriteableBitmap, Forge UI v2 chrome: flat, crisp 1px ring, no drop shadow).
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace PredatorForge;

public sealed class ColorWheel : FrameworkElement
{
    private WriteableBitmap? _wheel;
    private int _wheelPx;
    private double _hue;          // 0..360
    private double _sat = 1.0;    // 0..1
    private bool _dragging;

    public event Action<byte, byte, byte>? ColorChanged;

    public ColorWheel()
    {
        Width = 152;
        Height = 152;
        Cursor = Cursors.Cross;
        SnapsToDevicePixels = true;
    }

    public void SetRgb(byte r, byte g, byte b)
    {
        RgbToHs(r, g, b, out _hue, out _sat);
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) => new(Width, Height);

    private void EnsureBitmap(int px)
    {
        if (_wheel != null && _wheelPx == px) return;
        _wheelPx = px;
        _wheel = new WriteableBitmap(px, px, 96, 96, PixelFormats.Bgra32, null);
        var buf = new uint[px * px];
        double half = px / 2.0;
        double rad = half - 1.5;
        for (int y = 0; y < px; y++)
        {
            double dy = (y + 0.5) - half;
            for (int x = 0; x < px; x++)
            {
                double dx = (x + 0.5) - half;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > rad + 1.0) { buf[y * px + x] = 0; continue; }
                double sat = Math.Clamp(dist / rad, 0, 1);
                double hue = (Math.Atan2(dy, dx) * 180.0 / Math.PI + 360.0) % 360.0;
                HsvToRgb(hue, sat, 1.0, out byte rr, out byte gg, out byte bb);
                byte alpha = dist <= rad ? (byte)255 : (byte)Math.Clamp((1.0 - (dist - rad)) * 255, 0, 255);
                buf[y * px + x] = ((uint)alpha << 24) | ((uint)rr << 16) | ((uint)gg << 8) | bb;
            }
        }
        _wheel.WritePixels(new Int32Rect(0, 0, px, px), buf, px * 4, 0);
        _wheel.Freeze();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size < 24) return;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        int px = Math.Max(32, (int)Math.Round(size * dpi));
        EnsureBitmap(px);

        double ox = (ActualWidth - size) / 2;
        double oy = (ActualHeight - size) / 2;
        dc.DrawImage(_wheel, new Rect(ox, oy, size, size));
        dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromRgb(0x51, 0x4B, 0x42)), 1.2),
            new Point(ox + size / 2, oy + size / 2), size / 2 - 1, size / 2 - 1);

        // Selection ring
        double rad = size / 2 - 2;
        double angle = _hue * Math.PI / 180.0;
        double mx = ox + size / 2 + Math.Cos(angle) * _sat * rad;
        double my = oy + size / 2 + Math.Sin(angle) * _sat * rad;
        HsvToRgb(_hue, _sat, 1.0, out byte cr, out byte cg, out byte cb);
        var fill = new SolidColorBrush(Color.FromRgb(cr, cg, cb));
        dc.DrawEllipse(fill, new Pen(new SolidColorBrush(Color.FromRgb(0x12, 0x11, 0x10)), 2.5), new Point(mx, my), 6.5, 6.5);
        dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromRgb(0xEC, 0xE6, 0xDA)), 1.5), new Point(mx, my), 8, 8);
    }

    private void PickAt(Point p)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size < 24) return;
        double cx = ActualWidth / 2, cy = ActualHeight / 2;
        double rad = size / 2 - 2;
        double dx = p.X - cx, dy = p.Y - cy;
        _hue = (Math.Atan2(dy, dx) * 180.0 / Math.PI + 360.0) % 360.0;
        _sat = Math.Clamp(Math.Sqrt(dx * dx + dy * dy) / rad, 0, 1);
        InvalidateVisual();
        HsvToRgb(_hue, _sat, 1.0, out byte r, out byte g, out byte b);
        ColorChanged?.Invoke(r, g, b);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _dragging = true;
        CaptureMouse();
        PickAt(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_dragging) return;
        PickAt(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) => _dragging = false;

    public static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
    {
        h = (h % 360 + 360) % 360;
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = v - c;
        (double r1, double g1, double b1) = h < 60 ? (c, x, 0.0) : h < 120 ? (x, c, 0.0) : h < 180 ? (0.0, c, x)
            : h < 240 ? (0.0, x, c) : h < 300 ? (x, 0.0, c) : (c, 0.0, x);
        r = (byte)Math.Round((r1 + m) * 255);
        g = (byte)Math.Round((g1 + m) * 255);
        b = (byte)Math.Round((b1 + m) * 255);
    }

    public static void RgbToHs(byte r, byte g, byte b, out double h, out double s)
    {
        double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
        double max = Math.Max(rf, Math.Max(gf, bf)), min = Math.Min(rf, Math.Min(gf, bf));
        double d = max - min;
        s = max <= 0 ? 0 : d / max;
        if (d <= 1e-6) { h = 0; return; }
        h = max == rf ? 60 * (((gf - bf) / d) % 6)
          : max == gf ? 60 * ((bf - rf) / d + 2)
          : 60 * ((rf - gf) / d + 4);
        if (h < 0) h += 360;
    }
}

// Live animated mini-keyboard thumbnail for the 147-effect gallery.
// Adapted from RaptorSense.App\EffectThumbnail.cs (GPL-3.0-or-later, see THIRD_PARTY_NOTICES.md) for WPF WriteableBitmap
// with Forge UI v2 charcoal plate (#121110) and unlit key caps (#1C1A17).
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RaptorSense.Audio;
using RaptorSense.Layout;
using RaptorSense.Lighting;
using Color = System.Windows.Media.Color;
using CoreFrame = RaptorSense.Lighting.Frame;
using RgbCore = RaptorSense.Lighting.Rgb;

namespace PredatorForge;

public sealed class EffectThumbnail : FrameworkElement
{
    private const int Gap = -1, Outside = -2;
    private const uint PlateColor = 0xFF121110;   // Forge UI v2 charcoal ink
    private const uint OffKeyColor = 0xFF24211D;  // Forge UI v2 raised charcoal

    private static readonly Dictionary<(int W, int H), int[]> Maps = new();

    private readonly IEffect _shown;
    private readonly bool _zoned;
    private readonly CoreFrame _frame = new();
    private readonly RgbCore[] _cells = new RgbCore[CoreFrame.CellCount];
    private readonly uint[] _colors = new uint[CoreFrame.CellCount];
    private readonly RgbCore[] _lastShown = new RgbCore[CoreFrame.CellCount];
    private IEffect? _copy;
    private WriteableBitmap? _picture;
    private uint[]? _pixels;
    private double _time, _realTime;

    private readonly Rgb[] _zoneBuf = new Rgb[4];
    private readonly RgbCore[] _zoneCoreBuf = new RgbCore[4];

    public EffectThumbnail(IEffect effect, bool zoned = true)
    {
        _shown = effect;
        _zoned = zoned;
        Height = 62;
        SnapsToDevicePixels = true;
    }

    public IEffect ShownEffect => _shown;
    public bool HoldsPicture => _picture != null || _copy != null;
    public double LastSeen { get; set; }

    public void Advance(double seconds, EffectSettings settings, DemoAudio audio, IReadOnlyList<int> presses)
    {
        _copy ??= Effects.CreateCopy(_shown);
        _time += seconds * settings.Speed;
        _realTime += seconds;
        _frame.Fill(RgbCore.Black);
        if (_copy != null)
        {
            try { _copy.Render(_frame, new EffectContext(_time, _realTime, seconds, settings, _shown.UsesAudio ? audio : null, _shown.UsesKeys ? presses : Array.Empty<int>())); }
            catch { }
        }
        else if (_shown == Effects.Painted)
        {
            Effects.Painted.Render(_frame, new EffectContext(_time, _realTime, seconds, settings, null, Array.Empty<int>()));
        }
        else
        {
            foreach (int cell in KeyGeometry.Cells)
                _frame[cell] = RgbCore.FromHsv(14 + KeyGeometry.U(cell) * 35, 0.85, 0.75);
        }

        if (_zoned)
        {
            RaptorZoneFx.ProjectToFourZones(_frame.Cells, _zoneBuf);
            for (int z = 0; z < 4; z++) _zoneCoreBuf[z] = new RgbCore(_zoneBuf[z].R, _zoneBuf[z].G, _zoneBuf[z].B);
            FourZoneLayout.Spread(_zoneCoreBuf, _cells);
        }
        else _frame.Cells.CopyTo(_cells);

        if (_picture != null && _cells.AsSpan().SequenceEqual(_lastShown)) return;
        _cells.CopyTo(_lastShown, 0);
        Paint();
    }

    public void Release()
    {
        _picture = null;
        _pixels = null;
        Array.Clear(_lastShown);
        _copy = null;
        _time = _realTime = 0;
        InvalidateVisual();
    }

    private void Paint()
    {
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        int width = (int)Math.Round(ActualWidth * dpi), height = (int)Math.Round(ActualHeight * dpi);
        if (width < 16 || height < 12) return;
        if (_picture == null || _picture.PixelWidth != width || _picture.PixelHeight != height)
        {
            _picture = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            _pixels = new uint[width * height];
        }
        var map = MapFor(width, height);
        for (int cell = 0; cell < CoreFrame.CellCount; cell++)
        {
            var c = _cells[cell];
            _colors[cell] = c == RgbCore.Black ? OffKeyColor : 0xFF000000u | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
        }
        var target = _pixels!;
        for (int i = 0; i < target.Length; i++)
        {
            int key = map[i];
            target[i] = key >= 0 ? _colors[key] : key == Gap ? PlateColor : 0;
        }
        _picture.WritePixels(new Int32Rect(0, 0, width, height), target, width * 4, 0);
        InvalidateVisual();
    }

    private static int[] MapFor(int width, int height)
    {
        if (Maps.TryGetValue((width, height), out var map)) return map;
        map = new int[width * height];
        double padX = width * 0.03, padY = height * 0.08;
        double scale = Math.Min((width - 2 * padX) / PhysicalLayout.Width, (height - 2 * padY) / PhysicalLayout.Height);
        double left = (width - PhysicalLayout.Width * scale) / 2, top = (height - PhysicalLayout.Height * scale) / 2;
        double plateRadius = Math.Min(width, height) * 0.12, keyRadius = 6 * scale;
        Array.Fill(map, Gap);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (!InsideRounded(x + 0.5, y + 0.5, 0, 0, width, height, plateRadius)) map[y * width + x] = Outside;
        foreach (var key in KeyMap.Keys)
        {
            if (PhysicalLayout.For(key.Label) is not { } r) continue;
            double x0 = left + r.X * scale, y0 = top + r.Y * scale, w = r.Width * scale, h = r.Height * scale;
            int yStart = Math.Max(0, (int)y0), yEnd = Math.Min(height - 1, (int)(y0 + h));
            int xStart = Math.Max(0, (int)x0), xEnd = Math.Min(width - 1, (int)(x0 + w));
            for (int y = yStart; y <= yEnd; y++)
                for (int x = xStart; x <= xEnd; x++)
                    if (InsideRounded(x + 0.5, y + 0.5, x0, y0, w, h, keyRadius)) map[y * width + x] = key.Cell;
        }
        Maps[(width, height)] = map;
        return map;
    }

    private static bool InsideRounded(double px, double py, double x, double y, double w, double h, double radius)
    {
        if (px < x || py < y || px >= x + w || py >= y + h) return false;
        double dx = Math.Max(Math.Max(x + radius - px, px - (x + w - radius)), 0);
        double dy = Math.Max(Math.Max(y + radius - py, py - (y + h - radius)), 0);
        return dx * dx + dy * dy <= radius * radius;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_picture != null) dc.DrawImage(_picture, new Rect(0, 0, ActualWidth, ActualHeight));
        else dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(0x12, 0x11, 0x10)), null, new Rect(0, 0, ActualWidth, ActualHeight), 6, 6);
    }
}

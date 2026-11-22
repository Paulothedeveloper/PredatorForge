// The key positions and the zone boundaries are adapted from RaptorSense's PhysicalLayout / FourZoneLayout
// (c) aaronparayil, GPL-3.0-or-later; see THIRD_PARTY_NOTICES.md. The drawing is ours.
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using Point = System.Windows.Point;
using Size = System.Windows.Size;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using ComboBox = System.Windows.Controls.ComboBox;
using TextBox = System.Windows.Controls.TextBox;
using Button = System.Windows.Controls.Button;

using Pen = System.Windows.Media.Pen;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using FlowDirection = System.Windows.FlowDirection;
using Orientation = System.Windows.Controls.Orientation;
using PredatorForge.Ui;

namespace PredatorForge;

/// <summary>Where every key sits, in layout units (a key pitch is 64.3), and which of the four lighting zones lies under it.</summary>
public static class KeyboardLayout
{
    public readonly record struct Cap(string Label, double X, double Y, double W, double H, int Zone);

    private const double Pitch = 64.3, KeyW = 52, SmallW = 46, FW = 45, RowH = 52, FRowH = 34;
    private const double Row1 = 48, Row2 = 114, Row3 = 180, Row4 = 246, Row5 = 312;
    private static readonly double[] NumpadX = { 967, 1025, 1082, 1139 };
    /// <summary>Left edge of zones 2, 3 and 4 (the main block is about 945 wide; the numpad and arrows are zone 4).</summary>
    public static readonly double[] ZoneStarts = { 315, 630, 950 };

    public static IReadOnlyList<Cap> Caps { get; } = Build();
    public static double Width { get; } = Caps.Max(c => c.X + c.W);
    public static double Height { get; } = Caps.Max(c => c.Y + c.H);

    public static int ZoneAt(double centerX) { int z = 0; while (z < ZoneStarts.Length && centerX >= ZoneStarts[z]) z++; return z; }

    private static List<Cap> Build()
    {
        var list = new List<Cap>();
        void Add(string label, double x, double y, double w, double h)
        {
            bool arrow = label is "▲" or "▼" or "◀" or "▶";
            list.Add(new Cap(label, x, y, w, h, arrow ? 3 : ZoneAt(x + w / 2)));
        }
        void Run(IEnumerable<string> labels, double startX, double y) { int i = 0; foreach (var l in labels) Add(l, startX + i++ * Pitch, y, KeyW, RowH); }

        string[] fRow = { "Esc", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "PrtSc", "Ins", "Del" };
        double[] fX = { 0, 69, 126, 183, 240, 309, 366, 423, 480, 549, 606, 663, 720, 789, 846, 903 };
        for (int i = 0; i < fRow.Length; i++) Add(fRow[i], fX[i], 0, i == 0 ? 47 : FW, FRowH);
        string[] media = { "Prev", "Play", "Next", "Pwr" };
        for (int i = 0; i < media.Length; i++) Add(media[i], NumpadX[i], 0, FW, FRowH);

        Add("`", 0, Row1, 50, RowH); Run(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" }, 57, Row1); Add("Bksp", 828, Row1, 117, RowH);
        Add("Tab", 0, Row2, 75, RowH); Run(new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]" }, 87, Row2); Add("\\", 859, Row2, 86, RowH);
        Add("Caps", 0, Row3, 87, RowH); Run(new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'" }, 97, Row3); Add("Enter", 805, Row3, 140, RowH);
        Add("Shift", 0, Row4, 117, RowH); Run(new[] { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/" }, 129, Row4); Add("Shift", 773, Row4, 112, RowH); Add("▲", 897, Row4, 50, RowH);
        Run(new[] { "Ctrl", "Fn", "Win", "Alt" }, 0, Row5); Add("", 257, Row5, 312, RowH); Run(new[] { "Alt", "Menu" }, 580, Row5); Add("Ctrl", 709, Row5, 110, RowH);
        Add("◀", 832, Row5, 50, RowH); Add("▼", 897, Row5, 50, RowH); Add("▶", 961, Row5, 50, RowH);

        string[][] numpad = { new[] { "", "Num", "/", "*" }, new[] { "7", "8", "9", "-" }, new[] { "4", "5", "6", "+" }, new[] { "1", "2", "3" } };
        double[] numpadY = { Row1, Row2, Row3, Row4 };
        for (int r = 0; r < numpad.Length; r++)
            for (int c = 0; c < numpad[r].Length; c++) Add(numpad[r][c], NumpadX[c], numpadY[r], SmallW, RowH);
        Add("Enter", NumpadX[3], Row4, SmallW, Row5 + RowH - Row4);
        Add("0", NumpadX[1], Row5, SmallW, RowH); Add(".", NumpadX[2], Row5, SmallW, RowH);
        return list;
    }
}

/// <summary>
/// The keyboard drawn to scale, every key lit with its zone's colour. Frame = the four zone colours (the same frames that go to the
/// keyboard); Brightness scales them like the firmware does. Redraws only when a colour changed. Click a key to pick its zone.
/// </summary>
public sealed class KeyboardView : FrameworkElement
{
    private Rgb[] _frame = new Rgb[4];
    private int _brightness = 100;
    private readonly bool[] _selected = new bool[4];
    private int _hover = -1;
    private Typeface? _face;

    /// <summary>Raised with the zone (0-3) of the key clicked and whether Ctrl was held (add to the selection).</summary>
    public event Action<int, bool>? ZoneClicked;

    public Rgb[] Frame
    {
        get => _frame;
        set { if (value.Length == 4 && !value.SequenceEqual(_frame)) { _frame = value; InvalidateVisual(); } }
    }

    public int Brightness { get => _brightness; set { value = Math.Clamp(value, 0, 100); if (value != _brightness) { _brightness = value; InvalidateVisual(); } } }

    public bool IsZoneSelected(int zone) => _selected[zone];
    public void SetSelection(IEnumerable<int> zones) { Array.Clear(_selected); foreach (var z in zones) if (z is >= 0 and < 4) _selected[z] = true; InvalidateVisual(); }
    public IReadOnlyList<int> Selection => Enumerable.Range(0, 4).Where(z => _selected[z]).ToList();

    private double Scale(Size s) => Math.Min(s.Width / KeyboardLayout.Width, (s.Height - Strip) / KeyboardLayout.Height);
    private const double Strip = 22;   // the zone numbers under the keys

    protected override Size MeasureOverride(Size a)
    {
        double w = double.IsInfinity(a.Width) ? KeyboardLayout.Width : a.Width;
        return new Size(w, w * KeyboardLayout.Height / KeyboardLayout.Width + Strip);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = RenderSize;
        double k = Scale(size);
        if (k <= 0) return;
        double ox = (size.Width - KeyboardLayout.Width * k) / 2;
        var pit = Tok.B("pit"); var line = Tok.B("line"); var paper = Tok.B("paper"); var accent = Tok.B("accent");
        dc.DrawRectangle(Tok.B("panel"), null, new Rect(0, 0, size.Width, size.Height));
        _face ??= new Typeface(Tok.Font, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double level = _brightness / 100.0;

        foreach (var cap in KeyboardLayout.Caps)
        {
            var c = _frame[cap.Zone].Scale(level);
            // A key off the light still shows as a key: a dark cap, never a hole.
            var fill = new SolidColorBrush(Color.FromRgb((byte)(18 + c.R * 0.87), (byte)(17 + c.G * 0.87), (byte)(16 + c.B * 0.87)));
            var rect = new Rect(ox + cap.X * k, cap.Y * k, cap.W * k, cap.H * k);
            bool sel = _selected[cap.Zone];
            dc.DrawRoundedRectangle(fill, sel ? new Pen(accent, 1.5) : new Pen(line, 1), rect, 3, 3);
            if (cap.Label.Length == 0) continue;
            double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
            var ink = lum > 150 ? Tok.B("ink") : (lum > 40 ? paper : Tok.B("muted"));
            double fs = Math.Clamp(Math.Min(rect.Height * 0.42, (rect.Width - 6) / Math.Max(1, cap.Label.Length * 0.6)), 6, 14);
            var ft = new FormattedText(cap.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, fs, ink, dpi);
            dc.DrawText(ft, new Point(rect.X + (rect.Width - ft.Width) / 2, rect.Y + (rect.Height - ft.Height) / 2));
        }

        // Zone strip: where each zone starts and ends, numbered.
        double top = KeyboardLayout.Height * k + 6;
        for (int z = 0; z < 4; z++)
        {
            double x0 = z == 0 ? 0 : KeyboardLayout.ZoneStarts[z - 1], x1 = z == 3 ? KeyboardLayout.Width : KeyboardLayout.ZoneStarts[z];
            var c = _frame[z].Scale(level);
            var bar = new Rect(ox + x0 * k + 2, top, (x1 - x0) * k - 4, 6);
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B)), null, bar);
            var ft = new FormattedText($"ZONA {z + 1}", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, 11, _selected[z] ? accent : Tok.B("muted"), dpi);
            dc.DrawText(ft, new Point(bar.X + (bar.Width - ft.Width) / 2, top + 8));
        }
    }

    private int ZoneAtPoint(Point p)
    {
        double k = Scale(RenderSize), ox = (RenderSize.Width - KeyboardLayout.Width * k) / 2;
        foreach (var cap in KeyboardLayout.Caps)
            if (new Rect(ox + cap.X * k, cap.Y * k, cap.W * k, cap.H * k).Contains(p)) return cap.Zone;
        // The strip under the keys also picks a zone.
        if (p.Y >= KeyboardLayout.Height * k && p.Y <= RenderSize.Height) return KeyboardLayout.ZoneAt((p.X - ox) / k);
        return -1;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        int z = ZoneAtPoint(e.GetPosition(this));
        if (z >= 0) { ZoneClicked?.Invoke(z, Keyboard.Modifiers.HasFlag(ModifierKeys.Control)); e.Handled = true; }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int z = ZoneAtPoint(e.GetPosition(this));
        if (z != _hover) { _hover = z; Cursor = z >= 0 ? Cursors.Hand : Cursors.Arrow; }
    }
}

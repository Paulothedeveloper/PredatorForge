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

/// <summary>
/// Where every key sits, in layout units (a key pitch is 64.3), and which of the four lighting zones lies under it.
/// ABNT2 (Brazil, the default: it is the layout of the owner's keyboard) and ANSI differ in the keys around Enter and the left/right Shift.
/// The zone of a key is the zone its CENTRE falls in (x boundaries below, from RaptorSense for the PH16-71): NOT confirmed on the PHN16-72
/// (the firmware cannot say which keys a zone lights); check with  --kbzones FF0000,00FF00,0000FF,FFFFFF 100  and edit <see cref="ZoneStarts"/>.
/// </summary>
public sealed class KeyboardLayout
{
    public readonly record struct Cap(string Label, double X, double Y, double W, double H, int Zone);

    private const double Pitch = 64.3, KeyW = 52, SmallW = 46, FW = 45, RowH = 52, FRowH = 34;
    private const double Row1 = 48, Row2 = 114, Row3 = 180, Row4 = 246, Row5 = 312;
    private static readonly double[] NumpadX = { 967, 1025, 1082, 1139 };
    /// <summary>Left edge of zones 2, 3 and 4 (the main block is about 945 wide; the numpad and arrows are zone 4).</summary>
    public static readonly double[] ZoneStarts = { 315, 630, 950 };

    public string Name { get; }
    public IReadOnlyList<Cap> Caps { get; }
    public double Width { get; }
    public double Height { get; }

    public static readonly string[] Names = { "ABNT2", "ANSI" };
    private static readonly Dictionary<string, KeyboardLayout> Cache = new();
    public static KeyboardLayout Named(string? name)
    {
        name = string.Equals(name, "ANSI", StringComparison.OrdinalIgnoreCase) ? "ANSI" : "ABNT2";
        lock (Cache) return Cache.TryGetValue(name, out var l) ? l : Cache[name] = new KeyboardLayout(name);
    }

    public static int ZoneAt(double centerX) { int z = 0; while (z < ZoneStarts.Length && centerX >= ZoneStarts[z]) z++; return z; }

    private KeyboardLayout(string name)
    {
        Name = name;
        Caps = Build(name == "ABNT2");
        Width = Caps.Max(c => c.X + c.W);
        Height = Caps.Max(c => c.Y + c.H);
    }

    private static List<Cap> Build(bool abnt2)
    {
        var list = new List<Cap>();
        void Add(string label, double x, double y, double w, double h)
        {
            bool arrow = label is "▲" or "▼" or "◀" or "▶";
            list.Add(new Cap(label, x, y, w, h, arrow ? 3 : ZoneAt(x + w / 2)));
        }
        void Run(IEnumerable<string> labels, double startX, double y, double pitch = Pitch, double w = KeyW) { int i = 0; foreach (var l in labels) Add(l, startX + i++ * pitch, y, w, RowH); }

        string[] fRow = { "Esc", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "PrtSc", "Ins", "Del" };
        double[] fX = { 0, 69, 126, 183, 240, 309, 366, 423, 480, 549, 606, 663, 720, 789, 846, 903 };
        for (int i = 0; i < fRow.Length; i++) Add(fRow[i], fX[i], 0, i == 0 ? 47 : FW, FRowH);
        string[] media = { "Prev", "Play", "Next", "Pwr" };
        for (int i = 0; i < media.Length; i++) Add(media[i], NumpadX[i], 0, FW, FRowH);

        if (abnt2)
        {
            // Row 1: ' " 1 2 ... 0 - = Backspace
            Add("'\"", 0, Row1, 50, RowH); Run(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" }, 57, Row1); Add("Bksp", 828, Row1, 117, RowH);
            // Row 2: Tab Q..P  ´ `  [ {   and the top of the tall Enter
            Add("Tab", 0, Row2, 75, RowH); Run(new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "´", "[" }, 87, Row2); Add("", 859, Row2, 86, RowH + (Row3 - Row2 - RowH));
            // Row 3: Caps A..L Ç ~ ^  ] }   and the foot of Enter (the Enter is one L-shaped key: two caps, one label)
            Add("Caps", 0, Row3, 87, RowH); Run(new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L", "Ç", "~", "]" }, 97, Row3); Add("Enter", 869, Row3, 76, RowH);
            // Row 4: short Shift, the extra \ | key, Z..; and the extra / ? key, Shift. Keys are a little narrower to fit twelve between the Shifts.
            Add("Shift", 0, Row4, 66, RowH); Run(new[] { "\\", "Z", "X", "C", "V", "B", "N", "M", ",", ".", ";", "/" }, 74, Row4, 58.5, 48); Add("Shift", 773, Row4, 112, RowH);
        }
        else
        {
            Add("`", 0, Row1, 50, RowH); Run(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" }, 57, Row1); Add("Bksp", 828, Row1, 117, RowH);
            Add("Tab", 0, Row2, 75, RowH); Run(new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]" }, 87, Row2); Add("\\", 859, Row2, 86, RowH);
            Add("Caps", 0, Row3, 87, RowH); Run(new[] { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'" }, 97, Row3); Add("Enter", 805, Row3, 140, RowH);
            Add("Shift", 0, Row4, 117, RowH); Run(new[] { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/" }, 129, Row4); Add("Shift", 773, Row4, 112, RowH);
        }
        Add("▲", 897, Row4, 50, RowH);
        Run(new[] { "Ctrl", "Fn", "Win", "Alt" }, 0, Row5); Add("", 257, Row5, 312, RowH); Run(new[] { abnt2 ? "Alt Gr" : "Alt", "Menu" }, 580, Row5); Add("Ctrl", 709, Row5, 110, RowH);
        Add("◀", 832, Row5, 50, RowH); Add("▼", 897, Row5, 50, RowH); Add("▶", 961, Row5, 50, RowH);

        // Numpad. The decimal key prints "," on an ABNT2 keyboard (the number pad's extra key, "." , is not placed here: pending check on the real keys).
        string[][] numpad = { new[] { "", "Num", "/", "*" }, new[] { "7", "8", "9", "-" }, new[] { "4", "5", "6", "+" }, new[] { "1", "2", "3" } };
        double[] numpadY = { Row1, Row2, Row3, Row4 };
        for (int r = 0; r < numpad.Length; r++)
            for (int c = 0; c < numpad[r].Length; c++) Add(numpad[r][c], NumpadX[c], numpadY[r], SmallW, RowH);
        Add("Enter", NumpadX[3], Row4, SmallW, Row5 + RowH - Row4);
        Add("0", NumpadX[1], Row5, SmallW, RowH); Add(abnt2 ? "," : ".", NumpadX[2], Row5, SmallW, RowH);
        return list;
    }
}

/// <summary>
/// The keyboard drawn to scale, every key lit with its zone's colour. The engine sends a new frame (four zone colours) about ten times a
/// second; this control shows them at the display's rate: each new frame is reached by a linear colour blend over the frame interval
/// (so the colours glide instead of stepping), and a change of effect crossfades. Nothing is allocated per frame: the drawing is made
/// once (on a size or layout change) with one brush per key, and a frame only changes the brushes' colours; a colour that did not
/// change costs nothing. Rendering follows CompositionTarget.Rendering and only while the control is on screen.
/// With "reduce motion" on, frames are shown as they come.
/// </summary>
public sealed class KeyboardView : FrameworkElement
{
    private const double FrameMs = 100, CrossfadeMs = 320;

    private KeyboardLayout _layout = KeyboardLayout.Named(null);
    private readonly bool[] _selected = new bool[4];
    private int _brightness = 100;
    private Typeface? _face;

    // colour state, all per zone
    private readonly Rgb[] _target = new Rgb[4];
    private readonly float[] _from = new float[12], _shown = new float[12];   // r,g,b per zone, 0..255
    private double _blendStart = double.NegativeInfinity, _blendMs = FrameMs;
    private bool _crossfadeNext;
    private bool _haveFrame;

    // drawing state
    // One fill brush and one ink brush per ZONE (used in 4-zone mode) + per-cap brushes when PerKey mode is active.
    private readonly SolidColorBrush[] _zoneFill = new SolidColorBrush[4], _zoneInk = new SolidColorBrush[4], _barBrush = new SolidColorBrush[4];
    private SolidColorBrush[]? _capFill, _capInk;
    private int[]? _capCell, _lastCap;
    private readonly RaptorSense.Lighting.Frame _perKeyFrame = new();
    private bool _perKeyActive;
    private bool _drawn;
    private readonly int[] _lastZone = new int[4];   // last colour applied to each zone (packed), to skip identical writes
    private double _lastApplyMs;
    private bool _subscribed;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private TimeSpan _lastRenderingTime;

    /// <summary>Optional 60 fps per-key frame puller (when set, each key cap renders its own cell color and the bottom strip shows the 4-zone average).</summary>
    public Action<RaptorSense.Lighting.Frame>? PullPerKey;

    /// <summary>Raised with the zone (0-3) of the key clicked and whether Ctrl was held (add to the selection).</summary>
    public event Action<int, bool>? ZoneClicked;

    /// <summary>Frame-rate statistics of the render callback (for the proof tool): intervals in ms between colour updates.</summary>
    public readonly List<double> RenderIntervals = new();
    public bool RecordIntervals;
    /// <summary>The largest change of any colour channel between two consecutive rendered frames (smoothness check).</summary>
    public double MaxStep { get; private set; }

    public KeyboardView()
    {
        SnapsToDevicePixels = true;
        Loaded += (_, _) => Subscribe(true);
        Unloaded += (_, _) => Subscribe(false);
        IsVisibleChanged += (_, _) => Subscribe(IsVisible);
    }

    /// <summary>"ABNT2" (default) or "ANSI".</summary>
    public string LayoutName { get => _layout.Name; set { var l = KeyboardLayout.Named(value); if (l != _layout) { _layout = l; _drawn = false; InvalidateMeasure(); InvalidateVisual(); } } }

    public int Brightness { get => _brightness; set { value = Math.Clamp(value, 0, 100); if (value != _brightness) { _brightness = value; Array.Clear(_lastZone); Apply(); } } }

    /// <summary>The newest frame from the engine (four zone colours). Called about ten times a second.</summary>
    public Rgb[] Frame { get => (Rgb[])_target.Clone(); set => Feed(value); }

    /// <summary>Called on every rendered frame, while the control is on screen, to fill the four zone colours (no allocation). Replaces polling by a timer.</summary>
    public Action<Rgb[]>? Pull;
    private readonly Rgb[] _pullBuf = new Rgb[4];

    private void Feed(Rgb[] value)
    {
        if (value.Length != 4) return;
        if (!_haveFrame || !Motion)
        {
            for (int z = 0; z < 4; z++) { _target[z] = value[z]; Set(_from, z, value[z]); Set(_shown, z, value[z]); }
            _haveFrame = true; _blendStart = double.NegativeInfinity; Apply();
            return;
        }
        bool same = true;
        for (int z = 0; z < 4; z++) if (value[z] != _target[z]) { same = false; break; }
        if (same) return;
        Array.Copy(_shown, _from, 12);   // glide from what is on screen now, not from the previous target
        for (int z = 0; z < 4; z++) _target[z] = value[z];
        _blendStart = _clock.Elapsed.TotalMilliseconds;
        _blendMs = _crossfadeNext ? CrossfadeMs : FrameMs;
        _crossfadeNext = false;
    }

    /// <summary>The next frame is a different effect, not the next step of the same one: blend to it slowly.</summary>
    public void Crossfade() => _crossfadeNext = true;

    private static bool Motion => System.Windows.SystemParameters.ClientAreaAnimation;
    private static void Set(float[] a, int z, Rgb c) { a[z * 3] = c.R; a[z * 3 + 1] = c.G; a[z * 3 + 2] = c.B; }

    public bool IsZoneSelected(int zone) => _selected[zone];
    public void SetSelection(IEnumerable<int> zones) { Array.Clear(_selected); foreach (var z in zones) if (z is >= 0 and < 4) _selected[z] = true; _drawn = false; InvalidateVisual(); }
    public IReadOnlyList<int> Selection => Enumerable.Range(0, 4).Where(z => _selected[z]).ToList();

    private const double Strip = 22;   // the zone numbers under the keys
    private double Scale(Size s) => Math.Min(s.Width / _layout.Width, (s.Height - Strip) / _layout.Height);

    protected override Size MeasureOverride(Size a)
    {
        double w = double.IsInfinity(a.Width) ? _layout.Width : a.Width;
        return new Size(w, w * _layout.Height / _layout.Width + Strip);
    }

    // ---- rendering: one drawing, then only brush colours change ----

    private void Subscribe(bool on)
    {
        if (on == _subscribed) return;
        _subscribed = on;
        if (on) { _lastRenderingTime = TimeSpan.MinValue; System.Windows.Media.CompositionTarget.Rendering += OnFrame; }
        else System.Windows.Media.CompositionTarget.Rendering -= OnFrame;
    }

    private double _lastCallbackMs;

    private void OnFrame(object? sender, EventArgs e)
    {
        // WPF can raise Rendering twice for one frame: only the first counts.
        if (e is System.Windows.Media.RenderingEventArgs r)
        {
            if (r.RenderingTime == _lastRenderingTime) return;
            _lastRenderingTime = r.RenderingTime;
        }
        double now = _clock.Elapsed.TotalMilliseconds;
        if (RecordIntervals) { if (_lastCallbackMs > 0 && RenderIntervals.Count < 100000) RenderIntervals.Add(now - _lastCallbackMs); }
        _lastCallbackMs = now;

        if (PullPerKey != null)
        {
            if (!_perKeyActive) { _perKeyActive = true; _drawn = false; InvalidateVisual(); return; }
            if (now - _lastApplyMs >= 15.5)
            {
                _lastApplyMs = now;
                try { PullPerKey(_perKeyFrame); ApplyPerKey(); } catch { }
            }
            return;
        }
        if (_perKeyActive) { _perKeyActive = false; _drawn = false; InvalidateVisual(); }

        if (Pull != null) { try { Pull(_pullBuf); Feed(_pullBuf); } catch { } }
        if (!_haveFrame) return;
        double t = _blendMs <= 0 ? 1 : Math.Clamp((now - _blendStart) / _blendMs, 0, 1);
        if (double.IsNegativeInfinity(_blendStart)) t = 1;
        double e2 = t < 1 ? t * t * (3 - 2 * t) : 1;   // eases the ends of a crossfade; the 100 ms steps stay close to linear
        double ease = _blendMs > FrameMs ? e2 : t;
        double step = 0;
        for (int i = 0; i < 12; i++)
        {
            float target = i % 3 == 0 ? _target[i / 3].R : i % 3 == 1 ? _target[i / 3].G : _target[i / 3].B;
            float next = (float)(_from[i] + (target - _from[i]) * ease);
            step = Math.Max(step, Math.Abs(next - _shown[i]));
            _shown[i] = next;
        }
        MaxStep = Math.Max(MaxStep, step);
        // At most 60 visual updates a second: more would only cost (the engine's frames come at 10 a second).
        if ((step > 0.01 || t >= 1) && now - _lastApplyMs >= 15.5) { _lastApplyMs = now; Apply(); }
    }

    /// <summary>Writes the colours being shown into the four zone brushes (identical colours are skipped).</summary>
    private void Apply()
    {
        if (!_drawn) { InvalidateVisual(); return; }
        double level = _brightness / 100.0;
        for (int z = 0; z < 4; z++)
        {
            double r = _shown[z * 3] * level, g = _shown[z * 3 + 1] * level, b = _shown[z * 3 + 2] * level;
            int packed = ((int)r << 16) | ((int)g << 8) | (int)b | 0x1000000;
            if (_lastZone[z] == packed) continue;
            _lastZone[z] = packed;
            _zoneFill[z].Color = Color.FromRgb((byte)(18 + r * 0.87), (byte)(17 + g * 0.87), (byte)(16 + b * 0.87));
            double lum = 0.299 * r + 0.587 * g + 0.114 * b;
            _zoneInk[z].Color = lum > 150 ? InkDark : lum > 40 ? InkLight : InkMuted;
            _barBrush[z].Color = Color.FromRgb((byte)r, (byte)g, (byte)b);
        }
    }

    private void ApplyPerKey()
    {
        if (!_drawn || _capFill == null || _capInk == null || _capCell == null || _lastCap == null) { InvalidateVisual(); return; }
        double level = _brightness / 100.0;
        var cells = _perKeyFrame.Cells;
        for (int i = 0; i < _capFill.Length; i++)
        {
            int cell = _capCell[i];
            var c = cell >= 0 && cell < cells.Length ? cells[cell] : RaptorSense.Lighting.Rgb.Black;
            double r = c.R * level, g = c.G * level, b = c.B * level;
            int packed = ((int)r << 16) | ((int)g << 8) | (int)b | 0x1000000;
            if (_lastCap[i] == packed) continue;
            _lastCap[i] = packed;
            _capFill[i].Color = Color.FromRgb((byte)(18 + r * 0.87), (byte)(17 + g * 0.87), (byte)(16 + b * 0.87));
            double lum = 0.299 * r + 0.587 * g + 0.114 * b;
            _capInk[i].Color = lum > 150 ? InkDark : lum > 40 ? InkLight : InkMuted;
        }
        var avg = RaptorSense.Layout.FourZoneLayout.Average(cells);
        for (int z = 0; z < 4; z++)
        {
            double r = avg[z].R * level, g = avg[z].G * level, b = avg[z].B * level;
            _barBrush[z].Color = Color.FromRgb((byte)r, (byte)g, (byte)b);
        }
    }

    private static int NearestCell(double cx, double cy)
    {
        int best = 0;
        double bestDist = double.MaxValue;
        foreach (var k in RaptorSense.Layout.KeyMap.Keys)
        {
            if (RaptorSense.Layout.PhysicalLayout.For(k.Label) is not { } rect) continue;
            double dx = rect.CenterX - cx, dy = rect.CenterY - cy;
            double d = dx * dx + dy * dy;
            if (d < bestDist) { bestDist = d; best = k.Cell; }
        }
        return best;
    }

    private static Color InkDark = Colors.Black, InkLight = Colors.White, InkMuted = Colors.Gray;

    protected override void OnRender(DrawingContext dc)
    {
        var size = RenderSize;
        double k = Scale(size);
        if (k <= 0) return;
        InkDark = ((SolidColorBrush)Tok.B("ink")).Color; InkLight = ((SolidColorBrush)Tok.B("paper")).Color; InkMuted = ((SolidColorBrush)Tok.B("muted")).Color;
        double ox = (size.Width - _layout.Width * k) / 2;
        var line = Tok.B("line"); var accent = Tok.B("accent");
        dc.DrawRectangle(Tok.B("panel"), null, new Rect(0, 0, size.Width, size.Height));
        _face ??= new Typeface(Tok.Font, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        var caps = _layout.Caps;
        for (int z = 0; z < 4; z++) { _zoneFill[z] = new SolidColorBrush(Colors.Black); _zoneInk[z] = new SolidColorBrush(Colors.White); _barBrush[z] = new SolidColorBrush(Colors.Black); }
        bool perKey = PullPerKey != null;
        if (perKey)
        {
            _capFill = new SolidColorBrush[caps.Count];
            _capInk = new SolidColorBrush[caps.Count];
            _capCell = new int[caps.Count];
            _lastCap = new int[caps.Count];
            for (int i = 0; i < caps.Count; i++)
            {
                _capFill[i] = new SolidColorBrush(Color.FromRgb(18, 17, 16));
                _capInk[i] = new SolidColorBrush(InkMuted);
                _capCell[i] = NearestCell(caps[i].X + caps[i].W / 2, caps[i].Y + caps[i].H / 2);
            }
        }
        var linePen = new Pen(line, 1); var selPen = new Pen(accent, 1.5);
        for (int i = 0; i < caps.Count; i++)
        {
            var cap = caps[i];
            var rect = new Rect(ox + cap.X * k, cap.Y * k, cap.W * k, cap.H * k);
            var fillB = perKey ? _capFill![i] : _zoneFill[cap.Zone];
            var inkB = perKey ? _capInk![i] : _zoneInk[cap.Zone];
            dc.DrawRoundedRectangle(fillB, _selected[cap.Zone] ? selPen : linePen, rect, 3, 3);
            if (cap.Label.Length == 0) continue;
            double fs = Math.Clamp(Math.Min(rect.Height * 0.42, (rect.Width - 6) / Math.Max(1, cap.Label.Length * 0.6)), 6, 14);
            var ft = new FormattedText(cap.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, fs, inkB, dpi);
            dc.DrawText(ft, new Point(rect.X + (rect.Width - ft.Width) / 2, rect.Y + (rect.Height - ft.Height) / 2));
        }

        // Zone strip: where each zone starts and ends, numbered.
        double top = _layout.Height * k + 6;
        for (int z = 0; z < 4; z++)
        {
            double x0 = z == 0 ? 0 : KeyboardLayout.ZoneStarts[z - 1], x1 = z == 3 ? _layout.Width : KeyboardLayout.ZoneStarts[z];
            var bar = new Rect(ox + x0 * k + 2, top, (x1 - x0) * k - 4, 6);
            dc.DrawRectangle(_barBrush[z], null, bar);
            var ft = new FormattedText(Loc.T("kb.zone_n", (object)(z + 1)), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, _face, 11, _selected[z] ? accent : Tok.B("muted"), dpi);
            dc.DrawText(ft, new Point(bar.X + (bar.Width - ft.Width) / 2, top + 8));
        }
        _drawn = true;
        Array.Clear(_lastZone);
        if (perKey) ApplyPerKey(); else Apply();
    }

    private int ZoneAtPoint(Point p)
    {
        double k = Scale(RenderSize), ox = (RenderSize.Width - _layout.Width * k) / 2;
        foreach (var cap in _layout.Caps)
            if (new Rect(ox + cap.X * k, cap.Y * k, cap.W * k, cap.H * k).Contains(p)) return cap.Zone;
        if (p.Y >= _layout.Height * k && p.Y <= RenderSize.Height) return KeyboardLayout.ZoneAt((p.X - ox) / k);
        return -1;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        int z = ZoneAtPoint(e.GetPosition(this));
        if (z >= 0) { ZoneClicked?.Invoke(z, Keyboard.Modifiers.HasFlag(ModifierKeys.Control)); e.Handled = true; }
    }

    private int _hover = -1;
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int z = ZoneAtPoint(e.GetPosition(this));
        if (z != _hover) { _hover = z; Cursor = z >= 0 ? Cursors.Hand : Cursors.Arrow; }
    }
}

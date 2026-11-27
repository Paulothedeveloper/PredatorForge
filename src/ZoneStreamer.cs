using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace PredatorForge;

/// <summary>Everything the Lighting screen can choose. Plain data: saved in prefs.json and in presets.</summary>
public sealed class LightConfig
{
    /// <summary>"static" (a colour per zone), "builtin" (the keyboard's own effect) or "fx" (an effect this app plays).</summary>
    public string Kind { get; set; } = "static";
    /// <summary>builtin: Breath, Neon, Wave, Shifting, Zoom. fx: a ZoneFx id.</summary>
    public string Id { get; set; } = "";
    public string[] Zones { get; set; } = { "F2542D", "F2542D", "F2542D", "F2542D" };
    public string Color1 { get; set; } = "F2542D";
    public string Color2 { get; set; } = "ECE6DA";
    public bool AutoColor { get; set; }
    /// <summary>Software effects: clock multiplier, 0.25 to 3.</summary>
    public double FxSpeed { get; set; } = 1;
    /// <summary>Keyboard's own effects: 1 to 9, sent as is.</summary>
    public int KbSpeed { get; set; } = 5;
    /// <summary>1 = right to left, 2 = left to right (RaptorSense's FourZoneDirection).</summary>
    public int Direction { get; set; } = 1;
    public int Brightness { get; set; } = 100;
    /// <summary>A typing effect drawn on top of a software effect ("" = none).</summary>
    public string Overlay { get; set; } = "";

    public LightConfig Clone() => new()
    {
        Kind = Kind, Id = Id, Zones = (string[])Zones.Clone(), Color1 = Color1, Color2 = Color2, AutoColor = AutoColor,
        FxSpeed = FxSpeed, KbSpeed = KbSpeed, Direction = Direction, Brightness = Brightness, Overlay = Overlay,
    };

    public bool IsValid() => Zones is { Length: AcerWmi.KbZones } && Zones.All(KbZones.IsHex) && KbZones.IsHex(Color1) && KbZones.IsHex(Color2);
}

public sealed class LightPreset
{
    public string Name { get; set; } = "";
    public LightConfig Config { get; set; } = new();
}

/// <summary>
/// Plays a software effect: renders four zone colours ten times a second and hands them to a writer
/// (the keyboard) when they changed. The same frames feed the on-screen keyboard, so the preview is
/// what is being sent. With no writer it is preview only.
/// </summary>
public sealed class ZoneStreamer : IDisposable
{
    private const int IntervalMs = 100, KeepAliveMs = 2000, RetryAfterFailureMs = 3000, SmallestChange = 3;

    private readonly Func<Rgb[], bool>? _write;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private readonly object _gate = new();
    private readonly object _writeLock = new();   // held while a frame is on its way to the keyboard
    private readonly Rgb[] _latest = new Rgb[ZoneFx.Zones];
    private readonly List<int> _presses = new();
    private ZoneFx? _fx, _overlay;
    private FxSettings _settings = new();
    private LoopbackBands? _audio;
    private KeyZoneHook? _keys;

    public ZoneStreamer(Func<Rgb[], bool>? write)
    {
        _write = write;
        _loop = Task.Run(RunAsync);
    }

    /// <summary>Human-readable state for the screen ("" while idle).</summary>
    public string Status { get; private set; } = "";
    public long FramesSent { get; private set; }
    private Rgb[] _lastSent = new Rgb[ZoneFx.Zones];
    /// <summary>The colours of the frame most recently accepted by the keyboard (what the firmware should read back).</summary>
    public Rgb[] LastWritten() { lock (_gate) return (Rgb[])_lastSent.Clone(); }
    public long LastWriteMs { get; private set; }
    public bool Playing { get { lock (_gate) return _fx != null; } }

    /// <summary>
    /// False = preview only: frames are still rendered (the screen reads them) but none goes to the writer.
    /// Pausing (a hidden window) skips rendering altogether, so a preview costs nothing while nobody looks.
    /// </summary>
    public volatile bool WriteEnabled = true;
    public volatile bool Paused;
    private volatile bool _forceSend;
    /// <summary>The effect being played, or null.</summary>
    public ZoneFx? Current { get { lock (_gate) return _fx; } }

    /// <summary>The colours of the newest frame (what the keyboard shows while playing).</summary>
    public Rgb[] Latest() { lock (_gate) return (Rgb[])_latest.Clone(); }
    /// <summary>Same, into a buffer of four (no allocation): the screen asks for it on every rendered frame.</summary>
    public void CopyLatest(Rgb[] dest) { lock (_gate) Array.Copy(_latest, dest, Math.Min(dest.Length, _latest.Length)); }

    /// <summary>Test hook: runs between Play's two lock blocks, where a Stop used to slip in.</summary>
    internal Action? BetweenPlayBlocks { get; set; }
    private int _stopCount;   // bumped by every Stop, under _gate: a Play that started before it must not arm anything

    public void Play(ZoneFx fx, ZoneFx? overlay, FxSettings settings)
    {
        bool audio = fx.UsesAudio, keys = fx.UsesKeys || overlay != null;
        // Installing the hook asks the UI thread to run it. Never while holding _gate: the UI thread may be
        // waiting for _gate at that very moment (Stop on exit), and both would wait for ever. So the work is two
        // lock blocks, and anything that happened between them (a Stop, another Play taking or dropping the hook)
        // is detected in the second one: Stop wins, and a missing hook is made again.
        for (int attempt = 0; ; attempt++)
        {
            int stops; bool needHook;
            lock (_gate) { stops = _stopCount; needHook = keys && _keys == null; }
            KeyZoneHook? hook = needHook ? KeyZoneHook.TryStart(zone => { lock (_presses) _presses.Add(zone); }) : null;
            BetweenPlayBlocks?.Invoke();
            bool retry = false;
            lock (_gate)
            {
                if (stops != _stopCount) { /* Stop ran in between: this Play is dropped */ }
                else if (keys && _keys == null && hook == null && needHook == false && attempt < 3) retry = true;   // another Play dropped the hook we counted on
                else
                {
                    _fx = fx; _overlay = overlay; _settings = settings;
                    _forceSend = true;
                    if (audio && _audio == null) _audio = LoopbackBands.TryStart();
                    if (!audio) { _audio?.Dispose(); _audio = null; }
                    if (keys && _keys == null) { _keys = hook; hook = null; }
                    if (!keys) { _keys?.Dispose(); _keys = null; }
                    Status = audio && _audio == null ? Loc.T("stream.sem_captura_de_som_o") : "";
                }
            }
            hook?.Dispose();   // another Play got there first, the effect no longer needs it, or it was stopped
            if (!retry) return;
        }
    }

    /// <summary>
    /// Stops the effect. When it returns no frame is on its way to the keyboard and none will start: the colours
    /// that are written next (a fixed colour, a keyboard effect) are not overwritten by a late frame.
    /// Waits at most 2 s for a frame stuck in the firmware.
    /// </summary>
    public void Stop()
    {
        lock (_gate)
        {
            _stopCount++;
            _fx = null; _overlay = null;
            _audio?.Dispose(); _audio = null;
            _keys?.Dispose(); _keys = null;
            Status = "";
        }
        if (Monitor.TryEnter(_writeLock, 2000)) Monitor.Exit(_writeLock);
    }

    /// <summary>For tests and the proof tool: a key press in a zone, as if typed.</summary>
    public void InjectPress(int zone) { lock (_presses) _presses.Add(Math.Clamp(zone, 0, ZoneFx.Zones - 1)); }

    private async Task RunAsync()
    {
        var clock = Stopwatch.StartNew();
        double last = 0, time = 0;
        Rgb[]? sent = null;
        long sentAt = 0, retryAt = 0;
        var frame = new Rgb[ZoneFx.Zones];
        var over = new Rgb[ZoneFx.Zones];
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(IntervalMs));
            while (await timer.WaitForNextTickAsync(_stop.Token))
            {
                ZoneFx? fx, overlay; FxSettings settings; LoopbackBands? audio;
                lock (_gate) { fx = _fx; overlay = _overlay; settings = _settings; audio = _audio; }
                double now = clock.Elapsed.TotalSeconds, dt = now - last;
                last = now;
                if (fx == null) { sent = null; continue; }
                if (Paused) { sent = null; continue; }   // nobody is looking and nothing is being written: no work (the clock keeps its place)
                time += dt * Math.Clamp(settings.Speed, 0.25, 3);

                int[] presses;
                lock (_presses) { presses = _presses.ToArray(); _presses.Clear(); }
                float[]? bands = audio?.GetBands(ZoneFx.Zones);
                var ctx = new FxContext(time, now, dt, settings, bands, audio?.Bass ?? 0, presses);
                Array.Fill(frame, Rgb.Black);
                fx.Render(frame, ctx);
                if (overlay != null)
                {
                    Array.Fill(over, Rgb.Black);
                    overlay.Render(over, ctx);
                    for (int z = 0; z < frame.Length; z++) frame[z] = Rgb.Max(frame[z], over[z]);
                }
                lock (_gate) Array.Copy(frame, _latest, frame.Length);

                if (_write == null || !WriteEnabled) { sent = null; continue; }
                long ms = clock.ElapsedMilliseconds;
                if (ms < retryAt) continue;
                bool force = _forceSend;
                if (force) _forceSend = false;
                if (!force && sent != null && Close(frame, sent) && ms - sentAt < KeepAliveMs) continue;
                var watch = Stopwatch.StartNew();
                bool ok;
                lock (_writeLock)
                {
                    lock (_gate) { if (_fx != fx) continue; }   // stopped or replaced while this frame was being drawn
                    try { ok = _write((Rgb[])frame.Clone()); } catch { ok = false; }
                    if (ok) lock (_gate) Array.Copy(frame, _lastSent, frame.Length);   // inside the write lock: Stop() returning means this is final
                }
                if (ok)
                {
                    sent = (Rgb[])frame.Clone(); sentAt = ms; FramesSent++; LastWriteMs = watch.ElapsedMilliseconds;
                    if (!(fx.UsesAudio && audio == null)) Status = Loc.T("stream.tocando_nas_4_zonas_ms", (object)(LastWriteMs));
                }
                else
                {
                    sent = null; retryAt = ms + RetryAfterFailureMs;
                    Status = Loc.T("stream.o_teclado_recusou_a_atualizacao");
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private static bool Close(Rgb[] a, Rgb[] b)
    {
        for (int i = 0; i < a.Length; i++)
            if (Math.Abs(a[i].R - b[i].R) >= SmallestChange || Math.Abs(a[i].G - b[i].G) >= SmallestChange || Math.Abs(a[i].B - b[i].B) >= SmallestChange) return false;
        return true;
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _loop.Wait(TimeSpan.FromSeconds(2)); } catch (AggregateException) { }
        Stop();
        _stop.Dispose();
    }
}

/// <summary>
/// What is playing on the default speakers, as a few log-spaced bands 0..1 (WASAPI loopback: nothing
/// is recorded or stored, only the level of each band is kept). After RaptorSense's SpectrumAnalyzer.
/// </summary>
public sealed class LoopbackBands : IDisposable
{
    private const int FftSize = 2048;
    private const double MinHz = 40, MaxHz = 12000, BassMaxHz = 150;
    private readonly WasapiLoopbackCapture _capture;
    private readonly float[] _ring = new float[FftSize];
    private readonly double[] _window = new double[FftSize];
    private int _pos;
    private double _peak = 1e-3;
    private float[] _smoothed = Array.Empty<float>();

    public double Bass { get; private set; }

    private LoopbackBands(WasapiLoopbackCapture capture)
    {
        _capture = capture;
        for (int i = 0; i < FftSize; i++) _window[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (FftSize - 1));
        int channels = Math.Max(1, capture.WaveFormat.Channels);
        capture.DataAvailable += (_, e) =>
        {
            // Loopback delivers 32-bit float; keep the first channel only.
            lock (_ring)
                for (int i = 0; i + 4 <= e.BytesRecorded; i += 4 * channels)
                {
                    _ring[_pos] = BitConverter.ToSingle(e.Buffer, i);
                    _pos = (_pos + 1) % FftSize;
                }
        };
        capture.StartRecording();
    }

    /// <summary>The capture is read as 32-bit float samples; anything else would decode as noise.</summary>
    private static readonly Guid IeeeFloatSubFormat = new("00000003-0000-0010-8000-00aa00389b71");
    public static bool IsFloat(WaveFormat f) =>
        f.Encoding == WaveFormatEncoding.IeeeFloat
        || (f is WaveFormatExtensible e && e.SubFormat == IeeeFloatSubFormat && f.BitsPerSample == 32);

    public static LoopbackBands? TryStart()
    {
        try
        {
            var c = new WasapiLoopbackCapture();
            if (!IsFloat(c.WaveFormat)) { c.Dispose(); return null; }
            return new LoopbackBands(c);
        }
        catch { return null; }
    }

    public float[] GetBands(int count)
    {
        if (_smoothed.Length != count) _smoothed = new float[count];
        var fft = new Complex[FftSize];
        lock (_ring) for (int i = 0; i < FftSize; i++) fft[i] = new Complex(_ring[(_pos + i) % FftSize] * _window[i], 0);
        Fft(fft);
        double binHz = (double)_capture.WaveFormat.SampleRate / FftSize;
        var raw = new double[count];
        double rawBass = 0;
        for (int bin = Math.Max(1, (int)(MinHz / binHz)); bin <= Math.Max(1, (int)(BassMaxHz / binHz)); bin++) rawBass = Math.Max(rawBass, fft[bin].Magnitude);
        for (int band = 0; band < count; band++)
        {
            int first = Math.Max(1, (int)(MinHz * Math.Pow(MaxHz / MinHz, band / (double)count) / binHz));
            int lastBin = Math.Max(first, Math.Min(FftSize / 2 - 1, (int)(MinHz * Math.Pow(MaxHz / MinHz, (band + 1) / (double)count) / binHz)));
            double max = 0;
            for (int bin = first; bin <= lastBin; bin++) max = Math.Max(max, fft[bin].Magnitude);
            raw[band] = max * (1 + 1.5 * band / count);   // less energy up high: tilt so treble shows
        }
        _peak = Math.Max(Math.Max(_peak * 0.997, raw.Max()), 1e-3);   // slow automatic gain
        for (int i = 0; i < count; i++)
        {
            float level = (float)Math.Clamp(raw[i] / _peak, 0, 1);
            _smoothed[i] = level > _smoothed[i] ? level : _smoothed[i] * 0.8f + level * 0.2f;
        }
        Bass = Math.Clamp(rawBass / _peak, 0, 1);
        return (float[])_smoothed.Clone();
    }

    private static void Fft(Complex[] a)
    {
        int n = a.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (a[i], a[j]) = (a[j], a[i]);
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            var wLen = Complex.FromPolarCoordinates(1, -2 * Math.PI / len);
            for (int i = 0; i < n; i += len)
            {
                var w = Complex.One;
                for (int k = 0; k < len / 2; k++)
                {
                    var u = a[i + k]; var v = a[i + k + len / 2] * w;
                    a[i + k] = u + v; a[i + k + len / 2] = u - v;
                    w *= wLen;
                }
            }
        }
    }

    public void Dispose()
    {
        try { _capture.StopRecording(); } catch { }
        _capture.Dispose();
    }
}

/// <summary>
/// Tells which keyboard zone each key press falls in, for the typing effects. A low-level keyboard
/// hook that reads only the scan code to pick a zone: no key, text or timing is stored or sent anywhere.
/// It exists only while a typing effect is playing. Must be created on a thread with a message loop.
/// </summary>
public sealed class KeyZoneHook : IDisposable
{
    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);

    // Scan codes of each row of the main block, left to right. ponytail: zone = which third of the row
    // the key sits in; the number pad and the navigation keys count as the fourth zone. Good enough for
    // "the zone you type in lights up"; a per-model key map would be exact.
    private static readonly int[][] Rows =
    {
        new[] { 0x01, 0x3B, 0x3C, 0x3D, 0x3E, 0x3F, 0x40, 0x41, 0x42, 0x43, 0x44, 0x57, 0x58 },
        new[] { 0x29, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E },
        new[] { 0x0F, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x1C },
        new[] { 0x3A, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2B },
        new[] { 0x2A, 0x56, 0x2C, 0x2D, 0x2E, 0x2F, 0x30, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36 },
        new[] { 0x1D, 0x5B, 0x38, 0x39, 0x39, 0x39, 0x39, 0x39, 0x5D },
    };

    public static int ZoneOf(int scanCode, bool extended)
    {
        if (extended && scanCode is 0x47 or 0x48 or 0x49 or 0x4B or 0x4D or 0x4F or 0x50 or 0x51 or 0x52 or 0x53) return 3;
        if (!extended && scanCode is >= 0x45 and <= 0x53 or 0x37) return 3;   // number pad
        foreach (var row in Rows)
        {
            int first = Array.IndexOf(row, scanCode);
            if (first < 0) continue;
            int lastIndex = Array.LastIndexOf(row, scanCode);
            double u = (first + lastIndex) / 2.0 / (row.Length - 1);
            return Math.Min(2, (int)(u * 3));
        }
        return 1;
    }

    private readonly HookProc _proc;   // kept alive: the hook holds only a native pointer
    private readonly IntPtr _hook;

    private KeyZoneHook(Action<int> pressed)
    {
        _proc = (code, wParam, lParam) =>
        {
            if (code >= 0 && ((int)wParam == 0x0100 || (int)wParam == 0x0104))   // key down
            {
                int scan = Marshal.ReadInt32(lParam, 4), flags = Marshal.ReadInt32(lParam, 8);
                try { pressed(ZoneOf(scan, (flags & 1) != 0)); } catch { }
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        };
        _hook = SetWindowsHookEx(13, _proc, GetModuleHandle(null), 0);
    }

    public static KeyZoneHook? TryStart(Action<int> pressed)
    {
        KeyZoneHook? hook = null;
        // The hook needs a message loop: install it on the UI thread.
        var app = System.Windows.Application.Current;
        if (app == null) return null;
        app.Dispatcher.Invoke(() => { var h = new KeyZoneHook(pressed); if (h._hook != IntPtr.Zero) hook = h; });
        return hook;
    }

    public void Dispose()
    {
        if (_hook == IntPtr.Zero) return;
        var app = System.Windows.Application.Current;
        if (app != null && !app.Dispatcher.CheckAccess()) app.Dispatcher.BeginInvoke(() => UnhookWindowsHookEx(_hook));
        else UnhookWindowsHookEx(_hook);
    }
}

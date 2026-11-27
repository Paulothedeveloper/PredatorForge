// Effects for a four-zone keyboard, played by the app a few times a second.
// The sixteen effects below (ids "nitro-*") are ported from RaptorSense's NitroEffects.cs and
// EffectMath.cs (c) aaronparayil, GPL-3.0-or-later; see THIRD_PARTY_NOTICES.md. "Sequence" is ours.

namespace PredatorForge;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static readonly Rgb Black = new(0, 0, 0), White = new(255, 255, 255);

    public static Rgb Parse(string hex) =>
        new(Convert.ToByte(hex[..2], 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));

    public string Hex => $"{R:X2}{G:X2}{B:X2}";

    public Rgb Scale(double k)
    {
        k = Math.Clamp(k, 0, 1);
        return new((byte)Math.Round(R * k), (byte)Math.Round(G * k), (byte)Math.Round(B * k));
    }

    public static Rgb Lerp(Rgb a, Rgb b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return new((byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static Rgb Max(Rgb a, Rgb b) => new(Math.Max(a.R, b.R), Math.Max(a.G, b.G), Math.Max(a.B, b.B));

    /// <summary>Full-saturation colour for a hue in degrees (any value, wraps).</summary>
    public static Rgb FromHsv(double hue)
    {
        hue %= 360; if (hue < 0) hue += 360;
        double x = 1 - Math.Abs(hue / 60 % 2 - 1);
        var (r, g, b) = ((int)(hue / 60)) switch
        {
            0 => (1.0, x, 0.0), 1 => (x, 1.0, 0.0), 2 => (0.0, 1.0, x), 3 => (0.0, x, 1.0), 4 => (x, 0.0, 1.0), _ => (1.0, 0.0, x),
        };
        return new((byte)Math.Round(r * 255), (byte)Math.Round(g * 255), (byte)Math.Round(b * 255));
    }
}

/// <summary>What the user chose for an effect. Speed multiplies the effect's own clock (1 = normal).</summary>
public sealed class FxSettings
{
    public Rgb Color = new(0xF2, 0x54, 0x2D), Color2 = new(0xEC, 0xE6, 0xDA);
    public double Speed = 1;
    public bool AutoColor;
    /// <summary>1 = right to left, 2 = left to right (only the previews of the keyboard's own effects read it).</summary>
    public int Direction = 1;
}

/// <summary>One frame's inputs. Presses = zones typed in since the previous frame. Bands/Bass are null/0 with no audio.</summary>
public readonly record struct FxContext(double Time, double RealTime, double DeltaTime, FxSettings Settings, float[]? Bands, double Bass, IReadOnlyList<int> Presses)
{
    public Rgb Primary(double u) => Settings.AutoColor ? Rgb.FromHsv(u * 300 + Time * 60) : Settings.Color;
    public Rgb Accent(double hue) => Settings.AutoColor ? Rgb.FromHsv(hue) : Settings.Color2;
}

public abstract class ZoneFx
{
    public const int Zones = AcerWmi.KbZones;
    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract string Group { get; }
    /// <summary>Which of colour 1 / colour 2 the effect reads (for the UI to show only what matters).</summary>
    public virtual int ColorsUsed => 1;
    public virtual bool UsesAudio => false;
    public virtual bool UsesKeys => false;
    public virtual bool WorksAsOverlay => false;
    public abstract void Render(Rgb[] zones, in FxContext ctx);

    protected static double U(int zone) => (zone + 0.5) / Zones;
    protected static double Smooth(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    protected static double Noise(double x, double y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        double sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
        double a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
        return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
    }

    private static double Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (double)uint.MaxValue;
        }
    }

    protected static Rgb Fire(double heat)
    {
        heat = Math.Clamp(heat, 0, 1);
        if (heat < 0.35) return Rgb.Lerp(Rgb.Black, new Rgb(200, 10, 0), heat / 0.35);
        if (heat < 0.65) return Rgb.Lerp(new Rgb(200, 10, 0), new Rgb(255, 110, 0), (heat - 0.35) / 0.3);
        if (heat < 0.9) return Rgb.Lerp(new Rgb(255, 110, 0), new Rgb(255, 220, 40), (heat - 0.65) / 0.25);
        return Rgb.Lerp(new Rgb(255, 220, 40), Rgb.White, (heat - 0.9) / 0.1);
    }

    public const string Animated = "Animados", Nature = "Natureza", Music = "Música", Typing = "Digitação", Own = "Seus";
    /// <summary>The text shown for a group id (the ids stay Portuguese: they are identities, not text).</summary>
    public static string GroupLabel(string id) => Loc.T("group." + id);

    /// <summary>Every software effect, in gallery order. New instances each call: effects keep state.</summary>
    public static List<ZoneFx> CreateAll() => new()
    {
        new DriftFx(), new SweepFx(), new ScannerFx(), new FillFx(), new LavaFx(), new PartyFx(), new SirenFx(),
        new OceanFx(), new EmbersFx(), new DayNightFx(),
        new MusicZonesFx(), new BeatFx(),
        new TypeFlashFx(), new TypeRippleFx(), new TypeHeatFx(), new TypeSpeedFx(),
    };

    public static ZoneFx? Create(string id) => CreateAll().FirstOrDefault(f => f.Id == id);
}

// ---- Animados ----

public sealed class DriftFx : ZoneFx
{
    public override string Id => "nitro-drift"; public override string Name => Loc.T("fx.deriva_de_cores"); public override string Group => Animated;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c) { for (int i = 0; i < Zones; i++) z[i] = Rgb.FromHsv(c.Time * 24 - i * 35); }
}

public sealed class SweepFx : ZoneFx
{
    public override string Id => "nitro-sweep"; public override string Name => Loc.T("fx.varredura_de_duas_cores"); public override string Group => Animated;
    public override int ColorsUsed => 2;
    public override void Render(Rgb[] z, in FxContext c)
    {
        double edge = (Math.Sin(c.Time * 0.9) + 1) / 2 * (Zones + 1) - 0.5;
        for (int i = 0; i < Zones; i++) z[i] = Rgb.Lerp(c.Settings.Color2, c.Primary(U(i)), Smooth(edge - i));
    }
}

public sealed class ScannerFx : ZoneFx
{
    public override string Id => "nitro-scanner"; public override string Name => "Scanner"; public override string Group => Animated;
    public override void Render(Rgb[] z, in FxContext c)
    {
        double phase = c.Time / 2.4 % 1;
        double pos = (phase < 0.5 ? phase * 2 : 2 - phase * 2) * (Zones - 1);
        bool right = phase < 0.5;
        for (int i = 0; i < Zones; i++)
        {
            double behind = right ? pos - i : i - pos;
            double level = behind >= 0 ? Math.Exp(-behind * 1.6) : Math.Max(0, 1 + behind * 2.5);
            z[i] = c.Primary(U(i)).Scale(Math.Max(0.04, level));
        }
    }
}

public sealed class FillFx : ZoneFx
{
    public override string Id => "nitro-fill"; public override string Name => Loc.T("fx.encher_e_esvaziar"); public override string Group => Animated;
    public override int ColorsUsed => 2;
    public override void Render(Rgb[] z, in FxContext c)
    {
        double step = c.Time * 1.6;
        int cycle = (int)Math.Floor(step / (2 * Zones));
        double phase = step - cycle * 2 * Zones;
        var color = cycle % 2 == 0 ? c.Settings.Color : c.Settings.Color2;
        for (int i = 0; i < Zones; i++)
        {
            double level = phase < Zones ? Smooth(phase - i) : 1 - Smooth(phase - Zones - i);
            z[i] = (c.Settings.AutoColor ? Rgb.FromHsv(cycle * 70 + i * 20) : color).Scale(level);
        }
    }
}

public sealed class LavaFx : ZoneFx
{
    public override string Id => "nitro-lava"; public override string Name => Loc.T("fx.lampada_de_lava"); public override string Group => Animated;
    public override int ColorsUsed => 2;
    public override void Render(Rgb[] z, in FxContext c)
    {
        for (int i = 0; i < Zones; i++)
        {
            double mix = Smooth((Noise(i * 0.6 + 4, c.Time * 0.22) - 0.2) / 0.6);
            double glow = 0.55 + 0.45 * Noise(i * 0.8 + 30, c.Time * 0.3);
            z[i] = Rgb.Lerp(c.Primary(U(i)), c.Settings.Color2, mix).Scale(glow);
        }
    }
}

public sealed class PartyFx : ZoneFx
{
    private readonly Rgb[] _colors = new Rgb[Zones];
    private readonly double[] _litAt = new double[Zones];
    private readonly Random _random = new();
    private long _lastStep = -1;
    private double _lastTime;
    public override string Id => "nitro-party"; public override string Name => "Festa"; public override string Group => Animated;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        if (c.Time < _lastTime) { _lastStep = -1; Array.Clear(_litAt); }
        _lastTime = c.Time;
        long step = (long)Math.Floor(c.Time / 0.45);
        if (step != _lastStep)
        {
            _lastStep = step;
            int zone = _random.Next(Zones);
            _colors[zone] = Rgb.FromHsv(_random.NextDouble() * 360);
            _litAt[zone] = c.Time;
        }
        for (int i = 0; i < Zones; i++) z[i] = _colors[i].Scale(0.18 + 0.82 * Math.Exp(-(c.Time - _litAt[i]) * 2.2));
    }
}

public sealed class SirenFx : ZoneFx
{
    public override string Id => "nitro-siren"; public override string Name => "Sirene"; public override string Group => Animated;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        double phase = c.Time % 1;
        static double Flashes(double p) => p < 0.5 && (p % 0.25) < 0.14 ? 1 : 0.06;
        double left = Flashes(phase), right = Flashes((phase + 0.5) % 1);
        z[0] = z[1] = new Rgb(255, 0, 0).Scale(left);
        z[2] = z[3] = new Rgb(0, 40, 255).Scale(right);
    }
}

// ---- Natureza ----

public sealed class OceanFx : ZoneFx
{
    private static readonly Rgb Deep = new(0, 20, 110), Teal = new(0, 170, 190), Foam = new(190, 255, 255);
    public override string Id => "nitro-ocean"; public override string Name => "Mar"; public override string Group => Nature;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        for (int i = 0; i < Zones; i++)
        {
            double swell = Noise(i * 0.55, c.Time * 0.35);
            double crest = Math.Max(0, Noise(i * 0.9 + 20, c.Time * 0.7) - 0.72) / 0.28;
            z[i] = Rgb.Lerp(Rgb.Lerp(Deep, Teal, swell), Foam, crest * 0.7);
        }
    }
}

public sealed class EmbersFx : ZoneFx
{
    public override string Id => "nitro-embers"; public override string Name => "Brasas"; public override string Group => Nature;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        for (int i = 0; i < Zones; i++)
            z[i] = Fire(0.42 + 0.38 * Noise(i * 1.3, c.Time * 1.1) + 0.18 * Noise(i * 2.7 + 9, c.Time * 4.5));
    }
}

public sealed class DayNightFx : ZoneFx
{
    private static readonly (double At, Rgb Color)[] Sky =
    {
        (0.00, new Rgb(8, 8, 50)), (0.20, new Rgb(40, 10, 90)), (0.30, new Rgb(255, 80, 20)), (0.40, new Rgb(255, 190, 90)),
        (0.55, new Rgb(120, 200, 255)), (0.70, new Rgb(255, 150, 60)), (0.80, new Rgb(200, 30, 110)), (0.90, new Rgb(30, 10, 80)),
        (1.00, new Rgb(8, 8, 50)),
    };
    public override string Id => "nitro-day"; public override string Name => Loc.T("fx.dia_e_noite"); public override string Group => Nature;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        for (int i = 0; i < Zones; i++)
        {
            double t = (c.Time / 60 - i * 0.03) % 1;
            if (t < 0) t += 1;
            z[i] = SkyAt(t);
        }
    }

    private static Rgb SkyAt(double t)
    {
        for (int i = 1; i < Sky.Length; i++)
        {
            if (t > Sky[i].At) continue;
            var (fromAt, from) = Sky[i - 1];
            return Rgb.Lerp(from, Sky[i].Color, (t - fromAt) / (Sky[i].At - fromAt));
        }
        return Sky[^1].Color;
    }
}

// ---- Música ----

public sealed class MusicZonesFx : ZoneFx
{
    private readonly double[] _shown = new double[Zones];
    public override string Id => "nitro-music-zones"; public override string Name => Loc.T("fx.zonas_da_musica"); public override string Group => Music;
    public override int ColorsUsed => 2; public override bool UsesAudio => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        if (c.Bands == null) return;
        double fall = Math.Clamp(c.DeltaTime * 3, 0, 1);
        for (int i = 0; i < Zones; i++)
        {
            double level = Math.Clamp(c.Bands[i], 0, 1);
            _shown[i] = level >= _shown[i] ? level : _shown[i] + (level - _shown[i]) * fall;
            z[i] = Rgb.Lerp(c.Primary(U(i)), c.Settings.Color2, _shown[i]).Scale(0.08 + 0.92 * _shown[i]);
        }
    }
}

public sealed class BeatFx : ZoneFx
{
    private double _hue, _flash, _average, _sinceBeat = 0.2;
    private bool _armed = true;
    public override string Id => "nitro-beat"; public override string Name => Loc.T("fx.cor_na_batida"); public override string Group => Music;
    public override int ColorsUsed => 2; public override bool UsesAudio => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        if (c.Bands == null) return;
        if (Beat(c.Bass, c.DeltaTime)) { _hue = (_hue + 67) % 360; _flash = 1; }
        _flash = Math.Max(0, _flash - c.DeltaTime * 2.5);
        double level = 0.15 + 0.85 * _flash;
        for (int i = 0; i < Zones; i++)
            z[i] = (c.Settings.AutoColor ? Rgb.FromHsv(_hue + i * 12) : Rgb.Lerp(c.Settings.Color, c.Settings.Color2, _hue / 360)).Scale(level);
    }

    // RaptorSense's BeatDetector: a beat is a level clearly above its one-second average.
    private bool Beat(double level, double dt)
    {
        if (!double.IsFinite(level) || dt < 0) return false;
        _sinceBeat += dt;
        bool beat = _armed && _sinceBeat >= 0.2 && level >= 0.2 && level > _average + 0.1;
        if (beat) { _sinceBeat = 0; _armed = false; }
        else if (level < _average + 0.03) _armed = true;
        _average += (level - _average) * Math.Clamp(dt, 0, 1);
        return beat;
    }
}

// ---- Digitação ----

public sealed class TypeFlashFx : ZoneFx
{
    private readonly double[] _level = new double[Zones], _hues = new double[Zones];
    private readonly Random _random = new();
    public override string Id => "nitro-type-flash"; public override string Name => Loc.T("fx.clarao_na_zona"); public override string Group => Typing;
    public override int ColorsUsed => 2; public override bool UsesKeys => true; public override bool WorksAsOverlay => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        foreach (int zone in c.Presses) { _level[zone] = 1; _hues[zone] = _random.NextDouble() * 360; }
        double fade = c.DeltaTime / 0.6;
        for (int i = 0; i < Zones; i++)
        {
            _level[i] = Math.Max(0, _level[i] - fade);
            z[i] = c.Accent(_hues[i]).Scale(_level[i]);
        }
    }
}

public sealed class TypeRippleFx : ZoneFx
{
    private readonly List<(int Zone, double Start, double Hue)> _active = new();
    private readonly Random _random = new();
    public override string Id => "nitro-type-ripple"; public override string Name => Loc.T("fx.onda_da_tecla"); public override string Group => Typing;
    public override int ColorsUsed => 2; public override bool UsesKeys => true; public override bool WorksAsOverlay => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        foreach (int zone in c.Presses) _active.Add((zone, c.RealTime, _random.NextDouble() * 360));
        double now = c.RealTime;
        _active.RemoveAll(a => now - a.Start > 1.0 || now < a.Start);
        if (_active.Count > 16) _active.RemoveRange(0, _active.Count - 16);
        foreach (var (origin, start, hue) in _active)
        {
            double age = now - start;
            var color = c.Accent(hue);
            for (int i = 0; i < Zones; i++)
            {
                double d = (age - Math.Abs(i - origin) * 0.12) / 0.18;
                double level = Math.Exp(-d * d) * (1 - age);
                if (level > 0) z[i] = Rgb.Max(z[i], color.Scale(Math.Min(1, level)));
            }
        }
    }
}

public sealed class TypeHeatFx : ZoneFx
{
    private readonly double[] _heat = new double[Zones];
    public override string Id => "nitro-type-heat"; public override string Name => Loc.T("fx.calor_da_zona"); public override string Group => Typing;
    public override int ColorsUsed => 0; public override bool UsesKeys => true; public override bool WorksAsOverlay => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        foreach (int zone in c.Presses) _heat[zone] = Math.Min(1, _heat[zone] + 0.07);
        double cooling = Math.Clamp(c.DeltaTime, 0, 0.1) * 0.12;
        for (int i = 0; i < Zones; i++)
        {
            _heat[i] = Math.Max(0, _heat[i] - cooling);
            if (_heat[i] <= 0) continue;
            z[i] = c.Settings.AutoColor ? Rgb.FromHsv(240 - 240 * _heat[i]).Scale(Math.Min(1, _heat[i] * 2)) : Fire(_heat[i]);
        }
    }
}

public sealed class TypeSpeedFx : ZoneFx
{
    private readonly Queue<double> _presses = new();
    private double _shown;
    public override string Id => "nitro-type-speed"; public override string Name => Loc.T("fx.velocidade_da_digitacao"); public override string Group => Typing;
    public override int ColorsUsed => 2; public override bool UsesKeys => true;
    public override void Render(Rgb[] z, in FxContext c)
    {
        double now = c.RealTime;
        foreach (int _ in c.Presses) _presses.Enqueue(now);
        while (_presses.Count > 0 && (now - _presses.Peek() > 2.5 || now < _presses.Peek())) _presses.Dequeue();
        double target = Math.Min(1, _presses.Count / 2.5 / 8);
        _shown += (target - _shown) * Math.Clamp(c.DeltaTime * 3, 0, 1);
        var color = c.Settings.AutoColor ? Rgb.FromHsv(200 - 200 * _shown) : Rgb.Lerp(c.Settings.Color, c.Settings.Color2, _shown);
        for (int i = 0; i < Zones; i++) z[i] = color.Scale(0.3 + 0.7 * _shown);
    }
}

// ---- Seus ----

/// <summary>The user's own animation: the saved fixed-colour presets, one after another, cross-fading.</summary>
public sealed class SequenceFx : ZoneFx
{
    public const string FxId = "sequence";
    private readonly List<Rgb[]> _frames;
    public SequenceFx(IEnumerable<string[]> frames) =>
        _frames = frames.Where(f => f.Length == Zones && f.All(KbZones.IsHex)).Select(f => f.Select(Rgb.Parse).ToArray()).ToList();
    public int FrameCount => _frames.Count;
    public override string Id => FxId; public override string Name => Loc.T("fx.sequencia_dos_seus_presets"); public override string Group => Own;
    public override int ColorsUsed => 0;
    public override void Render(Rgb[] z, in FxContext c)
    {
        if (_frames.Count == 0) return;
        const double Hold = 2.0, Fade = 0.8;
        double t = c.Time / (Hold + Fade);
        int index = (int)Math.Floor(t) % _frames.Count;
        double within = (t - Math.Floor(t)) * (Hold + Fade);
        var from = _frames[index]; var to = _frames[(index + 1) % _frames.Count];
        double mix = within <= Hold ? 0 : Smooth((within - Hold) / Fade);
        for (int i = 0; i < Zones; i++) z[i] = Rgb.Lerp(from[i], to[i], mix);
    }
}

// ---- Start-up show and the previews of the keyboard's own effects (not in the gallery) ----

/// <summary>
/// A few seconds of party lights at start (spinning rainbow, strobes, scanner, pops, white finale) that then hands over to the
/// user's effect. Ported from RaptorSense's StartupShow.ColorAt for four zones (GPL-3.0-or-later, see THIRD_PARTY_NOTICES.md).
/// </summary>
public sealed class StartupShowFx : ZoneFx
{
    public const string FxId = "startup-show";
    public const double Duration = 6.6, Strobe = 1.5, Scanner = 2.7, Pops = 4.2, Finale = 5.4;
    private double? _start;
    public override string Id => FxId; public override string Name => Loc.T("fx.show_de_abertura"); public override string Group => Own;
    public override int ColorsUsed => 0;
    public double Elapsed { get; private set; }
    public bool Finished => Elapsed >= Duration;

    public override void Render(Rgb[] z, in FxContext c)
    {
        _start ??= c.RealTime;
        Elapsed = c.RealTime - _start.Value;
        for (int i = 0; i < Zones; i++) z[i] = ColorAt(U(i), i, Elapsed);
    }

    public static Rgb ColorAt(double u, int slot, double t)
    {
        if (t < 0 || t >= Duration) return Rgb.Black;
        if (t < Strobe) { double spin = t * 300 + t * t * 160; return Rgb.FromHsv(u * 360 - spin).Scale(Math.Min(1, t / 0.5)); }
        if (t < Scanner)
        {
            int step = (int)Math.Floor((t - Strobe) / 0.15);
            bool left = u < 0.5, lit = step % 2 == 0 ? left : !left;
            return lit ? Rgb.FromHsv(step * 53) : Rgb.Black;
        }
        if (t < Pops)
        {
            double phase = (t - Scanner) / 0.75 % 1, position = phase < 0.5 ? phase * 2 : 2 - phase * 2;
            return Rgb.FromHsv(t * 320 + u * 90).Scale(Math.Max(0.05, Math.Exp(-Math.Abs(u - position) * 5)));
        }
        if (t < Finale)
        {
            int step = (int)Math.Floor((t - Pops) / 0.12);
            uint h = PopHash(step, slot);
            return (h & 3) == 0 ? Rgb.Black : Rgb.FromHsv(h % 360);
        }
        double f = t - Finale;
        if (f < 0.12 || (f >= 0.3 && f < 0.42)) return Rgb.White;
        if (f < 0.6) return Rgb.Black;
        return Rgb.FromHsv(u * 360 + f * 200).Scale(Math.Clamp(1 - (f - 0.6) / (Duration - Finale - 0.6), 0, 1));
    }

    private static uint PopHash(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + 1442695041);
            h = (h ^ (h >> 13)) * 1274126177;
            return h ^ (h >> 16);
        }
    }
}

/// <summary>
/// What the screen shows for the keyboard's OWN effects (the firmware runs them, no frame is ever sent): an approximation of
/// each, labelled as such on screen. The real result is only visible on the keyboard.
/// </summary>
public sealed class KbPreviewFx : ZoneFx
{
    private readonly AcerWmi.KbMode _mode;
    public KbPreviewFx(AcerWmi.KbMode mode) => _mode = mode;
    public override string Id => "kb-" + _mode; public override string Name => _mode.ToString(); public override string Group => Own;

    public static ZoneFx? For(string? mode) => Enum.TryParse<AcerWmi.KbMode>(mode, out var m) && m != AcerWmi.KbMode.Static ? new KbPreviewFx(m) : null;

    public override void Render(Rgb[] z, in FxContext c)
    {
        double t = c.Time * 1.2;
        double dir = c.Settings.Direction == 2 ? -1 : 1;   // 1 = right to left: the pattern travels toward zone 1
        for (int i = 0; i < Zones; i++)
        {
            double u = U(i);
            z[i] = _mode switch
            {
                AcerWmi.KbMode.Breath => c.Settings.Color.Scale(0.15 + 0.85 * (0.5 + 0.5 * Math.Sin(t * 2))),
                AcerWmi.KbMode.Neon => Rgb.FromHsv(t * 60 + i * 40),
                AcerWmi.KbMode.Wave => Rgb.FromHsv(u * 240 + dir * t * 90),
                AcerWmi.KbMode.Shifting => c.Settings.Color.Scale(0.2 + 0.8 * Smooth(0.5 + 0.5 * Math.Sin(u * 5 + dir * t * 2))),
                AcerWmi.KbMode.Zoom => c.Settings.Color.Scale(0.15 + 0.85 * Smooth(1 - Math.Abs(u - 0.5) * 2 + 0.6 * Math.Sin(t * 2))),
                _ => Rgb.Black,
            };
        }
    }
}

// Bridges RaptorSense.Core's 147-effect per-key engine into PredatorForge's proven ZoneStreamer / KbZones pipeline.
// Hardware output on 4-zone keyboards averages the per-key Frame via FourZoneLayout.Average(frame.Cells).
using RaptorSense.Audio;
using RaptorSense.Layout;
using RaptorSense.Lighting;
using Rgb4 = PredatorForge.Rgb;
using RgbCore = RaptorSense.Lighting.Rgb;
using CoreFrame = RaptorSense.Lighting.Frame;

namespace PredatorForge;

/// <summary>Adapter exposing PredatorForge's 4-band loopback levels as an IAudioSpectrum for RaptorSense music effects.</summary>
internal sealed class BandSpectrumAdapter : IAudioSpectrum
{
    private float[] _src = Array.Empty<float>();
    private float _bass;
    private float _level;

    public float Bass => _bass;
    public float Level => _level;

    public void Feed(float[]? fourBands, double bass)
    {
        _src = fourBands ?? Array.Empty<float>();
        _bass = (float)Math.Clamp(bass, 0, 1);
        _level = _src.Length == 0 ? 0 : Math.Clamp(_src.Average(), 0f, 1f);
    }

    public float[] GetBands(int count)
    {
        var dst = new float[Math.Max(count, 0)];
        if (_src.Length == 0 || dst.Length == 0) return dst;
        int n = _src.Length;
        for (int i = 0; i < dst.Length; i++)
        {
            double pos = dst.Length == 1 ? 0 : i * (n - 1.0) / (dst.Length - 1.0);
            int lo = (int)pos;
            int hi = Math.Min(lo + 1, n - 1);
            double frac = pos - lo;
            dst[i] = (float)(_src[lo] * (1 - frac) + _src[hi] * frac);
        }
        return dst;
    }

    public void Dispose() { }
}

/// <summary>
/// Wraps any of the 147 <see cref="IEffect"/>s from RaptorSense.Core as a PredatorForge <see cref="ZoneFx"/>,
/// rendering per-key into a <see cref="CoreFrame"/> and averaging into 4 zones for PHN16-72 hardware output.
/// </summary>
public sealed class RaptorZoneFx : ZoneFx
{
    private readonly IEffect _effect;
    private readonly CoreFrame _frame = new();
    private readonly EffectSettings _settings = new();
    private readonly BandSpectrumAdapter _audio = new();
    private readonly DemoAudio _demoAudio = new();
    private readonly List<int> _pressCells = new();
    private readonly object _sync = new();

    public RaptorZoneFx(IEffect effect)
    {
        _effect = Effects.CreateCopy(effect) ?? effect;
    }

    public override string Id => _effect.Id;
    public override string Name => _effect.Name;
    public override string Group => _effect.Category;
    public override int ColorsUsed => 2;
    public override bool UsesAudio => _effect.UsesAudio;
    public override bool UsesKeys => _effect.UsesKeys;
    public override bool WorksAsOverlay => _effect.WorksAsOverlay;

    public void CopyLatestFrame(CoreFrame dst)
    {
        lock (_sync) _frame.CopyTo(dst);
    }

    public override void Render(Rgb4[] zones, in FxContext ctx)
    {
        _settings.Color = new RgbCore(ctx.Settings.Color.R, ctx.Settings.Color.G, ctx.Settings.Color.B);
        _settings.Color2 = new RgbCore(ctx.Settings.Color2.R, ctx.Settings.Color2.G, ctx.Settings.Color2.B);
        _settings.Speed = ctx.Settings.Speed;
        _settings.AutoColor = ctx.Settings.AutoColor;

        IAudioSpectrum? audio = null;
        if (_effect.UsesAudio)
        {
            if (ctx.Bands != null && ctx.Bands.Length > 0)
            {
                _audio.Feed(ctx.Bands, ctx.Bass);
                audio = _audio;
            }
            else
            {
                _demoAudio.Time = ctx.RealTime;
                audio = _demoAudio;
            }
        }

        _pressCells.Clear();
        if (ctx.Presses.Count > 0)
        {
            foreach (int zone in ctx.Presses)
            {
                int mapped = MapZoneToSampleCell(zone);
                if (mapped >= 0) _pressCells.Add(mapped);
            }
        }

        lock (_sync)
        {
            _frame.Fill(RgbCore.Black);
            if (_effect is PaintedEffect or AnimationEffect)
            {
                for (int z = 0; z < 4 && z < zones.Length; z++)
                    zones[z] = Rgb4.Lerp(ctx.Settings.Color, ctx.Settings.Color2, z / 3.0);
                return;
            }
            try { _effect.Render(_frame, new EffectContext(ctx.Time, ctx.RealTime, ctx.DeltaTime, _settings, audio, _pressCells)); }
            catch { }
            ProjectToFourZones(_frame.Cells, zones);
        }
    }

    /// <summary>
    /// Projects a per-key Frame onto 4 physical keyboard zones. Pure mean across all ~28 keys per zone
    /// makes sparse effects (Terminal, Matrix, Fireworks, Rain, Stars) average down to near-black on hardware;
    /// blending lit-key average with full-zone average preserves smooth gradients AND keeps sparse effects vivid.
    /// </summary>
    public static void ProjectToFourZones(ReadOnlySpan<RgbCore> cells, Rgb4[] dest)
    {
        Span<int> sumR = stackalloc int[4], sumG = stackalloc int[4], sumB = stackalloc int[4], totalN = stackalloc int[4];
        Span<int> litR = stackalloc int[4], litG = stackalloc int[4], litB = stackalloc int[4], litN = stackalloc int[4];
        for (int cell = 0; cell < cells.Length && cell < CoreFrame.CellCount; cell++)
        {
            int zone = FourZoneLayout.ZoneOf(cell);
            if (zone is < 0 or >= 4) continue;
            var c = cells[cell];
            sumR[zone] += c.R; sumG[zone] += c.G; sumB[zone] += c.B; totalN[zone]++;
            if (c.R + c.G + c.B > 12)
            {
                litR[zone] += c.R; litG[zone] += c.G; litB[zone] += c.B; litN[zone]++;
            }
        }
        for (int z = 0; z < 4 && z < dest.Length; z++)
        {
            if (totalN[z] == 0) { dest[z] = Rgb4.Black; continue; }
            double avgR = (double)sumR[z] / totalN[z];
            double avgG = (double)sumG[z] / totalN[z];
            double avgB = (double)sumB[z] / totalN[z];
            if (litN[z] > 0 && litN[z] * 2 < totalN[z])
            {
                double lr = (double)litR[z] / litN[z];
                double lg = (double)litG[z] / litN[z];
                double lb = (double)litB[z] / litN[z];
                // Weight lit keys strongly when an effect is sparse so physical zone LEDs actually show the pulse
                double w = 0.65;
                dest[z] = new Rgb4(
                    (byte)Math.Clamp(Math.Round(avgR * (1 - w) + lr * w), 0, 255),
                    (byte)Math.Clamp(Math.Round(avgG * (1 - w) + lg * w), 0, 255),
                    (byte)Math.Clamp(Math.Round(avgB * (1 - w) + lb * w), 0, 255));
            }
            else
            {
                dest[z] = new Rgb4((byte)Math.Round(avgR), (byte)Math.Round(avgG), (byte)Math.Round(avgB));
            }
        }
    }

    private static int MapZoneToSampleCell(int zone)
    {
        // Pick a representative key cell inside the pressed zone so per-key typing effects ripple outward naturally.
        foreach (var k in KeyMap.Keys)
            if (FourZoneLayout.ZoneOf(k) == zone && k.Label.Length == 1)
                return k.Cell;
        return KeyGeometry.Cells.Count > 0 ? KeyGeometry.Cells[0] : -1;
    }
}

public static class RaptorBridge
{
    private static readonly HashSet<string> PerKeyOnlyIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "hnd-clock", "hnd-gaming", "hnd-typing-guide", "hnd-focus", "hnd-shortcuts",
        "ret-life", "ret-blocks", "ret-ball", "ret-paddle", "ret-snake", "ret-sort",
        "snake", "crosshair", "heatmap", "typ-crosshair", "typ-heatmap", "sci-terminal",
    };

    public static IReadOnlyList<IEffect> AllEffects => Effects.All;

    /// <summary>
    /// Curated 4-zone catalog for PHN16-72: starts with the 16 native 4-zone Nitro effects (designed specifically
    /// for 4 zones, not per-key Helios), followed by PHN16-72-supported firmware modes and smooth full-keyboard
    /// effects. Excludes Painted/Animation stubs, Helios-only hardware modes, and 1-key pixel games.
    /// </summary>
    public static IReadOnlyList<IEffect> FourZoneEffects { get; } = BuildFourZoneCatalog();

    public static bool IsFourZoneCompatible(IEffect e)
    {
        if (e is PaintedEffect or AnimationEffect) return false;
        if (e is KeyboardEffect ke)
            return TryMapToHardwareMode(ke) is { } m && m != AcerWmi.KbMode.Static;
        if (PerKeyOnlyIds.Contains(e.Id)) return false;
        return true;
    }

    private static IReadOnlyList<IEffect> BuildFourZoneCatalog()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<IEffect>();
        void Add(IEffect e)
        {
            if (IsFourZoneCompatible(e) && seen.Add(e.Id)) list.Add(e);
        }
        // Signature PredatorForge 4-zone kinetic effects first
        foreach (var e in Signature4ZoneCatalog.All) Add(e);
        // Native 4-zone Nitro effects (Static + 16 Nitro 4-zone effects)
        foreach (var e in Effects.Nitro) Add(e);
        // Then compatible full-keyboard effects + PHN16-72 hardware modes
        foreach (var e in Effects.All) Add(e);
        return list;
    }

    public static IEffect? FindCoreEffect(string id) =>
        Signature4ZoneCatalog.All.FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
        ?? Effects.Find(id);

    /// <summary>Creates a ZoneFx for either a legacy nitro-* id, Signature 4Z effect, or any of the 147 RaptorSense.Core effects.</summary>
    public static ZoneFx? CreateAny(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        if (Signature4ZoneCatalog.All.FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) is { } sig)
            return new RaptorZoneFx(sig);
        if (ZoneFx.Create(id) is { } legacy) return legacy;
        if (Effects.Find(id) is { } core) return new RaptorZoneFx(core);
        return null;
    }

    /// <summary>Localized display name for a RaptorSense EffectCategory.</summary>
    public static string CategoryLabel(string cat) => cat switch
    {
        EffectCategory.Basic => Loc.T("cat.basic"),
        EffectCategory.Animated => Loc.T("cat.animated"),
        EffectCategory.Ambient => Loc.T("cat.ambient"),
        EffectCategory.Patterns => Loc.T("cat.patterns"),
        EffectCategory.Nature => Loc.T("cat.nature"),
        EffectCategory.Space => Loc.T("cat.space"),
        EffectCategory.Retro => Loc.T("cat.retro"),
        EffectCategory.SciFi => Loc.T("cat.scifi"),
        EffectCategory.Celebrations => Loc.T("cat.celebrations"),
        EffectCategory.Handy => Loc.T("cat.handy"),
        EffectCategory.Music => Loc.T("cat.music"),
        EffectCategory.Typing => Loc.T("cat.typing"),
        EffectCategory.Keyboard => Loc.T("cat.keyboard"),
        _ => cat,
    };

    /// <summary>Maps a RaptorSense KeyboardEffect (BuiltInEffect) to a PHN16-72 hardware mode when supported.</summary>
    public static AcerWmi.KbMode? TryMapToHardwareMode(IEffect effect) => effect switch
    {
        KeyboardEffect { Effect: RaptorSense.Hardware.BuiltInEffect.Static } => AcerWmi.KbMode.Static,
        KeyboardEffect { Effect: RaptorSense.Hardware.BuiltInEffect.Breathing } => AcerWmi.KbMode.Breath,
        KeyboardEffect { Effect: RaptorSense.Hardware.BuiltInEffect.Wave } => AcerWmi.KbMode.Wave,
        KeyboardEffect { Effect: RaptorSense.Hardware.BuiltInEffect.Neon } => AcerWmi.KbMode.Neon,
        _ => null,
    };
}

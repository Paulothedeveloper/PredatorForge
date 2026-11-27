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
            try { _effect.Render(_frame, new EffectContext(ctx.Time, ctx.RealTime, ctx.DeltaTime, _settings, audio, _pressCells)); }
            catch { }
            var avg = FourZoneLayout.Average(_frame.Cells);
            for (int z = 0; z < 4 && z < zones.Length; z++)
                zones[z] = new Rgb4(avg[z].R, avg[z].G, avg[z].B);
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
    public static IReadOnlyList<IEffect> AllEffects => Effects.All;

    public static IEffect? FindCoreEffect(string id) => Effects.Find(id);

    /// <summary>Creates a ZoneFx for either a legacy nitro-* id or any of the 147 RaptorSense.Core effects.</summary>
    public static ZoneFx? CreateAny(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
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

// Signature 4-zone kinetic animations engineered specifically for 4-zone keyboards (PHN16-72).
// Each effect drives all 4 zones with high-contrast spatial choreography so every beat is unmistakably
// vivid on physical 4-zone hardware as well as in the 1:1 4-zone preview and gallery thumbnails.
using RaptorSense.Layout;
using RaptorSense.Lighting;

namespace PredatorForge;

public abstract class FourZoneSignatureEffect : IEffect
{
    public abstract string Id { get; }
    public abstract string Name { get; }
    public virtual string Category => EffectCategory.Animated;

    public void Render(Frame frame, in EffectContext ctx)
    {
        Span<RaptorSense.Lighting.Rgb> z = stackalloc RaptorSense.Lighting.Rgb[4];
        RenderZones(z, ctx);
        for (int cell = 0; cell < Frame.CellCount; cell++)
        {
            int zone = FourZoneLayout.ZoneOf(cell);
            if (zone is >= 0 and < 4) frame[cell] = z[zone];
        }
    }

    protected abstract void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx);

    protected static RaptorSense.Lighting.Rgb Mix(RaptorSense.Lighting.Rgb a, RaptorSense.Lighting.Rgb b, double t)
        => RaptorSense.Lighting.Rgb.Lerp(a, b, Math.Clamp(t, 0, 1));

    protected static RaptorSense.Lighting.Rgb Scale(RaptorSense.Lighting.Rgb c, double k)
        => c.Scale(Math.Clamp(k, 0, 1));
}

/// <summary>1. Hiperdrive: accelerating warp pulses racing outward from center with crisp flash peaks.</summary>
public sealed class Hyperdrive4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-hyperdrive";
    public override string Name => "Hiperdrive 4Z";
    public override string Category => EffectCategory.SciFi;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double t = ctx.Time * 2.2;
        var c1 = ctx.Settings.AutoColor ? RaptorSense.Lighting.Rgb.FromHsv((t * 40) % 360) : ctx.Settings.Color;
        var c2 = ctx.Settings.AutoColor ? RaptorSense.Lighting.Rgb.FromHsv((t * 40 + 170) % 360) : ctx.Settings.Color2;
        for (int i = 0; i < 4; i++)
        {
            double dist = Math.Abs(i - 1.5) / 1.5; // 0 at center, 1 at edges
            double wave = Math.Pow(0.5 + 0.5 * Math.Sin((t - dist * 1.4) * Math.PI * 2), 3.0);
            double streak = Math.Pow(0.5 + 0.5 * Math.Cos((t * 2.5 + i * 0.9) * Math.PI), 5.0);
            zones[i] = Mix(Scale(c2, 0.14 + 0.3 * wave), c1, Math.Clamp(wave * 0.85 + streak * 0.5, 0, 1));
        }
    }
}

/// <summary>2. Cyber Pulse: alternating synthwave magenta/cyan interference with sharp glitch micro-beats.</summary>
public sealed class CyberPulse4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-cyberpulse";
    public override string Name => "Cyber Pulse 4Z";
    public override string Category => EffectCategory.SciFi;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double t = ctx.Time * 1.8;
        var mag = ctx.Settings.AutoColor ? new RaptorSense.Lighting.Rgb(255, 24, 140) : ctx.Settings.Color;
        var cya = ctx.Settings.AutoColor ? new RaptorSense.Lighting.Rgb(0, 235, 255) : ctx.Settings.Color2;
        int glitchZone = ((int)(ctx.Time * 7.3) * 3) & 3;
        bool glitchOn = (ctx.Time * 7.3) % 1.0 < 0.14;
        for (int i = 0; i < 4; i++)
        {
            double phase = 0.5 + 0.5 * Math.Sin(t * 2.4 + i * 1.55);
            var baseCol = Mix(cya, mag, phase);
            double beat = 0.45 + 0.55 * Math.Pow(0.5 + 0.5 * Math.Sin(t * 4.8 - i * 0.7), 2.0);
            var col = Scale(baseCol, beat);
            if (glitchOn && i == glitchZone) col = RaptorSense.Lighting.Rgb.White;
            zones[i] = col;
        }
    }
}

/// <summary>3. Forja Brasa: molten hammer strikes on a zone that radiate heat outward and cool like steel.</summary>
public sealed class ForgeAnvil4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-forge-anvil";
    public override string Name => "Forja Brasa 4Z";
    public override string Category => EffectCategory.Nature;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double period = 1.15;
        int strikeIdx = (int)Math.Floor(ctx.Time / period);
        double local = (ctx.Time % period) / period; // 0..1
        int center = ((strikeIdx * 5 + 1) & 3);
        var ember = new RaptorSense.Lighting.Rgb(242, 68, 22);
        var hot = new RaptorSense.Lighting.Rgb(255, 220, 140);
        var coal = new RaptorSense.Lighting.Rgb(58, 12, 4);
        for (int i = 0; i < 4; i++)
        {
            int d = Math.Abs(i - center);
            double delay = d * 0.12;
            double age = Math.Max(0, local - delay);
            double heat = local < delay ? 0 : Math.Exp(-age * (3.2 + d * 1.1));
            var c = heat > 0.65
                ? Mix(ember, hot, (heat - 0.65) / 0.35)
                : Mix(coal, ember, Math.Clamp(heat / 0.65, 0, 1));
            zones[i] = c;
        }
    }
}

/// <summary>4. Aurora 4Z: layered dual-frequency emerald/teal/violet polar ribbons.</summary>
public sealed class AuroraRibbon4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-aurora-ribbon";
    public override string Name => "Aurora 4Z";
    public override string Category => EffectCategory.Ambient;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double t = ctx.Time * 0.9;
        var teal = new RaptorSense.Lighting.Rgb(16, 230, 175);
        var violet = new RaptorSense.Lighting.Rgb(150, 55, 255);
        var sky = new RaptorSense.Lighting.Rgb(20, 120, 245);
        for (int i = 0; i < 4; i++)
        {
            double w1 = 0.5 + 0.5 * Math.Sin(t * 1.7 + i * 1.15);
            double w2 = 0.5 + 0.5 * Math.Cos(t * 1.1 - i * 0.85);
            var c = Mix(Mix(sky, teal, w1), violet, w2 * 0.65);
            zones[i] = Scale(c, 0.55 + 0.45 * w1);
        }
    }
}

/// <summary>5. Scanner Turbo: high-speed sweeping red-hot beam with realistic phosphor trail.</summary>
public sealed class ScannerTurbo4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-knight-turbo";
    public override string Name => "Scanner Turbo 4Z";
    public override string Category => EffectCategory.Animated;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double cyc = (ctx.Time * 1.65) % 2.0;
        double head = cyc <= 1.0 ? cyc * 3.0 : (2.0 - cyc) * 3.0; // 0..3..0
        var c1 = ctx.Settings.AutoColor ? RaptorSense.Lighting.Rgb.FromHsv((ctx.Time * 55) % 360) : ctx.Settings.Color;
        var baseGlow = Scale(c1, 0.08);
        for (int i = 0; i < 4; i++)
        {
            double dist = Math.Abs(i - head);
            double intensity = Math.Exp(-dist * dist * 2.1);
            zones[i] = Mix(baseGlow, c1, intensity);
        }
    }
}

/// <summary>6. Tempestade Eletrica: moody indigo clouds punctuated by rapid lightning jumps across zones.</summary>
public sealed class StormCell4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-storm-cell";
    public override string Name => "Tempestade Elétrica 4Z";
    public override string Category => EffectCategory.Nature;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        var cloud = new RaptorSense.Lighting.Rgb(18, 28, 72);
        var bolt = new RaptorSense.Lighting.Rgb(215, 240, 255);
        double slot = ctx.Time * 2.6;
        int tick = (int)Math.Floor(slot);
        double frac = slot - tick;
        int strikeZone = ((tick * 7 + 3) & 3);
        bool flash = (tick % 3 == 0) && (frac < 0.14 || (frac is > 0.20 and < 0.28));
        for (int i = 0; i < 4; i++)
        {
            double breath = 0.65 + 0.35 * Math.Sin(ctx.Time * 1.4 + i * 1.2);
            var c = Scale(cloud, breath);
            if (flash)
            {
                if (i == strikeZone) c = bolt;
                else if (Math.Abs(i - strikeZone) == 1) c = Mix(c, bolt, 0.45);
            }
            zones[i] = c;
        }
    }
}

/// <summary>7. Nucleo Reator: double-beat heartbeat core radiating from inner zones to outer zones.</summary>
public sealed class ReactorCore4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-reactor-core";
    public override string Name => "Núcleo Reator 4Z";
    public override string Category => EffectCategory.SciFi;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double cyc = (ctx.Time * 1.25) % 1.0;
        double beat1 = Math.Exp(-Math.Pow((cyc - 0.15) / 0.08, 2));
        double beat2 = 0.72 * Math.Exp(-Math.Pow((cyc - 0.34) / 0.09, 2));
        double core = Math.Clamp(beat1 + beat2, 0, 1);
        double outerWave = Math.Exp(-Math.Pow((cyc - 0.48) / 0.14, 2));
        var c1 = ctx.Settings.AutoColor ? new RaptorSense.Lighting.Rgb(242, 84, 45) : ctx.Settings.Color;
        var c2 = ctx.Settings.AutoColor ? new RaptorSense.Lighting.Rgb(255, 210, 120) : ctx.Settings.Color2;
        for (int i = 0; i < 4; i++)
        {
            bool inner = i is 1 or 2;
            double v = inner ? (0.18 + 0.82 * core) : (0.10 + 0.75 * outerWave + 0.25 * core);
            zones[i] = Mix(Scale(c1, Math.Clamp(v, 0, 1)), c2, inner ? core * 0.45 : outerWave * 0.3);
        }
    }
}

/// <summary>8. Cascata Prisma: high-contrast stepped chromatic waterfall flowing across all 4 zones.</summary>
public sealed class PrismCascade4ZEffect : FourZoneSignatureEffect
{
    public override string Id => "pf-prism-cascade";
    public override string Name => "Cascata Prisma 4Z";
    public override string Category => EffectCategory.Patterns;

    protected override void RenderZones(Span<RaptorSense.Lighting.Rgb> zones, in EffectContext ctx)
    {
        double baseHue = (ctx.Time * 110) % 360;
        for (int i = 0; i < 4; i++)
        {
            double hue = (baseHue + i * 78) % 360;
            double pulse = 0.72 + 0.28 * Math.Sin(ctx.Time * 4.0 - i * 1.1);
            zones[i] = RaptorSense.Lighting.Rgb.FromHsv(hue, 0.96, pulse);
        }
    }
}

public static class Signature4ZoneCatalog
{
    public static IReadOnlyList<IEffect> All { get; } = new IEffect[]
    {
        new Hyperdrive4ZEffect(),
        new CyberPulse4ZEffect(),
        new ForgeAnvil4ZEffect(),
        new AuroraRibbon4ZEffect(),
        new ScannerTurbo4ZEffect(),
        new StormCell4ZEffect(),
        new ReactorCore4ZEffect(),
        new PrismCascade4ZEffect(),
    };
}

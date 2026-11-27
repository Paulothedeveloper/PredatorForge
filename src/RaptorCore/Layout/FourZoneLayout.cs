// Ported from RaptorSense.Core\Layout\LaptopLayouts.cs (GPL-3.0-or-later, see THIRD_PARTY_NOTICES.md).
using RaptorSense.Hardware;
using RaptorSense.Lighting;

namespace RaptorSense.Layout;

public enum LaptopLayout
{
    Helios,
    Nitro,
}

/// <summary>
/// Maps every key in <see cref="PhysicalLayout"/> to one of four horizontal lighting zones (0 = left .. 3 = arrows + numpad),
/// and averages a full per-key <see cref="Frame"/> into four zone colors for 4-zone keyboards like the PHN16-72.
/// </summary>
public static class FourZoneLayout
{
    public static readonly double[] ZoneStarts = [315, 630, 950];

    static readonly HashSet<string> ArrowKeys = new(["Up", "Down", "Left", "Right"], StringComparer.OrdinalIgnoreCase);

    static readonly int[] ZoneByCell = Build();

    public static int ZoneOf(int cell) => cell is >= 0 and < Frame.CellCount ? ZoneByCell[cell] : -1;

    public static int ZoneOf(Key key) => ZoneOf(key.Cell);

    public static Rgb[] Average(ReadOnlySpan<Rgb> cells)
    {
        Span<int> r = stackalloc int[FourZoneProtocol.Zones], g = stackalloc int[FourZoneProtocol.Zones],
            b = stackalloc int[FourZoneProtocol.Zones], n = stackalloc int[FourZoneProtocol.Zones];
        for (int cell = 0; cell < cells.Length && cell < Frame.CellCount; cell++)
        {
            int zone = ZoneByCell[cell];
            if (zone < 0) continue;
            r[zone] += cells[cell].R;
            g[zone] += cells[cell].G;
            b[zone] += cells[cell].B;
            n[zone]++;
        }
        var zones = new Rgb[FourZoneProtocol.Zones];
        for (int zone = 0; zone < zones.Length; zone++)
            zones[zone] = n[zone] == 0 ? Rgb.Black : new Rgb((byte)(r[zone] / n[zone]), (byte)(g[zone] / n[zone]), (byte)(b[zone] / n[zone]));
        return zones;
    }

    public static void Spread(IReadOnlyList<Rgb> zones, Span<Rgb> cells)
    {
        for (int cell = 0; cell < cells.Length && cell < Frame.CellCount; cell++)
        {
            int zone = ZoneByCell[cell];
            cells[cell] = zone >= 0 && zone < zones.Count ? zones[zone] : Rgb.Black;
        }
    }

    public static int ZoneAt(double centerX)
    {
        int zone = 0;
        while (zone < ZoneStarts.Length && centerX >= ZoneStarts[zone]) zone++;
        return zone;
    }

    static int[] Build()
    {
        var zones = new int[Frame.CellCount];
        Array.Fill(zones, -1);
        foreach (var key in KeyMap.Keys)
        {
            if (PhysicalLayout.For(key.Label) is not { } rect) continue;
            zones[key.Cell] = ArrowKeys.Contains(key.Label) ? FourZoneProtocol.Zones - 1 : ZoneAt(rect.CenterX);
        }
        return zones;
    }
}

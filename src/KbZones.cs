using System.Text.RegularExpressions;

namespace PredatorForge;

/// <summary>What the Lighting screen edits. Zones are "RRGGBB", left to right.</summary>
public sealed record KbLightState(string[] Zones, AcerWmi.KbMode Mode, int Speed, int Direction, int Brightness);

/// <summary>
/// Four-zone keyboard: read the current state and apply a new one with read-back.
/// GetGamingKBBacklight returns [speed, brightness, wave flag, direction, R, G, B, ...]:
/// the effect (mode) byte is NOT in the reply (seen on PHN16-72, 2026-11-21), so the mode
/// shown in the UI is the last one this app applied, and Apply cannot confirm it.
/// A brightness of 0 in the reply does not mean "off": it was read while the factory wave was running.
/// </summary>
public static class KbZones
{
    private static readonly Regex Hex = new("^[0-9A-Fa-f]{6}$");

    public static bool IsHex(string? s) => s != null && Hex.IsMatch(s);

    /// <summary>Effects that take one base colour (zone 1). Neon and Wave run the firmware's own colours.</summary>
    public static bool UsesColor(AcerWmi.KbMode m) =>
        m is AcerWmi.KbMode.Breath or AcerWmi.KbMode.Shifting or AcerWmi.KbMode.Zoom;

    private static (byte r, byte g, byte b) Parse(string hex) =>
        (Convert.ToByte(hex[..2], 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));

    public static KbLightState Read(AcerWmi w, AcerWmi.KbMode lastMode)
    {
        var zones = new string[AcerWmi.KbZones];
        for (int z = 0; z < zones.Length; z++)
        {
            var c = w.GetZoneColor(z);
            zones[z] = $"{c.r:X2}{c.g:X2}{c.b:X2}";
        }
        var raw = w.GetKbBacklightRaw(0);
        if (raw.Length < 4) throw new InvalidOperationException(Loc.T("kb.leitura_do_teclado_curta_demais"));
        // Speed is 0 in the reply of a static state; it is passed on as read (Apply clamps to 1-9).
        return new KbLightState(zones, lastMode, Math.Min((int)raw[0], 9), raw[3] == 2 ? 2 : 1, Math.Min((int)raw[1], 100));
    }

    /// <summary>
    /// Writes the state and reads it back. Null = every readable field matched;
    /// otherwise what did not match (nothing is retried: the caller reports it).
    /// </summary>
    public static string? Apply(AcerWmi w, KbLightState s) => Apply(w, s, out _);

    /// <summary>modeAccepted = the firmware took the static/effect command, whatever the read-back said.</summary>
    /// <summary>The 16-byte backlight buffer that shows the stored zone colours at a brightness.</summary>
    public static byte[] StaticBacklight(int brightness) =>
        new byte[] { 0, 0, (byte)Math.Clamp(brightness, 0, 100), 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 };

    public static string? Apply(AcerWmi w, KbLightState s, out bool modeAccepted, string? effectColor = null)
    {
        modeAccepted = false;
        if (s.Zones.Length != AcerWmi.KbZones || s.Zones.Any(z => !IsHex(z))) return Loc.T("kb.cor_invalida");
        var problems = new List<string>();
        byte bri = (byte)Math.Clamp(s.Brightness, 0, 100);
        byte speed = (byte)Math.Clamp(s.Speed, 1, 9);
        byte dir = (byte)(s.Direction == 2 ? 2 : 1);

        // The zone colours are stored even while an effect runs, so they are always written.
        for (int z = 0; z < AcerWmi.KbZones; z++)
        {
            var c = Parse(s.Zones[z]);
            w.SetZoneColor(z, c.r, c.g, c.b);
            if (w.GetZoneColor(z) != c) problems.Add(Loc.T("kb.zona_lida_diferente_do_enviado", (object)(z + 1)));
        }

        // The keyboard's own effects take one colour: the one given, or zone 1's.
        var baseColor = Parse(IsHex(effectColor) ? effectColor! : s.Zones[0]);
        if (s.Mode == AcerWmi.KbMode.Static) { w.ShowStaticZones(bri); modeAccepted = true; }
        else
        {
            uint status = w.ShowKeyboardEffect(s.Mode, speed, dir, baseColor.r, baseColor.g, baseColor.b, bri);
            if (status != 0) problems.Add(Loc.T("kb.efeito_recusado_pelo_firmware_status", (object)(status)));
            else modeAccepted = true;
        }

        var raw = w.GetKbBacklightRaw(0);
        if (raw.Length < 7) problems.Add(Loc.T("kb.leitura_do_teclado_curta_demais"));
        else
        {
            if (raw[1] != bri) problems.Add(Loc.T("kb.brilho_lido_enviado", (object)(raw[1]), (object)(bri)));
            if (s.Mode != AcerWmi.KbMode.Static)
            {
                if (raw[0] != speed) problems.Add(Loc.T("kb.velocidade_lida_enviada", (object)(raw[0]), (object)(speed)));
                if (s.Mode == AcerWmi.KbMode.Wave && raw[3] != dir) problems.Add(Loc.T("kb.direcao_lida_enviada", (object)(raw[3]), (object)(dir)));
                if ((raw[4], raw[5], raw[6]) != baseColor) problems.Add(Loc.T("kb.cor_do_efeito_lida_diferente"));
            }
        }
        return problems.Count == 0 ? null : string.Join("; ", problems);
    }
}

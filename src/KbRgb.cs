namespace PredatorForge;

/// <summary>
/// Controle do RGB do teclado via feature report HID <c>0x42</c> (257 bytes) da coleção
/// vendor <c>PIXA3807 COL04</c> (I2C HID, PixArt 093A:3807). Protocolo herdado do irmão
/// Acer Predator PH16-71 (fuho/rgbkb) e PROVADO no PHN16-72: comando de 8 bytes
/// <c>14 00 00 RR GG BB 00 00</c> = cor estática global. Byte0 do buffer = reportId 0x42.
/// </summary>
public static class KbRgb
{
    public const byte ReportId = 0x42;
    public const int ReportLen = 257;

    private static string? _path;
    public static string? Path => _path ??= HidProbe.FindPath("col04");
    public static bool Available => Path != null;

    /// <summary>
    /// Monta buffer de 257B a partir de um comando de 7 bytes: [0x42, c0..c6, chk, 0...].
    /// chk = 0xFF - (soma de c0..c6) &amp; 0xFF (one's complement) — PROVADO nas capturas do PH16-71
    /// (08 03 22 05 32 02 01 →98 · 08 02 33 05 32 08 01 →82 · 14 00 01 c7 00 ff 00 →24).
    /// </summary>
    private static byte[] Frame(params byte[] cmd7)
    {
        var b = new byte[ReportLen];
        b[0] = ReportId;
        int sum = 0;
        for (int i = 0; i < 7; i++) { byte v = i < cmd7.Length ? cmd7[i] : (byte)0; b[1 + i] = v; sum += v; }
        b[8] = (byte)(0xFF - (sum & 0xFF));   // checksum
        return b;
    }

    /// <summary>Cor estática global (todas as teclas). Retorna erro win32 (0=OK, -1=sem device).</summary>
    public static int SetStatic(byte r, byte g, byte b)
    {
        var p = Path;
        return p == null ? -1 : SetStatic(p, r, g, b);
    }

    public static int SetStatic(string path, byte r, byte g, byte b)
    {
        // 1) define a cor global  2) aplica o efeito estatico (commit) — cada frame leva checksum.
        int e1 = HidProbe.SetFeature(path, Frame(0x14, 0x00, 0x00, r, g, b, 0x00));
        int e2 = HidProbe.SetFeature(path, Frame(0x08, 0x02, 0x01, 0x00, 0x32, 0x00, 0x00));
        return e1 != 0 ? e1 : e2;
    }
}

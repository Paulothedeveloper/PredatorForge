using Windows.Devices.Enumeration;
using Windows.Devices.Lights;
using Color = Windows.UI.Color;

namespace PredatorForge;

/// <summary>
/// RGB do teclado via API NATIVA do Windows <c>Windows.Devices.Lights.LampArray</c> (HID LampArray,
/// usage page 0x59). No Windows o SO reserva a interface LampArray (Dynamic Lighting) — raw HID não
/// enxerga — então o caminho certo é esta API, que o SO coordena. O teclado do PHN16-72 é LampArray
/// (103 lamps, per-key), confirmado pelo projeto usamathpc/lamparray-kbd pro PH16-72.
/// </summary>
public static class KbLamp
{
    public static async Task<LampArray?> GetKeyboardAsync()
    {
        string sel = LampArray.GetDeviceSelector();
        var devs = await DeviceInformation.FindAllAsync(sel);
        LampArray? first = null;
        foreach (var d in devs)
        {
            LampArray? la;
            try { la = await LampArray.FromIdAsync(d.Id); } catch { continue; }
            if (la == null) continue;
            first ??= la;
            if (la.LampArrayKind == LampArrayKind.Keyboard) return la;
        }
        return first;
    }

    /// <summary>Cor sólida em todas as teclas. Retorna (ok, info/erro).</summary>
    public static async Task<(bool ok, string info)> SetAllAsync(byte r, byte g, byte b)
    {
        var la = await GetKeyboardAsync();
        if (la == null) return (false, "nenhum device LampArray encontrado");
        if (!la.IsConnected) return (false, $"LampArray desconectado — {la.LampCount} lamps");
        la.SetColor(Color.FromArgb(0xFF, r, g, b));
        return (true, $"OK {la.LampCount} lamps kind={la.LampArrayKind} conn={la.IsConnected}");
    }

    public static async Task<string> InfoAsync()
    {
        string sel = LampArray.GetDeviceSelector();
        var devs = await DeviceInformation.FindAllAsync(sel);
        if (devs.Count == 0) return "0 devices LampArray";
        var sb = new System.Text.StringBuilder($"{devs.Count} device(s):\n");
        foreach (var d in devs)
        {
            sb.Append($"  {d.Name} [{d.Id}]  ");
            try { var la = await LampArray.FromIdAsync(d.Id); sb.AppendLine(la == null ? "null" : $"lamps={la.LampCount} kind={la.LampArrayKind} conn={la.IsConnected}"); }
            catch (Exception ex) { sb.AppendLine("erro: " + ex.Message); }
        }
        return sb.ToString();
    }
}

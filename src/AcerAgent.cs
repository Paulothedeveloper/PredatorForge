using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PredatorForge;

/// <summary>
/// Client for Acer's local control service (AcerAgentService, 127.0.0.1:46933), the channel
/// PredatorSense itself uses for the settings the WMI interface does not cover.
/// Wire format: the 4 bytes "ACER", a little-endian uint32 packet id, then a JSON object
/// {"Function": name, "Parameter": {...}}. The reply is one JSON object with "result" ("0" = OK,
/// "3" = not supported on this model) and, for reads, "data".
/// PROVEN on PHN16-72 (2026-11-21, service 1.2.2108.1): reads for every function below, and a
/// write round trip on BACKLIGHT_30S (1 -> 0 -> 1, each confirmed by a read).
/// Other writes use the same shape as their read and are not individually confirmed yet.
/// ponytail: one short-lived connection per call; these are settings, not a stream.
/// </summary>
public static class AcerAgent
{
    private const string Host = "127.0.0.1";
    private const int Port = 46933;
    private const uint Initialization = 0, GetUpdatedData = 20, SetDeviceData = 100;

    /// <summary>On/off settings read and written as {"status": 0|1}.</summary>
    public static readonly IReadOnlyDictionary<string, string> Toggles = new Dictionary<string, string>
    {
        ["LCD_OVERDRIVE"] = Loc.T("agent.lcd_overdrive"),
        ["BOOT_SOUND"] = Loc.T("agent.som_e_animacao_de_boot"),
        ["STICKY_KEY"] = Loc.T("agent.teclas_de_aderencia"),
        ["WIN_KEY"] = Loc.T("agent.tecla_windows_e_menu"),
        ["BACKLIGHT_30S"] = Loc.T("agent.apagar_a_luz_do_teclado"),
        ["BATTERY_BOOST"] = Loc.T("agent.battery_boost"),
    };

    /// <summary>Service version, or null when the service is not there (not an Acer, or stopped).</summary>
    public static string? Version() => Call(Initialization, "VERSION", null)?["data"]?.ToString();

    /// <summary>Current value of a toggle; null when unsupported on this model or the service is down.</summary>
    public static bool? GetToggle(string function)
    {
        // A reply in an unexpected shape counts as "no reading", never as an exception: this runs
        // inside UI handlers, where an escaped exception would take the app down.
        try
        {
            var r = Call(GetUpdatedData, function, null);
            if (r == null || !Ok(r)) return null;
            return r["data"]?["status"]?.ToString() switch { "1" => true, "0" => false, _ => (bool?)null };
        }
        catch (InvalidOperationException) { return null; }
    }

    /// <summary>Writes a toggle and reads it back. True only when the read confirms the new value.</summary>
    public static bool SetToggle(string function, bool on)
    {
        if (!Toggles.ContainsKey(function)) return false;   // closed list: nothing else is ever written
        try
        {
            var r = Call(SetDeviceData, function, new JsonObject { ["status"] = on ? 1 : 0 });
            return r != null && Ok(r) && GetToggle(function) == on;
        }
        catch (InvalidOperationException) { return false; }
    }

    /// <summary>
    /// Read-only "data" of a function; capability = the SUPPORT_* questions. Null when the model
    /// does not have it or the service is down. Never writes.
    /// </summary>
    public static JsonNode? ReadData(string function, bool capability = false)
    {
        try
        {
            var r = Call(capability ? Initialization : GetUpdatedData, function, null);
            return r != null && Ok(r) ? r["data"] : null;
        }
        catch (InvalidOperationException) { return null; }
    }

    private static bool Ok(JsonNode r) => r is JsonObject o && o["result"]?.ToString() == "0";

    private static JsonNode? Call(uint packetId, string function, JsonObject? parameter)
    {
        try
        {
            using var client = new TcpClient { ReceiveTimeout = 2000, SendTimeout = 2000 };
            if (!client.ConnectAsync(Host, Port).Wait(1500)) return null;
            var body = new JsonObject { ["Function"] = function };
            if (parameter != null) body["Parameter"] = parameter;
            var json = Encoding.UTF8.GetBytes(body.ToJsonString());
            var packet = new byte[8 + json.Length];
            Encoding.ASCII.GetBytes("ACER").CopyTo(packet, 0);
            BitConverter.GetBytes(packetId).CopyTo(packet, 4);
            json.CopyTo(packet, 8);

            var stream = client.GetStream();
            stream.Write(packet, 0, packet.Length);

            // The reply is one pretty-printed JSON object; read until the braces balance.
            var sb = new StringBuilder();
            var buf = new byte[8192];
            int depth = 0; bool started = false;
            while (true)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                var chunk = Encoding.UTF8.GetString(buf, 0, n);
                sb.Append(chunk);
                foreach (char c in chunk) { if (c == '{') { depth++; started = true; } else if (c == '}') depth--; }
                if (started && depth == 0) break;
            }
            return JsonNode.Parse(sb.ToString());
        }
        catch (Exception e) when (e is SocketException or IOException or JsonException or AggregateException or InvalidOperationException)
        {
            return null;
        }
    }
}

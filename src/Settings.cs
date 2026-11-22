using System.IO;
using System.Text.Json;

namespace PredatorForge;

/// <summary>User prefs persisted to %APPDATA%\PredatorForge\prefs.json so a background/autostart
/// instance restores the last setup. ponytail: plain JSON, no settings framework.</summary>
public sealed class Settings
{
    public string FanMode { get; set; } = "Auto";          // Auto (curva) | Turbo | Custom
    public string CurvePreset { get; set; } = "Equilibrado"; // Silencioso | Equilibrado | Resfriar
    public int Profile { get; set; } = (int)AcerWmi.Profile.Balanced;
    public bool Brain { get; set; }
    public int CpuFanPct { get; set; } = 50;
    public int GpuFanPct { get; set; } = 50;
    public bool BatteryLimiter { get; set; }
    public bool ClosePredatorSense { get; set; } = true;   // two apps writing profile/fans fight each other
    public int KbMode { get; set; }                         // last keyboard effect applied here (the firmware does not report it)
    public bool CleanExit { get; set; } = true;            // false while running; still false at start = last run was killed

    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PredatorForge");
    private static string FilePath => Path.Combine(Dir, "prefs.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch { }
        return new Settings();
    }

    private static readonly object SaveLock = new();

    public void Save()
    {
        // The keyboard screen saves from a worker thread while the UI thread saves too.
        lock (SaveLock)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }
    }
}

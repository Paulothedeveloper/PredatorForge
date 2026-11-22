using System.IO;
using System.Text.Json;

namespace PredatorForge;

/// <summary>User prefs persisted to %APPDATA%\PredatorForge\prefs.json so a background/autostart
/// instance restores the last setup. ponytail: plain JSON, no settings framework.</summary>
public sealed class Settings
{
    public string FanMode { get; set; } = "Auto";          // Auto (firmware) | Turbo | Custom (fixed %) | Curve (FanProfile)
    public string CurvePreset { get; set; } = "Equilibrado"; // Silencioso | Equilibrado | Resfriar
    public int Profile { get; set; } = (int)AcerWmi.Profile.Balanced;
    public bool Brain { get; set; }
    public int CpuFanPct { get; set; } = 50;
    public int GpuFanPct { get; set; } = 50;
    public bool BatteryLimiter { get; set; }
    public bool ClosePredatorSense { get; set; } = true;   // two apps writing profile/fans fight each other
    public LightConfig Light { get; set; } = new();          // last lighting choice applied here (the firmware does not report the effect)
    public List<LightPreset> LightPresets { get; set; } = new();
    public List<FanProfileData> FanProfiles { get; set; } = new();   // empty = the shipped ones are created at start
    public string FanProfile { get; set; } = "Equilibrado";  // the profile used when FanMode is "Curve"
    public bool CleanExit { get; set; } = true;            // false while running; still false at start = last run was killed

    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PredatorForge");
    private static string FilePath => Path.Combine(Dir, "prefs.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                // A hand-edited or older file can carry nulls; the rest of the app assumes none.
                s.Light ??= new LightConfig();
                if (!s.Light.IsValid()) s.Light = new LightConfig();
                s.LightPresets = (s.LightPresets ?? new()).Where(p => p?.Config != null && p.Config.IsValid() && !string.IsNullOrWhiteSpace(p.Name)).ToList();
                s.FanProfiles = (s.FanProfiles ?? new()).Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)).ToList();
                s.FanProfile ??= "Equilibrado";
                return s;
            }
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

using System.IO;
using System.Text.Json;

namespace PredatorForge;

/// <summary>Per-app thermal profile rule evaluated by ThermalBrain (case-insensitive process name, .exe optional).</summary>
public record AppProfileRule(string ProcessName, string ProfileName, bool Enabled = true);

/// <summary>User prefs persisted to %APPDATA%\PredatorForge\prefs.json so a background/autostart
/// instance restores the last setup. ponytail: plain JSON, no settings framework.</summary>
public sealed class Settings
{
    public string FanMode { get; set; } = "Auto";          // Auto (firmware) | Turbo | Custom (fixed %) | Curve (FanProfile)
    public string CurvePreset { get; set; } = "Equilibrado"; // Silencioso | Equilibrado | Resfriar
    public int Profile { get; set; } = (int)AcerWmi.Profile.Balanced;
    /// <summary>"" = follow Windows; otherwise one of Loc.Languages.</summary>
    public string Language { get; set; } = "";
    public bool Brain { get; set; }
    public string BrainBoostProfile { get; set; } = "Performance";   // Performance | Turbo
    public string BrainCalmProfile { get; set; } = "Balanced";       // Balanced | Quiet | Eco
    public int BrainLoadThreshold { get; set; } = 70;                // 40..95 %
    public int BrainCooldownSec { get; set; } = 30;                  // 10..120 s
    public int CpuFanPct { get; set; } = 50;
    public int GpuFanPct { get; set; } = 50;
    public bool BatteryLimiter { get; set; }
    public bool ClosePredatorSense { get; set; } = true;   // two apps writing profile/fans fight each other
    public LightConfig Light { get; set; } = new();          // last lighting choice applied here (the firmware does not report the effect)
    public List<LightPreset> LightPresets { get; set; } = new();
    /// <summary>False = preview only: the screen shows the effect, the keyboard is left alone (RaptorSense's "Preview only").</summary>
    public bool LightOutput { get; set; } = true;
    /// <summary>Play the start-up show when the app starts. Off by default: it strobes and flashes white.</summary>
    public bool StartupShow { get; set; }
    /// <summary>Apply the saved lighting when the app starts (fixed colours and the keyboard's own effects too, not only app-played ones).</summary>
    public bool LightOnStart { get; set; } = true;
    /// <summary>Layout drawn on screen: "ABNT2" (default) or "ANSI". Only the drawing; the hardware zones are the same.</summary>
    public string KeyboardLayoutName { get; set; } = "ABNT2";
    public List<LightRule> LightRules { get; set; } = new();
    public List<string> FavoriteEffects { get; set; } = new();
    public List<AppProfileRule> AppProfileRules { get; set; } = new();
    public List<FanProfileData> FanProfiles { get; set; } = new();   // empty = the shipped ones are created at start
    public string FanProfile { get; set; } = "Equilibrado";  // the profile used when FanMode is "Curve"
    /// <summary>Temperature source for fan curves: "max" (Max(CPU, GPU)), "cpu", or "gpu".</summary>
    public string FanCurveSource { get; set; } = "max";
    /// <summary>Cooldown hysteresis in C (0..8) to prevent fan RPM oscillation when temperature hovers near a curve point.</summary>
    public int FanHysteresisC { get; set; } = 3;
    /// <summary>Gaming FPS &amp; Metrics Overlay visibility, layout, per-metric toggles, accent color, scale, click-through, opacity, and screen position.</summary>
    public bool HudVisible { get; set; }
    public string HudLayout { get; set; } = "pro";         // "pro" (vertical + frametime graph) | "compact" (horizontal bar)
    public bool HudClickThrough { get; set; }
    public int HudOpacity { get; set; } = 92;              // 45..100 %
    public bool HudShowFps { get; set; } = true;
    public bool HudShowGraph { get; set; } = true;
    public bool HudShowCpu { get; set; } = true;
    public bool HudShowGpu { get; set; } = true;
    public bool HudShowRam { get; set; } = true;
    public bool HudShowFans { get; set; } = true;
    public bool HudShowPing { get; set; } = true;
    public bool HudShowProfile { get; set; } = true;
    public string HudAccentHex { get; set; } = "F2542D";   // F2542D | 4ADE80 | 38BDF8 | E8B931 | ECE6DA
    public string HudScale { get; set; } = "normal";       // small | normal | large
    public double? HudLeft { get; set; }
    public double? HudTop { get; set; }
    public bool TutorialCompleted { get; set; }
    /// <summary>Auto-switch display refresh rate (max Hz on AC, min Hz e.g. 60 Hz on Battery).</summary>
    public bool AutoDisplayHz { get; set; }
    public bool CleanExit { get; set; } = true;            // false while running; still false at start = last run was killed

    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PredatorForge");
    private static string FilePath => Path.Combine(Dir, "prefs.json");

    internal string? PathOverride { get; set; }
    /// <summary>Why prefs.json could not be read (null = it was, or there was none). While set, Save() leaves the file alone.</summary>
    internal string? LoadProblem { get; set; }

    public static Settings Load() => LoadFrom(FilePath);

    public static Settings LoadFrom(string path)
    {
        if (!File.Exists(path)) return new Settings { PathOverride = path };
        Exception? last = null;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var text = File.ReadAllText(path);
                // A file of 0 bytes or only blanks is what a crash during its creation leaves: same as no file, not a problem for ever.
                if (string.IsNullOrWhiteSpace(text)) return new Settings { PathOverride = path };
                var s = JsonSerializer.Deserialize<Settings>(text) ?? throw new InvalidDataException("arquivo vazio");
                // A hand-edited or older file can carry nulls; the rest of the app assumes none.
                s.Light ??= new LightConfig();
                if (!s.Light.IsValid()) s.Light = new LightConfig();
                s.LightPresets = (s.LightPresets ?? new()).Where(p => p?.Config != null && p.Config.IsValid() && !string.IsNullOrWhiteSpace(p.Name)).ToList();
                s.LightRules = (s.LightRules ?? new()).Where(r => r != null && LightAutomation.Triggers.Contains(r.Trigger)).ToList();
                s.FavoriteEffects = (s.FavoriteEffects ?? new()).Where(f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                s.AppProfileRules = (s.AppProfileRules ?? new()).Where(r => r != null && !string.IsNullOrWhiteSpace(r.ProcessName) && !string.IsNullOrWhiteSpace(r.ProfileName)).ToList();
                s.FanProfiles = (s.FanProfiles ?? new()).Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name)).ToList();
                s.FanProfile ??= "Equilibrado";
                if (s.FanCurveSource is not ("max" or "cpu" or "gpu")) s.FanCurveSource = "max";
                s.FanHysteresisC = Math.Clamp(s.FanHysteresisC, 0, 8);
                if (s.HudLayout is not ("pro" or "compact")) s.HudLayout = "pro";
                s.HudOpacity = Math.Clamp(s.HudOpacity, 45, 100);
                if (!KbZones.IsHex(s.HudAccentHex)) s.HudAccentHex = "F2542D";
                if (s.HudScale is not ("small" or "normal" or "large")) s.HudScale = "normal";
                if (s.BrainBoostProfile is not ("Performance" or "Turbo")) s.BrainBoostProfile = "Performance";
                if (s.BrainCalmProfile is not ("Balanced" or "Quiet" or "Eco")) s.BrainCalmProfile = "Balanced";
                s.BrainLoadThreshold = Math.Clamp(s.BrainLoadThreshold, 40, 95);
                s.BrainCooldownSec = Math.Clamp(s.BrainCooldownSec, 10, 120);
                s.PathOverride = path;
                return s;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { last = e; Thread.Sleep(120); }   // an antivirus or sync client may hold it for a moment
            catch (Exception e) { last = e; break; }
        }
        // Unreadable: run on defaults, but never write them over the file, or every preset and profile is lost.
        return new Settings { PathOverride = path, LoadProblem = Loc.T("settings.unreadable", (object)(last?.GetType().Name ?? "?")) };
    }

    /// <summary>Guards every list edit and every save: the keyboard screen saves from a worker thread while the UI thread edits.</summary>
    private static readonly object Gate = new();

    /// <summary>Runs an edit of the lists (add, remove, replace) so that no save sees a half-edited list.</summary>
    public void Edit(Action<Settings> change) { lock (Gate) change(this); }
    public T Read<T>(Func<Settings, T> read) { lock (Gate) return read(this); }

    /// <summary>True when the file was written. False (and the file untouched) when it could not be read at start or the write failed.</summary>
    public bool Save()
    {
        lock (Gate)
        {
            if (LoadProblem != null) return false;
            try
            {
                var path = PathOverride ?? FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var tmp = path + ".tmp";   // written whole first, so a kill in the middle never leaves a cut-off prefs.json
                File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, path, overwrite: true);
                return true;
            }
            catch { return false; }
        }
    }
}

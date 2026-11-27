using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Markup;

namespace PredatorForge;

/// <summary>
/// The one source of every text the user reads. Six languages as embedded JSON (Lang/*.json, one flat key to text table each);
/// Brazilian Portuguese is the reference and the last fallback. Switching is live: XAML binds through <see cref="TExtension"/>
/// ({local:T key}), which refreshes when the language changes; screens built in code read <see cref="T(string)"/> when they are built
/// and are rebuilt on <see cref="Changed"/>. Numbers, temperatures and dates follow the language's culture.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static readonly (string Code, string Name, string Culture)[] Languages =
    {
        ("pt-BR", "Português (Brasil)", "pt-BR"), ("en", "English", "en-US"), ("es", "Español", "es-ES"),
        ("fr", "Français", "fr-FR"), ("de", "Deutsch", "de-DE"), ("zh-Hans", "简体中文", "zh-CN"),
    };

    public static readonly Loc Instance = new();
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new();
    private static string _code = "pt-BR";

    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>Raised after the language changed (on the thread that changed it).</summary>
    public static event Action? Changed;

    public static string Code => _code;
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>The table of a language (loaded once). Missing resource = empty table (the self-test fails on it).</summary>
    public static IReadOnlyDictionary<string, string> Table(string code)
    {
        lock (Tables)
        {
            if (Tables.TryGetValue(code, out var t)) return t;
            t = new Dictionary<string, string>();
            try
            {
                using var s = typeof(Loc).Assembly.GetManifestResourceStream($"PredatorForge.Lang.{code}.json");
                if (s != null) t = JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? t;
            }
            catch { }
            return Tables[code] = t;
        }
    }

    /// <summary>The supported language for a Windows culture (zh-CN, zh-Hans-* and zh-SG all give zh-Hans); English when it is not one of ours.</summary>
    public static string Detect(CultureInfo ui)
    {
        string name = ui.Name;
        if (name.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) return "pt-BR";
        if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return name.Contains("TW") || name.Contains("HK") || name.Contains("MO") || name.Contains("Hant") ? "en" : "zh-Hans";
        string two = ui.TwoLetterISOLanguageName;
        return Languages.Any(l => l.Code == two) ? two : "en";
    }

    /// <summary>"" or "auto" = follow Windows.</summary>
    public static void Set(string? code)
    {
        if (string.IsNullOrEmpty(code) || code == "auto") code = Detect(CultureInfo.InstalledUICulture);
        if (Languages.All(l => l.Code != code)) code = "en";
        if (code == _code && Tables.ContainsKey(code)) return;
        _code = code;
        Table(code);
        Culture = CultureInfo.GetCultureInfo(Languages.First(l => l.Code == code).Culture);
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        System.Threading.Thread.CurrentThread.CurrentCulture = Culture;
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]"));
        Changed?.Invoke();
    }

    /// <summary>The text for a key in the current language; falls back to English, then Portuguese, then the key itself.</summary>
    public static string T(string key)
    {
        if (Table(_code).TryGetValue(key, out var v) && v.Length > 0) return v;
        if (Table("en").TryGetValue(key, out v) && v.Length > 0) return v;
        if (Table("pt-BR").TryGetValue(key, out v) && v.Length > 0) return v;
        return key;
    }

    /// <summary>With placeholders {0}, {1}... formatted by the language's culture (decimal comma, thousands separator).</summary>
    public static string T(string key, params object[] args) => string.Format(Culture, T(key), args);

    /// <summary>For the XAML binding.</summary>
    public string this[string key] => T(key);
}

/// <summary>{local:T some.key}: a text that follows the language live.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TExtension : MarkupExtension
{
    public string Key { get; set; } = "";
    public TExtension() { }
    public TExtension(string key) { Key = key; }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var b = new System.Windows.Data.Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
        return b.ProvideValue(serviceProvider);
    }
}

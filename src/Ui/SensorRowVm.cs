using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;

namespace PredatorForge;

/// <summary>
/// Lightweight observable row for the virtualized Sensors instrument table.
/// Supports in-place updates of Value / Min / Max / ValueBrush without destroying WPF visuals.
/// </summary>
public sealed class SensorRowVm : INotifyPropertyChanged
{
    private string _value = "";
    private string _min = "";
    private string _max = "";
    private Brush _valueBrush;

    public string Key { get; }
    public string Name { get; }
    public string Category { get; }
    public bool IsHeader { get; }
    public string GroupKey { get; }
    public string Chevron { get; }
    public string CountBadge { get; }

    public Visibility HeaderVisibility => IsHeader ? Visibility.Visible : Visibility.Collapsed;
    public Visibility DataVisibility => IsHeader ? Visibility.Collapsed : Visibility.Visible;

    public string Value { get => _value; set { if (_value != value) { _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); } } }
    public string Min { get => _min; set { if (_min != value) { _min = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Min))); } } }
    public string Max { get => _max; set { if (_max != value) { _max = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Max))); } } }
    public Brush ValueBrush { get => _valueBrush; set { if (!ReferenceEquals(_valueBrush, value)) { _valueBrush = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ValueBrush))); } } }

    public event PropertyChangedEventHandler? PropertyChanged;

    private static readonly Brush DefaultFg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xEC, 0xE6, 0xDA));
    private static readonly Brush[] HeatBrushes =
    {
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xB9, 0xC4, 0xCC)),
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE8, 0xB9, 0x31)),
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF2, 0x54, 0x2D)),
        new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0x6B, 0x5A)),
    };

    static SensorRowVm()
    {
        DefaultFg.Freeze();
        foreach (var b in HeatBrushes) b.Freeze();
    }

    public static Brush BrushForTemp(float? tempC) => tempC is float t ? HeatBrushes[LiveMotion.HeatBand(t)] : DefaultFg;

    public SensorRowVm(string key, string name, string category, bool isHeader, string value = "", string min = "", string max = "", float? tempC = null, string groupKey = "", bool expanded = true, int childCount = 0)
    {
        Key = key; Name = name; Category = category; IsHeader = isHeader;
        GroupKey = groupKey;
        Chevron = expanded ? "v" : ">";
        CountBadge = childCount > 0 ? $"{childCount}" : "";
        _value = value; _min = min; _max = max;
        _valueBrush = BrushForTemp(tempC);
    }
}

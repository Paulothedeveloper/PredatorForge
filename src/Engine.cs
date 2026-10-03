namespace PredatorForge;

/// <summary>Live snapshot for the UI.</summary>
public record Snapshot(
    int CpuTemp, int GpuTemp, int CpuFan, int GpuFan,
    AcerWmi.Profile Profile, AcerWmi.FanMode CpuFanMode, AcerWmi.FanMode GpuFanMode,
    IReadOnlyList<AcerWmi.Profile> Supported, bool BrainOn, string Status);

/// <summary>
/// Single owner of all hardware objects + the poll loop. UI binds to <see cref="Latest"/>
/// and subscribes to <see cref="Updated"/>. Every write routes through SafetyGuard.
/// </summary>
public sealed class Engine : IDisposable
{
    private readonly AcerWmi _wmi;
    private readonly Sensors _sensors;
    private readonly SafetyGuard _guard;
    private readonly ThermalBrain _brain;
    private readonly System.Timers.Timer _poll;

    public Snapshot Latest { get; private set; }
    public event Action<Snapshot>? Updated;

    public Engine()
    {
        _wmi = new AcerWmi();
        _sensors = new Sensors();
        _guard = new SafetyGuard(_wmi, _sensors);
        _brain = new ThermalBrain(_guard);
        Latest = Read();
        _poll = new System.Timers.Timer(1500) { AutoReset = true };
        _poll.Elapsed += (_, _) => { try { Latest = Read(); Updated?.Invoke(Latest); } catch { } };
    }

    public void Start() { _guard.Start(); _poll.Start(); }

    public IReadOnlyList<AcerWmi.Profile> Supported => _wmi.SupportedProfiles();

    private Snapshot Read()
    {
        var (c, g) = _wmi.GetFanBehavior();
        return new Snapshot(
            _wmi.CpuTempC, _wmi.GpuTempC, _wmi.CpuFanRpm, _wmi.GpuFanRpm,
            _wmi.GetProfile(), c, g, _wmi.SupportedProfiles(),
            _brainOn, _brainOn ? "Auto (app-aware)" : "Manual");
    }

    // ---- control (UI calls these) ----
    public void SetProfile(AcerWmi.Profile p) { _guard.SetProfile(p); Refresh(); }
    public void SetFans(AcerWmi.FanMode m) { _guard.SetFanBehavior(m, m); Refresh(); }
    public void SetFanSpeed(uint fanId, int pct) { _guard.SetFanSpeed(fanId, pct); Refresh(); }

    private bool _brainOn;
    public void SetBrain(bool on)
    {
        _brainOn = on;
        if (on) _brain.Start(); else _brain.Stop();
        Refresh();
    }

    private void Refresh() { try { Latest = Read(); Updated?.Invoke(Latest); } catch { } }

    public void Dispose()
    {
        _poll.Dispose();
        _brain.Dispose();
        _guard.Dispose();
        _sensors.Dispose();
        _wmi.Dispose();
    }
}

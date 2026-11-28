using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PredatorForge;

public readonly record struct FpsSnapshot(
    int Fps,
    int OnePercentLow,
    double FrametimeMs,
    double[] HistoryMs,
    string ProcessName,
    bool Active,
    bool Recording = false,
    double RecordingSec = 0);

public readonly record struct BenchmarkResult(
    string ProcessName,
    double DurationSec,
    int FrameCount,
    int AvgFps,
    int OnePctLow,
    int PointOnePctLow,
    double AvgMs,
    double P99Ms,
    string CsvPath);

/// <summary>
/// Pure FPS / Frametime / 1% Low / 0.1% Low statistics calculator (tested deterministically by --selftest).
/// </summary>
public static class FpsStats
{
    public static (int fps, int onePctLow, double avgMs) Compute(ReadOnlySpan<double> intervalsMs)
    {
        var r = ComputeFull(intervalsMs);
        return (r.avgFps, r.low1, r.avgMs);
    }

    public static (int avgFps, int low1, int low01, double avgMs, double p99Ms) ComputeFull(ReadOnlySpan<double> intervalsMs)
    {
        if (intervalsMs.Length == 0) return (0, 0, 0, 0, 0);
        double sum = 0;
        var valid = new List<double>(intervalsMs.Length);
        for (int i = 0; i < intervalsMs.Length; i++)
        {
            double v = intervalsMs[i];
            if (v is > 0.2 and < 2000.0) { sum += v; valid.Add(v); }
        }
        if (valid.Count == 0) return (0, 0, 0, 0, 0);
        double avg = sum / valid.Count;
        int fps = (int)Math.Clamp(Math.Round(1000.0 / avg), 0, 9999);
        valid.Sort();
        // 1% Low = 1000 / p99 frametime; 0.1% Low = 1000 / p99.9 frametime (CapFrameX / RTSS definition)
        int p99Idx = Math.Clamp((int)Math.Ceiling(valid.Count * 0.99) - 1, 0, valid.Count - 1);
        int p999Idx = Math.Clamp((int)Math.Ceiling(valid.Count * 0.999) - 1, 0, valid.Count - 1);
        double p99Ms = valid[p99Idx];
        double p999Ms = valid[p999Idx];
        int low1 = (int)Math.Clamp(Math.Round(1000.0 / p99Ms), 0, fps);
        int low01 = (int)Math.Clamp(Math.Round(1000.0 / p999Ms), 0, low1);
        return (fps, low1, low01, Math.Round(avg, 1), Math.Round(p99Ms, 1));
    }
}

/// <summary>
/// Anti-cheat-safe real-time FPS &amp; Frametime monitor using Windows Kernel ETW (Microsoft-Windows-DXGI Present_Start).
/// Zero DLL injection, zero hooking of game processes (same technique as Intel PresentMon / CapFrameX / NVIDIA FrameView).
/// Requires Administrator privileges (which PredatorForge already holds); degrades gracefully when unavailable.
/// </summary>
public sealed class FpsMonitor : IDisposable
{
    private const string SessionName = "PredatorForge_DXGI_FPS";
    private static readonly Guid DxgiProvider = new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");
    private const ushort DxgiPresentStartEventId = 42;
    private const uint ProcessTraceModeRealTime = 0x00000100;
    private const uint ProcessTraceModeEventRecord = 0x10000000;
    private const uint EventControlCodeEnableProvider = 1;
    private const uint EventTraceControlStop = 1;
    private const uint WnodeFlagTracedGuid = 0x00020000;
    private const uint EventTraceRealTimeMode = 0x00000100;

    private readonly object _gate = new();
    private readonly double[] _ring = new double[120];
    private readonly List<double> _recFrames = new();
    private bool _recording;
    private long _recStartTicks;
    private string _recProcess = "";
    private int _ringPos, _ringCount;
    private long _lastFrameTicks;
    private uint _trackedPid;
    private string _trackedName = "";
    private ulong _sessionHandle;
    private ulong _traceHandle = ulong.MaxValue;
    private Thread? _worker;
    private EventRecordCallback? _callbackPin;
    private volatile bool _running;
    private readonly uint _selfPid = (uint)Environment.ProcessId;

    public bool Running => _running;
    public bool IsRecording { get { lock (_gate) return _recording; } }

    public static string BenchmarksDir => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PredatorForge", "Benchmarks");

    public void StartRecording()
    {
        if (!_running) Start();
        lock (_gate)
        {
            _recFrames.Clear();
            _recording = true;
            _recStartTicks = Stopwatch.GetTimestamp();
            _recProcess = _trackedName;
        }
    }

    public BenchmarkResult? StopRecordingAndSave()
    {
        double[] frames;
        double durSec;
        string proc;
        lock (_gate)
        {
            if (!_recording) return null;
            _recording = false;
            durSec = Math.Max(0.1, (Stopwatch.GetTimestamp() - _recStartTicks) / (double)Stopwatch.Frequency);
            frames = _recFrames.ToArray();
            proc = string.IsNullOrWhiteSpace(_recProcess) ? _trackedName : _recProcess;
            _recFrames.Clear();
        }
        var (avgFps, low1, low01, avgMs, p99Ms) = FpsStats.ComputeFull(frames);
        string csvPath = "";
        try
        {
            System.IO.Directory.CreateDirectory(BenchmarksDir);
            string safeProc = string.IsNullOrWhiteSpace(proc) ? "sessao" : new string(proc.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray());
            if (safeProc.Length == 0) safeProc = "sessao";
            csvPath = System.IO.Path.Combine(BenchmarksDir, $"benchmark-{safeProc}-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"# PredatorForge FPS Benchmark;{proc};DurationSec={durSec:0.1};Frames={frames.Length};AvgFPS={avgFps};1%Low={low1};0.1%Low={low01};AvgMs={avgMs:0.1};P99Ms={p99Ms:0.1}");
            sb.AppendLine("Frame;FrametimeMs;InstantFPS");
            for (int i = 0; i < frames.Length; i++)
                sb.AppendLine($"{i + 1};{frames[i]:0.3};{(1000.0 / Math.Max(0.1, frames[i])):0.1}");
            System.IO.File.WriteAllText(csvPath, sb.ToString(), System.Text.Encoding.UTF8);
        }
        catch { }
        return new BenchmarkResult(proc, Math.Round(durSec, 1), frames.Length, avgFps, low1, low01, avgMs, p99Ms, csvPath);
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        _worker = new Thread(RunEtwLoop) { IsBackground = true, Name = "PredatorForge.FpsEtw" };
        _worker.Start();
    }

    public FpsSnapshot ReadSnapshot()
    {
        long now = Stopwatch.GetTimestamp();
        uint fgPid = GetForegroundPid();
        lock (_gate)
        {
            if (fgPid != 0 && fgPid != _selfPid && fgPid != _trackedPid)
            {
                _trackedPid = fgPid;
                _trackedName = TryGetProcessName(fgPid);
                _ringPos = 0; _ringCount = 0; _lastFrameTicks = 0;
            }
            double recSec = _recording ? (now - _recStartTicks) / (double)Stopwatch.Frequency : 0;
            double sinceLastSec = _lastFrameTicks == 0 ? 99 : (now - _lastFrameTicks) / (double)Stopwatch.Frequency;
            if (sinceLastSec > 1.5 || _ringCount < 2)
                return new FpsSnapshot(0, 0, 0, Array.Empty<double>(), _trackedName, false, _recording, recSec);

            int n = Math.Min(_ringCount, _ring.Length);
            var ordered = new double[n];
            int start = (_ringPos - n + _ring.Length) % _ring.Length;
            for (int i = 0; i < n; i++) ordered[i] = _ring[(start + i) % _ring.Length];

            var (fps, low1, avgMs) = FpsStats.Compute(ordered);
            int histLen = Math.Min(48, ordered.Length);
            var hist = new double[histLen];
            Array.Copy(ordered, ordered.Length - histLen, hist, 0, histLen);
            return new FpsSnapshot(fps, low1, avgMs, hist, _trackedName, fps > 0, _recording, recSec);
        }
    }

    private void RunEtwLoop()
    {
        try
        {
            StopStaleSession();
            int propsSize = Marshal.SizeOf<EventTraceProperties>() + (SessionName.Length + 1) * 2 + 64;
            IntPtr propsPtr = Marshal.AllocHGlobal(propsSize);
            try
            {
                ZeroMemory(propsPtr, propsSize);
                var props = new EventTraceProperties
                {
                    BufferSize = (uint)propsSize,
                    Flags = WnodeFlagTracedGuid,
                    ClientContext = 1, // QPC
                    LogFileMode = EventTraceRealTimeMode,
                    LoggerNameOffset = (uint)Marshal.SizeOf<EventTraceProperties>(),
                };
                Marshal.StructureToPtr(props, propsPtr, false);
                uint err = StartTraceW(out _sessionHandle, SessionName, propsPtr);
                if (err != 0) { _running = false; return; }
                Guid prov = DxgiProvider;
                EnableTraceEx2(_sessionHandle, ref prov, EventControlCodeEnableProvider, 4, 0, 0, 0, IntPtr.Zero);
            }
            finally { Marshal.FreeHGlobal(propsPtr); }

            _callbackPin = OnEventRecord;
            var log = new EventTraceLogfile
            {
                LoggerName = SessionName,
                ProcessTraceMode = ProcessTraceModeRealTime | ProcessTraceModeEventRecord,
                EventRecordCallback = _callbackPin,
            };
            _traceHandle = OpenTraceW(ref log);
            if (_traceHandle == ulong.MaxValue) { _running = false; return; }
            ulong[] handles = { _traceHandle };
            ProcessTrace(handles, 1, IntPtr.Zero, IntPtr.Zero);
        }
        catch { }
        finally { _running = false; }
    }

    private void OnEventRecord(IntPtr recordPtr)
    {
        if (!_running || recordPtr == IntPtr.Zero) return;
        ushort eventId = (ushort)Marshal.ReadInt16(recordPtr, 36); // EventHeader.EventDescriptor.Id
        if (eventId != DxgiPresentStartEventId) return;
        uint pid = (uint)Marshal.ReadInt32(recordPtr, 8); // EventHeader.ProcessId
        if (pid == _selfPid) return;

        long now = Stopwatch.GetTimestamp();
        lock (_gate)
        {
            if (_trackedPid != 0 && pid != _trackedPid) return;
            if (_trackedPid == 0) { _trackedPid = pid; _trackedName = TryGetProcessName(pid); }
            if (_lastFrameTicks != 0)
            {
                double dtMs = (now - _lastFrameTicks) * 1000.0 / Stopwatch.Frequency;
                if (dtMs is > 0.2 and < 1500.0)
                {
                    _ring[_ringPos] = dtMs;
                    _ringPos = (_ringPos + 1) % _ring.Length;
                    if (_ringCount < _ring.Length) _ringCount++;
                    if (_recording && _recFrames.Count < 180000)
                    {
                        _recFrames.Add(dtMs);
                        if (string.IsNullOrEmpty(_recProcess)) _recProcess = _trackedName;
                    }
                }
            }
            _lastFrameTicks = now;
        }
    }

    private static void StopStaleSession()
    {
        int propsSize = Marshal.SizeOf<EventTraceProperties>() + (SessionName.Length + 1) * 2 + 64;
        IntPtr propsPtr = Marshal.AllocHGlobal(propsSize);
        try
        {
            ZeroMemory(propsPtr, propsSize);
            Marshal.WriteInt32(propsPtr, 0, propsSize);
            Marshal.WriteInt32(propsPtr, Marshal.OffsetOf<EventTraceProperties>(nameof(EventTraceProperties.LoggerNameOffset)).ToInt32(), Marshal.SizeOf<EventTraceProperties>());
            ControlTraceW(0, SessionName, propsPtr, EventTraceControlStop);
        }
        catch { }
        finally { Marshal.FreeHGlobal(propsPtr); }
    }

    private static uint GetForegroundPid()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return 0;
        GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    private static string TryGetProcessName(uint pid)
    {
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return ""; }
    }

    private static void ZeroMemory(IntPtr ptr, int size)
    {
        var zeros = new byte[size];
        Marshal.Copy(zeros, 0, ptr, size);
    }

    public void Dispose()
    {
        _running = false;
        try { if (_traceHandle != ulong.MaxValue) { CloseTrace(_traceHandle); _traceHandle = ulong.MaxValue; } } catch { }
        try { StopStaleSession(); _sessionHandle = 0; } catch { }
    }

    private delegate void EventRecordCallback(IntPtr eventRecord);

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTraceProperties
    {
        public uint BufferSize;
        public uint ProviderId;
        public ulong HistoricalContext;
        public long TimeStamp;
        public Guid Guid;
        public uint ClientContext;
        public uint Flags;
        public uint BufferSizeKb;
        public uint MinimumBuffers;
        public uint MaximumBuffers;
        public uint MaximumFileSize;
        public uint LogFileMode;
        public uint FlushTimer;
        public uint EnableFlags;
        public int AgeLimit;
        public uint NumberOfBuffers;
        public uint FreeBuffers;
        public uint EventsLost;
        public uint BuffersWritten;
        public uint LogBuffersLost;
        public uint RealTimeBuffersLost;
        public IntPtr LoggerThreadId;
        public uint LogFileNameOffset;
        public uint LoggerNameOffset;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct EventTraceLogfile
    {
        public string? LogFileName;
        public string? LoggerName;
        public long CurrentTime;
        public uint BuffersRead;
        public uint ProcessTraceMode;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 120)]
        public byte[] CurrentEvent;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 176)]
        public byte[] LogfileHeader;
        public IntPtr BufferCallback;
        public uint BufferSize;
        public uint Filled;
        public uint EventsLost;
        public EventRecordCallback? EventRecordCallback;
        public uint IsKernelTrace;
        public IntPtr Context;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern uint StartTraceW(out ulong sessionHandle, string sessionName, IntPtr properties);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ControlTraceW(ulong sessionHandle, string sessionName, IntPtr properties, uint controlCode);
    [DllImport("advapi32.dll")]
    private static extern uint EnableTraceEx2(ulong traceHandle, ref Guid providerId, uint controlCode, byte level, ulong matchAnyKeyword, ulong matchAllKeyword, uint timeout, IntPtr enableParameters);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    private static extern ulong OpenTraceW(ref EventTraceLogfile logfile);
    [DllImport("advapi32.dll")]
    private static extern uint ProcessTrace(ulong[] handleArray, uint handleCount, IntPtr startTime, IntPtr endTime);
    [DllImport("advapi32.dll")]
    private static extern uint CloseTrace(ulong traceHandle);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
}

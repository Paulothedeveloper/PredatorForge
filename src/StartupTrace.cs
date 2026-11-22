using System.Diagnostics;
using System.IO;

namespace PredatorForge;

/// <summary>
/// Startup timing, written to %TEMP%\predatorforge-startup.txt only when the environment variable PF_TRACE is set (no cost otherwise).
/// Each line: ms since the process started, ms since the previous mark, the thread, the step. A watchdog on the UI thread's
/// dispatcher logs every stall longer than 100 ms, which is what "the window does not answer" is made of.
/// </summary>
public static class StartupTrace
{
    private static readonly bool On = Environment.GetEnvironmentVariable("PF_TRACE") != null;
    private static readonly string Path_ = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"predatorforge-startup-{Environment.ProcessId}.txt");
    private static readonly object Gate = new();
    private static double _last;

    private static double Now() => (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;

    public static void Mark(string step)
    {
        if (!On) return;
        lock (Gate)
        {
            double t = Now();
            File.AppendAllText(Path_, $"{t,8:0} ms  +{t - _last,6:0}  t{Environment.CurrentManagedThreadId,-3} {step}\n");
            _last = t;
        }
    }

    public static void Begin() { if (On) { try { File.WriteAllText(Path_, $"startup trace {DateTime.Now:o}\n"); } catch { } } }

    /// <summary>Logs every gap between two ticks of a 20 ms UI timer that is longer than 100 ms (the UI thread was busy).</summary>
    public static void WatchUiThread()
    {
        if (!On) return;
        var sw = Stopwatch.StartNew(); double last = 0;
        var timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += (_, _) =>
        {
            double now = sw.Elapsed.TotalMilliseconds;
            if (now - last > 100) Mark($"UI THREAD BLOCKED {now - last:0} ms");
            last = now;
        };
        timer.Start();

        // Which dispatcher operation (by its callback) kept the thread: logged when it ran for more than 60 ms.
        var d = System.Windows.Application.Current.Dispatcher;
        var started = new Stopwatch();
        d.Hooks.OperationStarted += (_, _) => started.Restart();
        d.Hooks.OperationCompleted += (_, e) =>
        {
            if (started.ElapsedMilliseconds < 60) return;
            string what = "?";
            try
            {
                var f = typeof(System.Windows.Threading.DispatcherOperation).GetField("_method", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f?.GetValue(e.Operation) is Delegate del) what = del.Method.DeclaringType?.Name + "." + del.Method.Name;
            }
            catch { }
            Mark($"dispatcher op {started.ElapsedMilliseconds} ms  prio={e.Operation.Priority}  {what}");
        };
    }
}

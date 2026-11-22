using System.Diagnostics;

namespace PredatorForge;

/// <summary>
/// Second process that outlives a forced kill of the app. It waits for the owner to exit; if the
/// owner did not record a clean exit and left the fans on Custom or Turbo, it hands them back to
/// firmware Auto.
/// ponytail: same exe with --guard, no service to install. A kill of the whole process tree takes
/// the guard down too; RecoverOnStart covers that on the next launch.
/// </summary>
public static class ExternalGuard
{
    public static void Spawn()
    {
        try
        {
            var exe = Process.GetCurrentProcess().MainModule!.FileName;
            Process.Start(new ProcessStartInfo(exe, $"--guard {Environment.ProcessId}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            })?.Dispose();
        }
        catch { /* the in-process release and RecoverOnStart still apply */ }
    }

    public static void Run(int ownerPid)
    {
        try { using var owner = Process.GetProcessById(ownerPid); owner.WaitForExit(); }
        catch (ArgumentException) { /* already gone */ }
        catch { return; }

        // An unreadable prefs.json yields default settings (CleanExit=true) that can never be saved,
        // so the flag cannot vouch for a clean exit: fall through and check the fans.
        var prefs = Settings.Load();
        if (prefs.CleanExit && prefs.LoadProblem == null) return;   // the app released the fans itself

        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                using var wmi = new AcerWmi();
                var (cpu, gpu) = wmi.GetFanBehavior();
                // Custom has nobody supervising it; a safety Turbo would otherwise roar until the next
                // launch. Firmware Auto is the neutral state for both.
                if (cpu != AcerWmi.FanMode.Auto || gpu != AcerWmi.FanMode.Auto)
                    wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
                return;
            }
            catch { Thread.Sleep(1000); }
        }
    }
}

using System.Diagnostics;

namespace PredatorForge;

/// <summary>
/// "Open with Windows" via a scheduled task with highest privileges — the right way for an
/// elevated app (a Run-key entry would pop UAC every login). Requires admin (we already are).
/// </summary>
public static class Autostart
{
    private const string TaskName = "PredatorForge";

    private static int Run(params string[] args)
    {
        var psi = new ProcessStartInfo("schtasks")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        return p.ExitCode;
    }

    public static bool IsEnabled() => Run("/query", "/tn", TaskName) == 0;

    public static void Enable()
    {
        var exe = Process.GetCurrentProcess().MainModule!.FileName;
        // start hidden in the tray on boot (don't pop the window every login)
        Run("/create", "/tn", TaskName, "/tr", $"\"{exe}\" --minimized", "/sc", "onlogon", "/rl", "highest", "/f");
    }

    public static void Disable() => Run("/delete", "/tn", TaskName, "/f");
}

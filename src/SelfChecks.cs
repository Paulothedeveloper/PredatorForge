using System.IO;
using System.Reflection;
using NAudio.Wave;

namespace PredatorForge;

/// <summary>
/// Checks of the logic that decides what happens on exit and with the saved data. No hardware is touched.
/// Run by --selftest. Each check names the failure it guards against.
/// </summary>
public static class SelfChecks
{
    public static void Run(Action<string, bool> chk)
    {
        StopDoesNotWaitForeverOnAStuckTick(chk);
        SettingsSurviveAnUnreadableFile(chk);
        SettingsSaveSurvivesConcurrentListEdits(chk);
        StreamerStopWaitsForTheFrameInFlight(chk);
        StreamerPlayDoesNotDeadlockWithTheUiThread(chk);
        AudioFormatMustBeFloat(chk);
    }

    private static bool Within(int ms, Action a)
    {
        var t = Task.Run(a);
        return t.Wait(ms);
    }

    /// <summary>A firmware call that hangs holds the controller's lock: leaving the app must still reach the hand-back to Auto.</summary>
    private static void StopDoesNotWaitForeverOnAStuckTick(Action<string, bool> chk)
    {
        var c = new FanCurveController(null!, null!) { StopWaitMs = 200 };
        var sync = typeof(FanCurveController).GetField("_sync", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(c)!;
        var held = new ManualResetEventSlim(); var release = new ManualResetEventSlim();
        var holder = Task.Run(() => { lock (sync) { held.Set(); release.Wait(); } });
        held.Wait();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        bool returned = Within(3000, c.Stop);
        watch.Stop();
        chk("Stop da curva volta com um tick preso no firmware (sem travar a saida)", returned && watch.ElapsedMilliseconds < 1500);
        release.Set(); holder.Wait(2000);
        chk("Stop da curva marca como parada mesmo sem pegar o lock", !c.Running);
    }

    private static string TempFile(string name) => Path.Combine(Path.GetTempPath(), "predatorforge-selfcheck", Guid.NewGuid().ToString("N")[..8], name);

    /// <summary>A prefs.json that cannot be read must stay on disk as it is: the next Save used to overwrite it with defaults and lose every preset.</summary>
    private static void SettingsSurviveAnUnreadableFile(Action<string, bool> chk)
    {
        var path = TempFile("prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        const string damaged = "{ \"LightPresets\": [ { \"Name\": \"meu\" ";   // cut off in the middle
        File.WriteAllText(path, damaged);
        var s = Settings.LoadFrom(path);
        bool saved = s.Save();
        chk("prefs.json ilegivel nao e sobrescrito pelos padroes", File.ReadAllText(path) == damaged && !saved);
        chk("a falha de leitura fica dita (para a tela mostrar)", !string.IsNullOrEmpty(s.LoadProblem));

        var good = TempFile("prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(good)!);
        var a = Settings.LoadFrom(good);                        // no file yet: first run
        a.FanProfile = "X";
        chk("primeira execucao (sem arquivo) grava normalmente", a.Save() && Settings.LoadFrom(good).FanProfile == "X");
    }

    /// <summary>Lists edited on the UI thread while another thread saves used to throw "Collection was modified", swallowed, and the save was lost.</summary>
    private static void SettingsSaveSurvivesConcurrentListEdits(Action<string, bool> chk)
    {
        var path = TempFile("prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var s = Settings.LoadFrom(path);
        int failedSaves = 0; bool stop = false;
        var editor = Task.Run(() =>
        {
            for (int i = 0; i < 6000 && !stop; i++)
                s.Edit(x => { x.LightPresets.Add(new LightPreset { Name = "p" + i }); if (x.LightPresets.Count > 300) x.LightPresets.RemoveAt(0); });
        });
        var saver = Task.Run(() => { for (int i = 0; i < 300; i++) if (!s.Save()) Interlocked.Increment(ref failedSaves); });
        saver.Wait(20000); stop = true; editor.Wait(5000);
        chk("salvar enquanto outra thread mexe nas listas nunca falha", failedSaves == 0);
        chk("o arquivo final e um JSON valido", Settings.LoadFrom(path).LoadProblem == null);
    }

    private static Rgb[] Zone(byte v) => new[] { new Rgb(v, 0, 0), new Rgb(v, 0, 0), new Rgb(v, 0, 0), new Rgb(v, 0, 0) };

    /// <summary>After Stop returns, nothing may still be on its way to the keyboard: a late frame would overwrite the static colours just confirmed.</summary>
    private static void StreamerStopWaitsForTheFrameInFlight(Action<string, bool> chk)
    {
        int inFlight = 0, writes = 0;
        var started = new ManualResetEventSlim();
        var streamer = new ZoneStreamer(_ =>
        {
            Interlocked.Increment(ref inFlight); started.Set();
            Thread.Sleep(450);
            Interlocked.Increment(ref writes); Interlocked.Decrement(ref inFlight);
            return true;
        });
        streamer.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings());
        bool first = started.Wait(3000);
        streamer.Stop();
        int atStop = Volatile.Read(ref inFlight), writesAtStop = Volatile.Read(ref writes);
        Thread.Sleep(800);
        chk("Stop do streamer espera o quadro em voo", first && atStop == 0);
        chk("depois do Stop nenhum quadro novo e enviado", Volatile.Read(ref writes) == writesAtStop);
        streamer.Dispose();
    }

    /// <summary>
    /// Play used to hold the streamer's lock while asking the UI thread to install the keyboard hook; if the UI thread was at the
    /// same moment waiting for that lock (leaving the app), both waited for ever and the fans were never handed back.
    /// Here the UI thread (this one) is not pumping messages, which is the worst case.
    /// </summary>
    private static void StreamerPlayDoesNotDeadlockWithTheUiThread(Action<string, bool> chk)
    {
        if (System.Windows.Application.Current == null) { chk("Play x UI thread (sem Application: nao aplicavel)", true); return; }
        var streamer = new ZoneStreamer(null);
        var play = Task.Run(() => streamer.Play(ZoneFx.Create("nitro-type-flash")!, null, new FxSettings()));
        Thread.Sleep(300);   // Play is now asking the UI thread (this one) to run something
        var watchdog = new System.Threading.Timer(_ =>
        {
            chk("Play do streamer nao trava a saida (deadlock com a thread da tela)", false);
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "predatorforge-selftest.txt"), "DEADLOCK: Play x UI\n");
            Environment.Exit(1);
        }, null, 8000, Timeout.Infinite);
        streamer.Stop();      // the UI thread asks for the streamer's lock, exactly what Dispose does on exit
        watchdog.Dispose();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);   // let the queued hook install run
        play.Wait(3000);
        streamer.Stop();
        streamer.Dispose();
        chk("Play do streamer nao trava a saida (deadlock com a thread da tela)", true);
    }

    private static void AudioFormatMustBeFloat(Action<string, bool> chk)
    {
        chk("formato float 32 bits e aceito", LoopbackBands.IsFloat(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)));
        chk("formato float extensivel e aceito", LoopbackBands.IsFloat(new WaveFormatExtensible(48000, 32, 2)));
        chk("inteiro de 32 bits e recusado (decodificaria como lixo)", !LoopbackBands.IsFloat(new WaveFormat(48000, 32, 2)));
        chk("inteiro de 16 bits e recusado", !LoopbackBands.IsFloat(new WaveFormat(48000, 16, 2)));
    }
}

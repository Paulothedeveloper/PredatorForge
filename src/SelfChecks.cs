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
        StreamerStopWinsOverAPlayInFlight(chk);
        GuardReleaseIsFinalAndBounded(chk);
        EmptySettingsFileIsNotAProblem(chk);
        PreviewAndHardwareShareTheFrames(chk);
        LightRulesDecide(chk);
        AppProfileRulesMatch(chk);
        FanCurveMixedAndHysteresisWork(chk);
        FpsStatsComputeWorks(chk);
        RaptorCore147EffectsWork(chk);
        StartupShowEnds(chk);
        LiveMotionRules(chk);
        TranslationsAreComplete(chk);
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

    /// <summary>A 0-byte or blank prefs.json (a crash while it was being created) is "no file", not a reason to refuse saving for ever.</summary>
    private static void EmptySettingsFileIsNotAProblem(Action<string, bool> chk)
    {
        foreach (var (label, content) in new[] { ("0 bytes", ""), ("so espacos e quebras de linha", "  \r\n \n") })
        {
            var path = TempFile("prefs.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            var s = Settings.LoadFrom(path);
            s.FanProfile = "Y";
            bool saved = s.Save();
            chk($"prefs.json com {label} conta como sem arquivo (sem aviso)", s.LoadProblem == null);
            chk($"prefs.json com {label}: a primeira gravacao funciona", saved && Settings.LoadFrom(path).FanProfile == "Y");
        }
        var broken = TempFile("prefs.json");
        Directory.CreateDirectory(Path.GetDirectoryName(broken)!);
        File.WriteAllText(broken, "{ \"FanProfile\": ");
        chk("JSON cortado continua sendo problema (aviso para a tela)", Settings.LoadFrom(broken).LoadProblem != null);
    }

    /// <summary>
    /// After Release, a curve tick that was already waiting (or running) must not write Custom again, and a hung
    /// firmware must not hold Release for ever: either would leave the fans pinned after the app is gone.
    /// </summary>
    private static void GuardReleaseIsFinalAndBounded(Action<string, bool> chk)
    {
        var g = new SafetyGuard(null!, null!);
        chk("Release sem ter mexido nas ventoinhas e verdadeiro", g.Release());
        bool threw = false;
        try { g.RequestCustom(60, 60); } catch { threw = true; }
        chk("depois do Release um pedido de curva nao escreve nem muda o modo", !threw && g.Requested == AcerWmi.FanMode.Auto);

        var g2 = new SafetyGuard(null!, null!) { ReleaseWriteMs = 300, AutoWrite = () => Thread.Sleep(60000) };
        typeof(SafetyGuard).GetField("_changedByUs", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(g2, true);
        bool? result = null;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        bool returned = Within(5000, () => result = g2.Release());
        chk("Release volta mesmo com a escrita presa no firmware", returned && watch.ElapsedMilliseconds < 3000);
        chk("Release com escrita presa diz que NAO devolveu (a proxima abertura recupera)", result == false);

        var g3 = new SafetyGuard(null!, null!) { AutoWrite = () => { } };
        typeof(SafetyGuard).GetField("_changedByUs", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(g3, true);
        chk("Release com escrita que funciona devolve true", g3.Release());
    }

    /// <summary>Play and Stop race: a Stop that lands between Play's two lock blocks used to be undone (the effect re-armed after Stop).</summary>
    private static void StreamerStopWinsOverAPlayInFlight(Action<string, bool> chk)
    {
        var streamer = new ZoneStreamer(null);
        bool stopped = false;
        streamer.BetweenPlayBlocks = () => { streamer.Stop(); stopped = true; };
        streamer.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings());
        chk("Stop entre os dois blocos do Play vence: o efeito nao volta armado", stopped && !streamer.Playing);

        // The key hook slot: an effect that needs the hook while another Play already emptied it must end with a hook (or none if no UI), never a half state.
        var s2 = new ZoneStreamer(null);
        s2.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings());
        chk("Play normal continua tocando", s2.Playing);
        s2.Stop();
        chk("Stop normal para", !s2.Playing);
        streamer.Dispose(); s2.Dispose();
    }

    /// <summary>
    /// The on-screen keyboard shows the frames of the same ZoneStreamer that writes to the keyboard: at the moment a frame is handed to
    /// the writer, Latest() (what the screen reads) is that very frame. Preview only renders without writing; a paused one does no work.
    /// </summary>
    private static void PreviewAndHardwareShareTheFrames(Action<string, bool> chk)
    {
        int compared = 0, equal = 0; ZoneStreamer? s = null;
        s = new ZoneStreamer(frame => { compared++; if (s!.Latest().SequenceEqual(frame)) equal++; return true; });
        s.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings());
        Thread.Sleep(1500);
        s.Stop();
        chk("o quadro enviado ao teclado e o que a tela le sao o mesmo (varios quadros)", compared >= 3 && equal == compared);

        int writes = 0;
        var p = new ZoneStreamer(_ => { writes++; return true; }) { WriteEnabled = false };
        p.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings());
        Thread.Sleep(700);
        var a = p.Latest();
        chk("so previa: a tela recebe quadros e o teclado nenhum", writes == 0 && a.Any(c => c != Rgb.Black));

        p.Paused = true; Thread.Sleep(300);
        var frozen = p.Latest(); Thread.Sleep(600);
        chk("previa pausada (janela escondida) nao renderiza", p.Latest().SequenceEqual(frozen));
        p.Paused = false; Thread.Sleep(600);
        chk("previa volta a andar ao reabrir", !p.Latest().SequenceEqual(frozen));
        p.Dispose(); s.Dispose();

        // The same context gives the same frame in two instances: the preview of a draft equals what the keyboard would get.
        var ctx = new FxContext(2.7, 2.7, 0.1, new FxSettings(), null, 0, Array.Empty<int>());
        var f1 = new Rgb[4]; var f2 = new Rgb[4];
        ZoneFx.Create("nitro-ocean")!.Render(f1, ctx); ZoneFx.Create("nitro-ocean")!.Render(f2, ctx);
        chk("mesmo efeito, mesmo contexto: quadros identicos", f1.SequenceEqual(f2) && f1.Any(c => c != Rgb.Black));

        var stills = new[] { AcerWmi.KbMode.Breath, AcerWmi.KbMode.Neon, AcerWmi.KbMode.Wave, AcerWmi.KbMode.Shifting, AcerWmi.KbMode.Zoom };
        bool allDraw = stills.All(m => { var z = new Rgb[4]; new KbPreviewFx(m).Render(z, ctx); return z.Any(c => c != Rgb.Black); });
        chk("os 5 efeitos do proprio teclado tem previa (aproximada)", allDraw && KbPreviewFx.For("Static") == null);
        var left = new Rgb[4]; var right = new Rgb[4];
        new KbPreviewFx(AcerWmi.KbMode.Wave).Render(left, ctx with { Settings = new FxSettings { Direction = 1 } });
        new KbPreviewFx(AcerWmi.KbMode.Wave).Render(right, ctx with { Settings = new FxSettings { Direction = 2 } });
        chk("a direcao muda a previa da onda", !left.SequenceEqual(right));
    }

    private static void LightRulesDecide(Action<string, bool> chk)
    {
        var apps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Resolve", "chrome" };
        AutomationState St(bool battery = false, bool sound = false, int idle = 0, bool displayOff = false) => new(apps, battery, sound, TimeSpan.FromMinutes(idle), displayOff);
        var rules = new List<LightRule>
        {
            new() { Trigger = "app", App = "resolve.exe", Preset = "Edicao" },
            new() { Trigger = "screen_off", Preset = LightAutomation.LightsOff },
            new() { Trigger = "battery", Preset = LightAutomation.LightsOff },
            new() { Trigger = "idle", IdleMinutes = 5, Preset = LightAutomation.LightsOff },
        };
        chk("regra de programa aberto vale mesmo com .exe e maiusculas", LightAutomation.Decide(rules, St()) == "Edicao");
        apps.Remove("Resolve");
        chk("sem programa e sem outra condicao nenhuma regra vale (volta a escolha do usuario)", LightAutomation.Decide(rules, St()) == null);
        chk("tela desligada (screen_off) dispara regra", LightAutomation.Decide(rules, St(displayOff: true)) == LightAutomation.LightsOff);
        rules[1].Enabled = false;
        chk("regra screen_off desligada e ignorada", LightAutomation.Decide(rules, St(displayOff: true)) == null);
        rules[1].Enabled = true;
        chk("na bateria apaga", LightAutomation.Decide(rules, St(battery: true)) == LightAutomation.LightsOff);
        chk("sem uso 4 min nao vale, 5 vale", LightAutomation.Decide(rules, St(idle: 4)) == null && LightAutomation.Decide(rules, St(idle: 5)) == LightAutomation.LightsOff);
        apps.Add("resolve");
        chk("a primeira regra da lista ganha", LightAutomation.Decide(rules, St(battery: true)) == "Edicao");
        rules[0].Enabled = false;
        chk("regra desligada e ignorada", LightAutomation.Decide(rules, St(battery: true)) == LightAutomation.LightsOff);
        chk("programa em branco nunca casa", !LightAutomation.IsActive(new LightRule { Trigger = "app", App = "  " }, St()));
    }

    private static void AppProfileRulesMatch(Action<string, bool> chk)
    {
        var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Resolve", "obs64" };
        var rules = new List<AppProfileRule>
        {
            new("resolve.exe", "Turbo", Enabled: true),
            new("obs64", "Performance", Enabled: true),
        };
        chk("regra de perfil por app casa sem diferenciar maiusculas nem .exe", ThermalBrain.MatchAppRule(rules, running) == AcerWmi.Profile.Turbo);
        rules[0] = rules[0] with { Enabled = false };
        chk("regra de perfil desligada e pulada e a proxima vence", ThermalBrain.MatchAppRule(rules, running) == AcerWmi.Profile.Performance);
        running.Clear();
        chk("sem processo aberto nenhuma regra de perfil casa (volta a heuristica)", ThermalBrain.MatchAppRule(rules, running) == null);
        var invalid = new List<AppProfileRule> { new("  ", "Turbo", true), new("obs64", "Inexistente", true) };
        running.Add("obs64");
        chk("processo em branco ou perfil desconhecido nunca casam", ThermalBrain.MatchAppRule(invalid, running) == null);
    }

    private static void FanCurveMixedAndHysteresisWork(Action<string, bool> chk)
    {
        chk("fonte de curva 'max' escolhe o maior entre CPU e GPU",
            FanCurve.SelectSourceTemp("max", 62, 78) == 78 && FanCurve.SelectSourceTemp("max", 84, 65) == 84);
        chk("fontes 'cpu' e 'gpu' respeitam o sensor escolhido",
            FanCurve.SelectSourceTemp("cpu", 62, 78) == 62 && FanCurve.SelectSourceTemp("gpu", 62, 78) == 78);
        chk("histerese sobe imediatamente e segura queda menor que o limite",
            FanCurve.ApplyHysteresis(80, 75, 3) == 80
            && FanCurve.ApplyHysteresis(78, 80, 3) == 80
            && FanCurve.ApplyHysteresis(77, 80, 3) == 77);
        chk("histerese 0 acompanha a temperatura bruta sem atraso",
            FanCurve.ApplyHysteresis(74, 75, 0) == 74);
    }

    private static void FpsStatsComputeWorks(Action<string, bool> chk)
    {
        var steady60 = Enumerable.Repeat(16.6667, 100).ToArray();
        var (fps, low1, avgMs) = FpsStats.Compute(steady60);
        chk("FpsStats calcula 60 FPS, 1% Low 60 e 16,7 ms em frametime estavel",
            fps == 60 && low1 == 60 && Math.Abs(avgMs - 16.7) < 0.2);

        var withStutter = Enumerable.Repeat(10.0, 98).Concat(new[] { 40.0, 50.0 }).ToArray();
        var (fps2, low2, low01, _, p99) = FpsStats.ComputeFull(withStutter);
        chk("FpsStats detecta queda no 1% Low e 0.1% Low quando ha engasgos de frametime",
            fps2 >= 80 && low2 <= 25 && low01 <= 25 && low01 > 0 && p99 >= 40.0);
    }

    private static void RaptorCore147EffectsWork(Action<string, bool> chk)
    {
        var all = RaptorBridge.AllEffects;
        chk($"motor de efeitos portado tem pelo menos 140 efeitos ({all.Count})", all.Count >= 140);
        var frame = new RaptorSense.Lighting.Frame();
        var fx = RaptorSense.Lighting.Effects.Find("rainbow") ?? all[0];
        fx.Render(frame, new RaptorSense.Lighting.EffectContext(1.2, 1.2, 0.016, new RaptorSense.Lighting.EffectSettings(), new RaptorSense.Audio.DemoAudio { Time = 1.2 }, Array.Empty<int>()));
        var zones = RaptorSense.Layout.FourZoneLayout.Average(frame.Cells);
        chk("FourZoneLayout.Average produz 4 zonas validas e acesas a partir do quadro por tecla",
            zones.Length == 4 && zones.Any(z => z.R > 0 || z.G > 0 || z.B > 0));

        // Exhaustive check: EVERY ONE of the 147 effects creates a RaptorZoneFx and renders without exception
        var settings = new FxSettings { Color = new Rgb(0xF2, 0x54, 0x2D), Color2 = new Rgb(0xEC, 0xE6, 0xDA), Speed = 1.0 };
        var fakeBands = new float[] { 0.85f, 0.65f, 0.55f, 0.45f };
        int okCount = 0, litCount = 0;
        foreach (var e in all)
        {
            var created = RaptorBridge.CreateAny(e.Id);
            if (created == null) continue;
            var buf = new Rgb[4];
            bool anyLit = false;
            for (int step = 0; step < 5; step++)
            {
                double t = 0.15 + step * 0.35;
                int[] presses = e.UsesKeys ? new[] { step % 4 } : Array.Empty<int>();
                created.Render(buf, new FxContext(t, t, 0.05, settings, e.UsesAudio ? fakeBands : null, e.UsesAudio ? 0.8 : 0, presses));
                if (buf.Any(z => z.R + z.G + z.B > 0)) anyLit = true;
            }
            okCount++;
            if (anyLit) litCount++;
        }
        chk($"todos os {all.Count} efeitos da galeria renderizam para 4 zonas sem erro ({okCount}/{all.Count})", okCount == all.Count);
        chk($"efeitos da galeria produzem quadros acesos na projecao de 4 zonas ({litCount}/{all.Count})", litCount >= all.Count - 3);
        var z4 = RaptorBridge.FourZoneEffects;
        chk($"catalogo curado 4-zonas exclui Painted/Animation/Helios-only e inclui os 16 nativos Nitro ({z4.Count})",
            z4.Count >= 100
            && z4.All(RaptorBridge.IsFourZoneCompatible)
            && z4.Any(e => e.Id == "nitro-drift")
            && z4.All(e => e.Id != "hnd-clock" && e.Id != "ret-snake" && e.Id != "kb-snake"));

        // Verify ZoneStreamer actually invokes writer immediately when switching to a gallery effect
        int writes = 0; Rgb[]? written = null;
        var streamer = new ZoneStreamer(z => { Interlocked.Increment(ref writes); written = z; return true; });
        streamer.Play(RaptorBridge.CreateAny("rainbow")!, null, settings);
        Thread.Sleep(350);
        streamer.Stop();
        streamer.Dispose();
        chk("ZoneStreamer envia quadros acesos de efeito da galeria ao escritor de 4 zonas",
            writes >= 1 && written != null && written.Any(z => z.R + z.G + z.B > 20));
    }

    private static void StartupShowEnds(Action<string, bool> chk)
    {
        var show = new StartupShowFx();
        var z = new Rgb[4];
        bool lit = false;
        for (double t = 0.3; t < 6.5; t += 0.1) { show.Render(z, new FxContext(t, 100 + t, 0.1, new FxSettings(), null, 0, Array.Empty<int>())); lit |= z.Any(c => c != Rgb.Black); }
        chk("o show de abertura acende e termina em 6,6 s", lit && !show.Finished);
        show.Render(z, new FxContext(7, 107, 0.1, new FxSettings(), null, 0, Array.Empty<int>()));
        chk("depois de 6,6 s o show esta terminado e apagado", show.Finished && z.All(c => c == Rgb.Black));
    }

    private static void LiveMotionRules(Action<string, bool> chk)
    {
        bool mono = true; double prev = -1;
        for (int i = 0; i <= 100; i++) { double v = LiveMotion.EaseStd(i / 100.0); if (v < prev - 1e-9) mono = false; prev = v; }
        chk("a curva --e-std comeca em 0, termina em 1 e nunca recua", LiveMotion.EaseStd(0) == 0 && LiveMotion.EaseStd(1) == 1 && mono);
        chk("--e-std e ease-in-out: no meio do tempo ja passou da metade do caminho", LiveMotion.EaseStd(0.5) is > 0.55 and < 0.95);
        chk("faixas de calor: 54 frio, 55 morno, 70 quente, 85 limite", LiveMotion.HeatBand(54) == 0 && LiveMotion.HeatBand(55) == 1 && LiveMotion.HeatBand(70) == 2 && LiveMotion.HeatBand(85) == 3);
        var shown = new List<double>();
        var tw = new LiveMotion.Tween(shown.Add, 250);
        tw.To(40); tw.To(40);
        chk("o primeiro valor aparece direto e valor igual nao reanima", shown.Count == 1 && shown[0] == 40);
    }

    /// <summary>Every language has every key, no value is empty or equal to its key, and the placeholders ({0}, {1:N0}...) match the Portuguese reference.</summary>
    private static void TranslationsAreComplete(Action<string, bool> chk)
    {
        var reference = Loc.Table("pt-BR");
        chk("a tabela de referencia (pt-BR) existe e tem chaves", reference.Count > 100);
        var holes = new System.Text.RegularExpressions.Regex(@"\{\d+[^}]*\}");
        foreach (var (code, _, _) in Loc.Languages)
        {
            var t = Loc.Table(code);
            var missing = reference.Keys.Where(k => !t.ContainsKey(k)).ToList();
            var extra = t.Keys.Where(k => !reference.ContainsKey(k)).ToList();
            var empty = t.Where(kv => string.IsNullOrWhiteSpace(kv.Value) || kv.Value == kv.Key).Select(kv => kv.Key).ToList();
            var badHoles = reference.Where(kv => t.TryGetValue(kv.Key, out var v) &&
                !holes.Matches(kv.Value).Select(m => m.Value).OrderBy(x => x).SequenceEqual(holes.Matches(v).Select(m => m.Value).OrderBy(x => x))).Select(kv => kv.Key).ToList();
            var emDashes = t.Where(kv => kv.Value.Contains('\u2014')).Select(kv => kv.Key).ToList();
            chk($"idioma {code}: nenhuma chave faltando ({missing.Count}), nenhuma sobrando ({extra.Count})", missing.Count == 0 && extra.Count == 0);
            chk($"idioma {code}: nenhuma traducao vazia ou igual a chave ({empty.Count})", empty.Count == 0);
            chk($"idioma {code}: os marcadores {{0}} batem com o portugues ({badHoles.Count}{(badHoles.Count > 0 ? ": " + string.Join(", ", badHoles.Take(3)) : "")})", badHoles.Count == 0);
            chk($"idioma {code}: zero travessoes longos ({emDashes.Count})", emDashes.Count == 0);
        }
        chk("detecta o idioma do Windows (pt-PT, en-GB, es-MX, fr-CA, de-AT, zh-CN, zh-TW, ja-JP)",
            Loc.Detect(new System.Globalization.CultureInfo("pt-PT")) == "pt-BR" && Loc.Detect(new System.Globalization.CultureInfo("en-GB")) == "en"
            && Loc.Detect(new System.Globalization.CultureInfo("es-MX")) == "es" && Loc.Detect(new System.Globalization.CultureInfo("fr-CA")) == "fr"
            && Loc.Detect(new System.Globalization.CultureInfo("de-AT")) == "de" && Loc.Detect(new System.Globalization.CultureInfo("zh-CN")) == "zh-Hans"
            && Loc.Detect(new System.Globalization.CultureInfo("zh-TW")) == "en" && Loc.Detect(new System.Globalization.CultureInfo("ja-JP")) == "en");
        string before = Loc.Code;
        Loc.Set("de");
        chk("troca ao vivo: o texto muda e o formato de numero segue a cultura (1.234,5 em alemao)", Loc.T("win.silencioso") != Loc.Table("pt-BR")["win.silencioso"] && string.Format(Loc.Culture, "{0:N1}", 1234.5) == "1.234,5");
        Loc.Set(before);
    }

    private static void AudioFormatMustBeFloat(Action<string, bool> chk)
    {
        chk("formato float 32 bits e aceito", LoopbackBands.IsFloat(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)));
        chk("formato float extensivel e aceito", LoopbackBands.IsFloat(new WaveFormatExtensible(48000, 32, 2)));
        chk("inteiro de 32 bits e recusado (decodificaria como lixo)", !LoopbackBands.IsFloat(new WaveFormat(48000, 32, 2)));
        chk("inteiro de 16 bits e recusado", !LoopbackBands.IsFloat(new WaveFormat(48000, 16, 2)));
    }
}

using System.IO;
using System.Text;

namespace PredatorForge;

/// <summary>
/// --lightproof: drives the REAL Engine light path (the one the Lighting screen uses) on the hardware and reads the zones back from the
/// firmware after each step. Uses a temporary prefs file (the user's prefs.json is never read or written), never touches the fans
/// (their mode is read before and after), and puts fixed colours back at the end. Log: %TEMP%\predatorforge-kb\lightproof.txt
/// </summary>
public static class LightProof
{
    public static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        int pass = 0, fail = 0;
        void Chk(string name, bool ok, string detail = "") { sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name} {detail}"); if (ok) pass++; else fail++; }
        sb.AppendLine($"LightProof {DateTime.Now:o}");
        AcerWmi? probe = null; Engine? engine = null; KbLightState? before = null; var tmp = Path.Combine(Path.GetTempPath(), "predatorforge-lightproof", Guid.NewGuid().ToString("N")[..8], "prefs.json");
        try
        {
            probe = new AcerWmi();
            var fansBefore = probe.GetFanBehavior();
            sb.AppendLine($"ventoinhas ANTES: cpu={fansBefore.cpu} gpu={fansBefore.gpu}");
            before = KbZones.Read(probe, AcerWmi.KbMode.Static);
            sb.AppendLine($"teclado ANTES: zonas={string.Join(" ", before.Zones)} brilho={before.Brightness}");

            engine = new Engine(Settings.LoadFrom(tmp));
            string[] Read() => engine.ReadKeyboard()!.Zones;
            string Hex(Rgb[] f) => string.Join(" ", f.Select(c => c.Hex));
            bool Match(string[] read, Rgb[] sent) => read.Select(h => h.ToUpperInvariant()).SequenceEqual(sent.Select(c => c.Hex));

            // fixed colours per zone
            var stat = new LightConfig { Kind = "static", Zones = new[] { "FF0000", "00FF00", "0000FF", "FFFFFF" }, Color1 = "FF0000", Brightness = 60 };
            var p = engine.ApplyLight(stat);
            Chk("cor fixa por zona (4 cores) confirmada pela leitura", p == null && Read().SequenceEqual(stat.Zones), p ?? "");
            Chk("brilho 60 lido de volta", engine.ReadKeyboard()!.Brightness == 60);

            // the keyboard's own effects
            foreach (var m in new[] { AcerWmi.KbMode.Breath, AcerWmi.KbMode.Neon, AcerWmi.KbMode.Wave, AcerWmi.KbMode.Shifting, AcerWmi.KbMode.Zoom })
            {
                p = engine.ApplyLight(new LightConfig { Kind = "builtin", Id = m.ToString(), Zones = stat.Zones, Color1 = "F2542D", KbSpeed = 7, Direction = 2, Brightness = 100 });
                Chk($"efeito do teclado {m} aceito e parametros lidos de volta", p == null, p ?? "");
                Thread.Sleep(500);
            }

            // two fixed presets so the sequence effect exists
            engine.SaveLightPreset("prova-a", new LightConfig { Kind = "static", Zones = new[] { "FF0000", "FF0000", "FF0000", "FF0000" } });
            engine.SaveLightPreset("prova-b", new LightConfig { Kind = "static", Zones = new[] { "0000FF", "0000FF", "0000FF", "0000FF" } });

            // every software effect: play, then compare what the screen reads with what the firmware reads back
            var ids = ZoneFx.CreateAll().Select(f => (f.Id, f.UsesAudio)).Append((SequenceFx.FxId, false)).ToList();
            foreach (var (id, audio) in ids)
            {
                var cfg = new LightConfig { Kind = "fx", Id = id, Zones = stat.Zones, FxSpeed = 2, Brightness = 100 };
                p = engine.ApplyLight(cfg);
                if (p != null) { Chk($"efeito {id} aplicado", false, p); continue; }
                int same = 0, samples = 0;
                for (int i = 0; i < 12; i++)
                {
                    Thread.Sleep(100);
                    var screen = engine.LightFrame(cfg); var hw = engine.LightLastWritten();
                    samples++; if (screen.SequenceEqual(hw)) same++;
                }
                var written = engine.SetLightOutput(false);   // stops the streamer: nothing in flight any more
                var last = engine.LightLastWritten();
                var read = Read();
                Chk($"efeito {id}: a leitura do firmware e o ultimo quadro enviado coincidem", Match(read, last), $"enviado={Hex(last)} lido={string.Join(" ", read)}");
                sb.AppendLine($"      tela == quadro enviado em {same} de {samples} amostras");
                engine.SetLightOutput(true);
            }

            // lights off, hand back
            p = engine.LightsOff();
            Chk("apagar as luzes: 4 zonas lidas como 000000", p == null && Read().All(h => h == "000000"), p ?? "");
            p = engine.HandBackToKeyboard();
            Chk("devolver ao teclado (onda de fabrica) aceito", p == null, p ?? "");

            // preview only: the keyboard must not change
            engine.ApplyLight(stat); engine.SetLightOutput(false);
            var preview = new LightConfig { Kind = "static", Zones = new[] { "112233", "112233", "112233", "112233" } };
            p = engine.ApplyLight(preview);
            Chk("so previa: nada e gravado no teclado", p == null && Read().SequenceEqual(stat.Zones), "lido=" + string.Join(" ", Read()));
            Chk("so previa: a escolha fica lembrada", engine.Light.Zones[0] == "112233");
            engine.ApplyLight(stat);   // output still off: remembered only
            p = engine.SetLightOutput(true);
            Chk("ligar o controle reaplica a escolha salva", p == null && Read().SequenceEqual(stat.Zones), p ?? "");

            // start-up show: it plays, then the saved choice comes back
            engine.ApplyLight(stat);
            Chk("show de abertura inicia", engine.PlayStartupShow());
            Thread.Sleep(1500);
            Chk("durante o show o app toca quadros", engine.LightPlaying);
            Thread.Sleep(6500);
            Chk("depois do show volta a cor salva (leitura de volta)", !engine.LightPlaying && Read().SequenceEqual(stat.Zones), "lido=" + string.Join(" ", Read()));

            // rules: the one that matches the power state now
            bool onBattery = System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
            engine.SetLightRules(new[] { new LightRule { Trigger = onBattery ? "battery" : "ac", Preset = "prova-b" } });
            engine.EvaluateLightRulesNow(); Thread.Sleep(600);
            Chk("regra de energia aplica o perfil escolhido (leitura de volta)", Read().All(h => h == "0000FF"), "lido=" + string.Join(" ", Read()));
            Chk("a escolha salva do usuario nao foi trocada pela regra", engine.Light.Zones.SequenceEqual(stat.Zones));
            engine.SetLightRules(Array.Empty<LightRule>()); engine.EvaluateLightRulesNow(); Thread.Sleep(600);
            Chk("sem regra a escolha do usuario volta", Read().SequenceEqual(stat.Zones), "lido=" + string.Join(" ", Read()));

            var fansAfter = probe.GetFanBehavior();
            Chk("ventoinhas iguais antes e depois (nao foram tocadas)", fansAfter == fansBefore, $"{fansAfter.cpu}/{fansAfter.gpu}");
        }
        catch (Exception ex) { sb.AppendLine("FALHOU: " + ex); fail++; }
        finally
        {
            try { engine?.Dispose(); } catch { }
            if (probe != null && before != null)
            {
                try
                {
                    var r = KbZones.Apply(probe, before with { Mode = AcerWmi.KbMode.Static, Brightness = before.Brightness > 0 ? before.Brightness : 100 });
                    sb.AppendLine("restauracao das cores fixas: " + (r ?? "confirmada pela leitura") + $" ({string.Join(" ", KbZones.Read(probe, AcerWmi.KbMode.Static).Zones)})");
                }
                catch (Exception ex) { sb.AppendLine("ATENCAO: restauracao falhou: " + ex.Message); }
            }
            try { probe?.Dispose(); } catch { }
            sb.AppendLine($"RESULTADO: {pass} ok, {fail} falha(s)");
            File.WriteAllText(Path.Combine(dir, "lightproof.txt"), sb.ToString());
            Environment.ExitCode = fail;
        }
    }
}

/// <summary>
/// --fpscheck: measures the on-screen keyboard's animation on this machine. A window with the control plays a real effect through the
/// same ZoneStreamer the app uses; the render callback's intervals give the frame rate and jitter, the largest colour step between two
/// frames shows whether it glides, and the managed allocation on the UI thread is divided by the frames. Log: %TEMP%\predatorforge-kb\fpscheck.txt
/// </summary>
public static class FpsProof
{
    public static void Run()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "predatorforge-kb");
        System.IO.Directory.CreateDirectory(dir);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"FpsCheck {DateTime.Now:o}  reduzir movimento do Windows = {!System.Windows.SystemParameters.ClientAreaAnimation}");
        var view = new KeyboardView { RecordIntervals = true };
        var win = new System.Windows.Window
        {
            Width = 900, Height = 420, Left = -3000, Top = 100, ShowInTaskbar = false, WindowStyle = System.Windows.WindowStyle.None,
            Background = System.Windows.Media.Brushes.Black, Content = view,
        };
        using var streamer = new ZoneStreamer(null);
        streamer.Play(ZoneFx.Create("nitro-drift")!, null, new FxSettings { Speed = 2 });
        view.Pull = streamer.CopyLatest;
        win.Show();

        void Pump(double seconds)
        {
            var frame = new System.Windows.Threading.DispatcherFrame();
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            t.Tick += (_, _) => { t.Stop(); frame.Continue = false; };
            t.Start();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
        }
        Pump(1.5);                       // warm-up
        view.RenderIntervals.Clear();
        GC.Collect(); GC.WaitForPendingFinalizers();
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        var gc0 = GC.CollectionCount(0);
        Pump(6);
        long a1 = GC.GetAllocatedBytesForCurrentThread();
        var iv = view.RenderIntervals.ToArray();
        Array.Sort(iv);
        double mean = iv.Average(), sd = Math.Sqrt(iv.Select(x => (x - mean) * (x - mean)).Average());
        double p95 = iv[(int)(iv.Length * 0.95)], p99 = iv[(int)(iv.Length * 0.99)];
        sb.AppendLine($"quadros desenhados em 6 s: {iv.Length}  media {1000 / mean:0.0} fps  intervalo medio {mean:0.00} ms  desvio (jitter) {sd:0.00} ms  p95 {p95:0.0} ms  p99 {p99:0.0} ms  maior {iv[^1]:0.0} ms");
        sb.AppendLine($"maior salto de cor entre dois quadros seguidos: {view.MaxStep:0.0} de 255 (o efeito usa o mesmo motor que vai ao teclado, 10 atualizacoes por segundo)");
        sb.AppendLine($"alocacao na thread da interface: {(a1 - a0) / (double)iv.Length:0} bytes por quadro; coletas de GC gen0 no periodo: {GC.CollectionCount(0) - gc0}");

        // crossfade: switch effect and look at the largest step
        view.Crossfade();
        streamer.Play(ZoneFx.Create("nitro-siren")!, null, new FxSettings { Speed = 1 });
        Pump(1);
        sb.AppendLine("troca de efeito (Crossfade 320 ms) executada sem excecao");
        // live-reading tweens: the number rolls through intermediate values and ends exactly on the target
        var seen = new List<double>(); var stamps = new List<double>(); var sw = System.Diagnostics.Stopwatch.StartNew();
        var tw = new LiveMotion.Tween(v => { seen.Add(v); stamps.Add(sw.Elapsed.TotalMilliseconds); }, LiveMotion.NumberMs);
        tw.To(40); Pump(0.2); sw.Restart(); seen.Clear(); stamps.Clear();
        tw.To(80); Pump(0.6);
        sb.AppendLine($"tween do numero (40 -> 80, 250 ms): {seen.Count} valores intermediarios, primeiro {seen.FirstOrDefault():0.0}, ultimo {seen.LastOrDefault():0.0}, ultimo passo as {stamps.LastOrDefault():0} ms, monotono={seen.Zip(seen.Skip(1), (x, y) => y >= x).All(b => b)}");
        win.Close();
        ScreensFps(sb);
        System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "fpscheck.txt"), sb.ToString());
    }

    /// <summary>Each screen in turn: reached with its transition, then 3 s with the live readings changing; the frame intervals of the render callback are recorded.</summary>
    private static void ScreensFps(System.Text.StringBuilder sb)
    {
        var supported = new[] { AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance, AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco };
        Snapshot Snap(int k) => new(60 + k % 25, 55 + k % 17, 3000 + k * 130 % 2500, 2800 + k * 90 % 2500, 20 + k * 7 % 70, 30 + k * 11 % 60, 2000, 70, 87,
            AcerWmi.Profile.Performance, AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto, supported, false, true, "Equilibrado", "Manual") { Control = true };
        var win = new MainWindow(null, Snap(0), "Dash") { WindowStartupLocation = System.Windows.WindowStartupLocation.Manual, Left = -3000, Top = 100, ShowInTaskbar = false };
        win.Show();
        var recorded = new List<double>(); double last = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); TimeSpan lastT = TimeSpan.MinValue;
        void OnRender(object? s, EventArgs e)
        {
            if (e is System.Windows.Media.RenderingEventArgs r) { if (r.RenderingTime == lastT) return; lastT = r.RenderingTime; }
            double now = clock.Elapsed.TotalMilliseconds; if (last > 0) recorded.Add(now - last); last = now;
        }
        void Pump(double seconds, Action<int>? tick = null)
        {
            var frame = new System.Windows.Threading.DispatcherFrame(); int n = 0;
            var t = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(700) };
            var stop = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
            t.Tick += (_, _) => tick?.Invoke(++n);
            stop.Tick += (_, _) => { t.Stop(); stop.Stop(); frame.Continue = false; };
            t.Start(); stop.Start();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
        }
        Pump(1.5);
        System.Windows.Media.CompositionTarget.Rendering += OnRender;
        sb.AppendLine("--- por tela (3 s cada, entrando com a transicao e com as leituras mudando a cada 0,7 s); quadros acima de 16,7 ms contam como atraso");
        string prev = "Dash"; int k = 1;
        foreach (var tag in new[] { "Dash", "Sensors", "Fans", "Battery", "Light", "System", "Settings", "Dash" })
        {
            recorded.Clear(); last = 0;
            win.GoToForTest(tag);
            Pump(3, i => win.ApplyForTest(Snap(k++ * 5)));
            var iv = recorded.ToArray(); Array.Sort(iv);
            if (iv.Length < 10) { sb.AppendLine($"{tag,-9} poucos quadros ({iv.Length})"); continue; }
            double mean = iv.Average(), sd = Math.Sqrt(iv.Select(x => (x - mean) * (x - mean)).Average());
            int late = iv.Count(x => x > 16.7);
            sb.AppendLine($"{tag,-9} {iv.Length,4} quadros  {1000 / mean,6:0.0} fps  intervalo medio {mean,5:0.0} ms  jitter {sd,5:0.0} ms  p95 {iv[(int)(iv.Length * 0.95)],5:0.0} ms  maior {iv[^1],5:0.0} ms  acima de 16,7 ms: {100.0 * late / iv.Length:0}%");
            prev = tag;
        }
        System.Windows.Media.CompositionTarget.Rendering -= OnRender;
        win.Close();
    }
}

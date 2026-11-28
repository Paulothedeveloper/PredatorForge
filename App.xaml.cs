using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Application = System.Windows.Application;

namespace PredatorForge;

public partial class App : Application
{
    static App()
    {
        // High DPI PerMonitorV2 configured via API (avoids WFAC010 manifest conflict while keeping crisp scaling on 2K/4K displays).
        System.Windows.Forms.Application.SetHighDpiMode(System.Windows.Forms.HighDpiMode.PerMonitorV2);
    }

    private System.Windows.Forms.NotifyIcon? _tray;
    private MainWindow? _win;
    private Engine? _engine;
    private static System.Threading.Mutex? _mutex;
    private const string QuitEventName = "PredatorForge_Quit";

    protected override void OnStartup(StartupEventArgs e)
    {
        StartupTrace.Begin(); StartupTrace.Mark("OnStartup begin");
        // --quit: pede a saida limpa da instancia que esta rodando (ventoinhas voltam ao automatico).
        if (e.Args.Contains("--quit"))
        {
            try { using var q = System.Threading.EventWaitHandle.OpenExisting(QuitEventName); q.Set(); } catch { }
            Shutdown(); return;
        }
        // --guard <pid>: processo separado que devolve Automatico se o app principal morrer sem sair limpo.
        int gi = Array.IndexOf(e.Args, "--guard");
        if (gi >= 0 && gi + 1 < e.Args.Length && int.TryParse(e.Args[gi + 1], out int ownerPid))
        { ExternalGuard.Run(ownerPid); Shutdown(); return; }
        // --kbzones RRGGBB,RRGGBB,RRGGBB,RRGGBB [brilho] | --kbzones restore
        // Teste manual do teclado de 4 zonas: grava as cores, tenta exibi-las e registra a leitura de volta.
        // --kbdemo: mostra cada efeito por 5 s (o dono olha o teclado e diz quais funcionaram), termina em cores fixas.
        if (e.Args.Contains("--kbdemo")) { KbDemo(); Shutdown(); return; }
        int ki = Array.IndexOf(e.Args, "--kbzones");
        if (ki >= 0 && ki + 1 < e.Args.Length) { KbZonesTest(e.Args[ki + 1], ki + 2 < e.Args.Length ? e.Args[ki + 2] : "100"); Shutdown(); return; }
        // --lightcheck: prova no hardware o caminho das telas de Iluminacao e Sistema sem mudar nada visivel.
        // --makeicon <mestre.svg> <pequeno.svg> <saida.ico>: gera o .ico de varios tamanhos a partir dos SVG aprovados.
        int mi = Array.IndexOf(e.Args, "--makeicon");
        if (mi >= 0 && mi + 3 < e.Args.Length) { MakeIcon(e.Args[mi + 1], e.Args[mi + 2], e.Args[mi + 3]); Shutdown(); return; }
        if (e.Args.Contains("--lightcheck")) { LightCheck(); Shutdown(); return; }
        // --zonefx: cada efeito de teclado (os do app e os do proprio teclado) gravado e lido de volta; termina em cores fixas.
        // --lightproof: prova no hardware o caminho real do Engine usado pela tela de Iluminacao (prefs temporario, ventoinha intocada).
        if (e.Args.Contains("--i18ncheck")) { I18nProof.Run(); Shutdown(); return; }
        if (e.Args.Contains("--fpscheck")) { FpsProof.Run(); Shutdown(); return; }
        if (e.Args.Contains("--lightproof")) { LightProof.Run(); Shutdown(); return; }
        if (e.Args.Contains("--zonefx")) { ZoneFxCheck(); Shutdown(); return; }
        // --syscheck: cada ajuste liga/desliga do servico da Acer gravado, lido e devolvido ao valor original.
        if (e.Args.Contains("--syscheck")) { SysCheck(); Shutdown(); return; }
        if (e.Args.Contains("--probe")) { Probe(); Shutdown(); return; }
        if (e.Args.Contains("--discover")) { Discover(); Shutdown(); return; }
        if (e.Args.Contains("--render")) { Render(); Shutdown(); return; }
        if (e.Args.Contains("--selftest")) { SelfTest(); Shutdown(); return; }
        if (e.Args.Contains("--testcustom")) { TestCustom(); Shutdown(); return; }
        if (e.Args.Contains("--testrgb")) { TestRgb(); Shutdown(); return; }
        if (e.Args.Contains("--hid")) { HidDump(e.Args); Shutdown(); return; }
        if (e.Args.Contains("--hidset")) { HidSet(e.Args); Shutdown(); return; }
        if (e.Args.Contains("--fandiag")) { FanDiag(); Shutdown(); return; }
        if (e.Args.Contains("--rgbtry")) { RgbTry(); Shutdown(); return; }
        if (e.Args.Contains("--rgbcolor")) { RgbColor(e.Args); Shutdown(); return; }
        if (e.Args.Contains("--lampinfo")) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-lamp.txt"), KbLamp.InfoAsync().GetAwaiter().GetResult()); Shutdown(); return; }
        if (e.Args.Contains("--lamp")) { LampSet(e.Args); Shutdown(); return; }
        base.OnStartup(e);
        StartupTrace.WatchUiThread();
        // The language first, so the splash and every window already speak it ("" = follow Windows).
        try { Loc.Set(Settings.Load().Language); } catch { Loc.Set(""); }

        // Instância única: dois PredatorForge disputando o EC = leitura/escrita corrompida.
        _mutex = new System.Threading.Mutex(true, "PredatorForge_SingleInstance", out bool createdNew);
        if (!createdNew) { Shutdown(); return; }
        OptOutPowerThrottling(); // EcoQoS off: polling de sensores não afrouxa com a janela minimizada

        var quit = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, QuitEventName);
        new System.Threading.Thread(() => { quit.WaitOne(); Dispatcher.Invoke(ExitApp); }) { IsBackground = true }.Start();

        // Toda saída devolve as ventoinhas ao automático do firmware (Engine.Dispose é idempotente).
        Exit += (_, _) => _engine?.Dispose();
        SessionEnding += (_, _) => _engine?.Dispose();
        DispatcherUnhandledException += (_, _) => _engine?.Dispose();
        AppDomain.CurrentDomain.UnhandledException += (_, _) => _engine?.Dispose();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => _engine?.Dispose();

        // The Engine (LibreHardwareMonitor, WMI, the Acer firmware) takes about a second: it is built on a worker thread, in
        // parallel with the splash, so the interface never waits for it (measured: it used to freeze the UI thread for 3.6 s).
        _engineTask = Task.Run(() =>
        {
            StartupTrace.Mark("Engine: build on worker thread begin");
            var en = new Engine();
            _engine = en;
            StartupTrace.Mark("Engine: build on worker thread done");
            return en;
        });

        // Autostart (bandeja) = sem splash, sem janela.
        if (e.Args.Contains("--minimized")) { _ = StartApp(showWindow: false); return; }

        // Splash gamer de abertura (turbina 60 fps): minimo de 1,75 s em paralelo com o Engine, handoff em 140 ms.
        StartupTrace.Mark("splash: creating");
        var splash = new SplashWindow();
        splash.Show();
        StartupTrace.Mark("splash: shown");
        int minSplashMs = SystemParameters.ClientAreaAnimation ? 1750 : 250;
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(minSplashMs) };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            await StartApp(showWindow: true);
            if (SystemParameters.ClientAreaAnimation)
            {
                var fade = new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140));
                fade.Completed += (_, _) => splash.Close();
                splash.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            else splash.Close();
        };
        timer.Start();
    }

    private Task<Engine>? _engineTask;

    private async Task StartApp(bool showWindow)
    {
        StartupTrace.Mark("StartApp begin");
        Engine engine;
        try { engine = await _engineTask!; StartupTrace.Mark("Engine ready (awaited)"); }
        catch (Exception)
        {
            // erro = mensagem humana acionável, nunca dump técnico (norma do Manual)
            BrandDialog.Show(Loc.T("app.nao_foi_possivel_iniciar"),
                Loc.T("app.o_predatorforge_precisa_ser_executado") +
                Loc.T("app.feche_e_abra_de_novo"));
            Shutdown();
            return;
        }
        _engine = engine;

        _win = new MainWindow(_engine);
        StartupTrace.Mark("MainWindow ctor done");
        _win.Closing += (_, ev) => { ev.Cancel = true; _win.Hide(); };  // X = esconde na bandeja
        if (showWindow) _win.Show();
        StartupTrace.Mark("window shown");
        _ = _win.Dispatcher.BeginInvoke(new Action(() => StartupTrace.Mark("window answered input (Input priority)")), System.Windows.Threading.DispatcherPriority.Input);
        SetupTray();

        _engine.Updated += s =>
        {
            try { _trayHost?.BeginInvoke(new Action(() => { if (_tray != null) _tray.Text = Loc.T("app.predatorforge_cpu_c_gpu_c", (object)(s.CpuTemp), (object)(s.GpuTemp)); })); } catch { }
        };

        // The firmware work of starting (closing PredatorSense, handing back stuck fans, applying the saved profile and light) runs
        // off the interface thread; the sidebar says so until it is done.
        _win.SetStarting(true);
        await Task.Run(() =>
        {
            if (engine.ControlAvailable) ExternalGuard.Spawn();
            StartupTrace.Mark("Engine.Start (worker) begin");
            engine.Start();
            StartupTrace.Mark("Engine.Start (worker) done");
        });
        _win.SetStarting(false);
    }

    private System.Windows.Forms.Control? _trayHost;

    /// <summary>
    /// The notification icon lives on its own thread with its own message loop: creating it took about 2 s on the first run
    /// (WinForms and GDI loading), which was frozen time for the interface thread. Its clicks come back through the Dispatcher.
    /// </summary>
    private void SetupTray()
    {
        var t = new System.Threading.Thread(() =>
        {
            _trayHost = new System.Windows.Forms.Control();
            _ = _trayHost.Handle;
            BuildTray();
            StartupTrace.Mark("tray built (own thread)");
            System.Windows.Forms.Application.Run();
        }) { IsBackground = true, Name = "tray" };
        t.SetApartmentState(System.Threading.ApartmentState.STA);
        t.Start();
    }

    private void BuildTray()
    {
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = MakeTrayIcon(),
            Visible = true,
            Text = "PredatorForge"
        };
        _tray.DoubleClick += (_, _) => Dispatcher.BeginInvoke(new Action(ShowWindow));
        var menu = new System.Windows.Forms.ContextMenuStrip
        {
            BackColor = System.Drawing.Color.FromArgb(0x14, 0x16, 0x1C),
            ForeColor = System.Drawing.Color.FromArgb(0xF2, 0xF3, 0xF5),
            ShowImageMargin = false,
            Renderer = new System.Windows.Forms.ToolStripProfessionalRenderer(new DarkMenuColors())
        };
        menu.Items.Add(Loc.T("app.abrir"), null, (_, _) => Dispatcher.BeginInvoke(new Action(ShowWindow)));

        var hudItem = new System.Windows.Forms.ToolStripMenuItem(Loc.T("hud.tray"))
        {
            Checked = _engine?.HudVisible ?? false,
            CheckOnClick = true
        };
        hudItem.Click += (_, _) => Dispatcher.BeginInvoke(new Action(() => _win?.SetHudVisible(hudItem.Checked)));
        menu.Items.Add(hudItem);

        var startItem = new System.Windows.Forms.ToolStripMenuItem(Loc.T("app.iniciar_com_o_windows"))
        {
            Checked = false,   // read in the background below: it runs schtasks.exe, which took 1.8 s on the UI thread
            CheckOnClick = true
        };
        startItem.Click += (_, _) =>
        {
            try { if (startItem.Checked) Autostart.Enable(); else Autostart.Disable(); }
            catch { }
        };
        menu.Items.Add(startItem);
        _ = Task.Run(SafeIsAutostart).ContinueWith(t => _trayHost?.BeginInvoke(new Action(() => startItem.Checked = t.Result)));

        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("app.sair"), null, (_, _) => Dispatcher.BeginInvoke(new Action(ExitApp)));
        _tray.ContextMenuStrip = menu;
        Loc.Changed += () => { try { _trayHost?.BeginInvoke(new Action(() => { menu.Items[0].Text = Loc.T("app.abrir"); menu.Items[1].Text = Loc.T("hud.tray"); menu.Items[2].Text = Loc.T("app.iniciar_com_o_windows"); menu.Items[menu.Items.Count - 1].Text = Loc.T("app.sair"); })); } catch { } };
    }

    private static bool SafeIsAutostart()
    {
        try { return Autostart.IsEnabled(); } catch { return false; }
    }

    private void ShowWindow()
    {
        if (_win == null) return;
        _win.Show();
        _win.WindowState = WindowState.Normal;
        _win.Activate();
    }

    private void ExitApp()
    {
        try { _win?.CloseHud(); } catch { }
        try { _trayHost?.Invoke(new Action(() => { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); } System.Windows.Forms.Application.ExitThread(); })); } catch { }
        _engine?.Dispose();
        Shutdown();
    }

    /// <summary>
    /// Writes four zone colours and tries to show them. The first run saves the previous backlight
    /// buffer and zone colours next to the log; "restore" sends them back.
    /// </summary>
    private static void KbZonesTest(string colors, string brightnessArg)
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var saved = Path.Combine(dir, "antes.txt");
        var sb = new StringBuilder();
        sb.AppendLine($"KbZones {DateTime.Now:o} args={colors} {brightnessArg}");
        try
        {
            using var w = new AcerWmi();
            string Hex(byte[] b) => string.Join(" ", b.Select(x => x.ToString("X2")));
            string Zones() => string.Join(" ", Enumerable.Range(0, AcerWmi.KbZones).Select(z => { var c = w.GetZoneColor(z); return $"{c.r:X2}{c.g:X2}{c.b:X2}"; }));
            sb.AppendLine($"ANTES  zonas={Zones()} backlight0={Hex(w.GetKbBacklightRaw(0))}");

            if (colors == "restore")
            {
                if (!File.Exists(saved)) { sb.AppendLine("nada salvo para restaurar"); return; }
                var lines = File.ReadAllLines(saved);
                var zs = lines[0].Split(' ');
                for (int z = 0; z < AcerWmi.KbZones; z++)
                    w.SetZoneColor(z, Convert.ToByte(zs[z][..2], 16), Convert.ToByte(zs[z].Substring(2, 2), 16), Convert.ToByte(zs[z].Substring(4, 2), 16));
                var bl = lines[1].Split(' ').Select(x => Convert.ToByte(x, 16)).ToArray();
                // leitura traz FF no byte 3; na escrita esse byte e a flag de onda (8) ou 0
                var buf = new byte[16];
                Array.Copy(bl, buf, Math.Min(bl.Length, 16));
                buf[3] = (byte)(buf[0] == 3 ? 8 : 0); buf[9] = 1;
                sb.AppendLine($"restaurar backlight -> status {w.SetKbBacklight(buf)}");
            }
            else
            {
                if (!File.Exists(saved)) File.WriteAllLines(saved, new[] { Zones(), Hex(w.GetKbBacklightRaw(0)) });
                var list = colors.Split(',');
                for (int z = 0; z < AcerWmi.KbZones; z++)
                {
                    var h = list[Math.Min(z, list.Length - 1)];
                    w.SetZoneColor(z, Convert.ToByte(h[..2], 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16));
                }
                w.ShowStaticZones(byte.Parse(brightnessArg));
            }
            sb.AppendLine($"DEPOIS zonas={Zones()} backlight0={Hex(w.GetKbBacklightRaw(0))}");
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex.Message); }
        finally { File.AppendAllText(Path.Combine(dir, "log.txt"), sb.ToString()); }
    }

    /// <summary>
    /// Runs the exact code the Lighting and System screens use, against the hardware, and logs it:
    /// reads the keyboard, re-applies the SAME state when it is static (no visible change) with
    /// read-back, then flips "backlight off after 30 s" and puts it back. Ends as it started.
    /// </summary>
    private static void LightCheck()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.AppendLine($"LightCheck {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();
            string Hex(byte[] b) => string.Join(" ", b.Select(x => x.ToString("X2")));
            var raw = w.GetKbBacklightRaw(0);
            var st = KbZones.Read(w, AcerWmi.KbMode.Static);
            sb.AppendLine($"lido: zonas={string.Join(" ", st.Zones)} brilho={st.Brightness} bruto={Hex(raw)}");
            // Only when the read-back looks like the static state this app writes: speed 0, direction 0
            // and a brightness above 0. A read of brightness 0 was also seen while the factory wave was
            // visibly running (2026-11-21), so 0 is not "off" and is never written back.
            if (raw[0] == 0 && raw[3] == 0 && raw[1] > 0)
            {
                var problem = KbZones.Apply(w, st with { Mode = AcerWmi.KbMode.Static });
                sb.AppendLine("reaplicar o mesmo estado fixo: " + (problem ?? "confirmado pela leitura"));
                var after = KbZones.Read(w, AcerWmi.KbMode.Static);
                sb.AppendLine($"depois: zonas={string.Join(" ", after.Zones)} brilho={after.Brightness} bruto={Hex(w.GetKbBacklightRaw(0))}");
            }
            else sb.AppendLine("a leitura nao e a de um estado fixo com brilho acima de 0: nada foi gravado no teclado (so leitura).");
        }
        catch (Exception ex) { sb.AppendLine("teclado FALHOU: " + ex.Message); }

        try
        {
            sb.AppendLine($"servico Acer: versao {AcerAgent.Version() ?? "sem resposta"}");
            foreach (var fn in AcerAgent.Toggles.Keys) sb.AppendLine($"  {fn} = {AcerAgent.GetToggle(fn)?.ToString() ?? "sem leitura"}");
            sb.AppendLine($"  GPU_MODE (so leitura) = {AcerAgent.ReadData("GPU_MODE")?["mode"]?.ToString() ?? "sem leitura"}");
            if (AcerAgent.GetToggle("BACKLIGHT_30S") is { } before)
            {
                sb.AppendLine($"BACKLIGHT_30S antes={before}");
                try { sb.AppendLine($"  gravar {!before}: confirmado={AcerAgent.SetToggle("BACKLIGHT_30S", !before)}"); }
                finally
                {
                    // The original value goes back whatever happened above; one retry, and say so if it stuck.
                    bool restored = AcerAgent.SetToggle("BACKLIGHT_30S", before) || AcerAgent.SetToggle("BACKLIGHT_30S", before);
                    sb.AppendLine($"  restaurar {before}: confirmado={restored}");
                    if (!restored) sb.AppendLine("  ATENCAO: BACKLIGHT_30S pode ter ficado diferente do original; confira na tela Iluminacao.");
                }
                sb.AppendLine($"BACKLIGHT_30S depois={AcerAgent.GetToggle("BACKLIGHT_30S")}");
            }
        }
        catch (Exception ex) { sb.AppendLine("servico FALHOU: " + ex.Message); }
        File.WriteAllText(Path.Combine(dir, "lightcheck.txt"), sb.ToString());
    }

    /// <summary>
    /// Builds the application icon from the approved SVG sources: the small drawing for 16, 24 and 32 px
    /// (fewer, thicker shapes) and the master for 48 px and up. Only what those files use is understood:
    /// path elements with fill, d, fill-rule and "translate(x y) scale(k)".
    /// </summary>
    private static void MakeIcon(string masterSvg, string smallSvg, string outIco)
    {
        static (double box, List<(System.Windows.Media.Brush fill, System.Windows.Media.Geometry shape)> paths) Load(string file)
        {
            var doc = System.Xml.Linq.XDocument.Load(file);
            var root = doc.Root!;
            double box = double.Parse(root.Attribute("viewBox")!.Value.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture);
            var list = new List<(System.Windows.Media.Brush, System.Windows.Media.Geometry)>();
            foreach (var el in root.Elements().Where(x => x.Name.LocalName == "path"))
            {
                var geo = System.Windows.Media.Geometry.Parse((el.Attribute("fill-rule")?.Value == "evenodd" ? "F0 " : "F1 ") + el.Attribute("d")!.Value).Clone();
                var m = System.Text.RegularExpressions.Regex.Match(el.Attribute("transform")?.Value ?? "", @"translate\(([-\d.]+)[ ,]+([-\d.]+)\)\s*scale\(([-\d.]+)\)");
                if (m.Success)
                {
                    double P(int i) => double.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
                    var t = new System.Windows.Media.TransformGroup();
                    t.Children.Add(new System.Windows.Media.ScaleTransform(P(3), P(3)));
                    t.Children.Add(new System.Windows.Media.TranslateTransform(P(1), P(2)));
                    geo.Transform = t;
                }
                geo.Freeze();
                var brush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(el.Attribute("fill")!.Value)!;
                brush.Freeze();
                list.Add((brush, geo));
            }
            return (box, list);
        }
        var master = Load(masterSvg); var small = Load(smallSvg);
        void Draw(System.Windows.Media.DrawingContext dc, int size)
        {
            var src = size <= 32 ? small : master;
            dc.PushTransform(new System.Windows.Media.ScaleTransform(size / src.box, size / src.box));
            foreach (var (fill, shape) in src.paths) dc.DrawGeometry(fill, null, shape);
            dc.Pop();
        }
        Ui.IconWriter.Save(outIco, Draw);
        foreach (int size in new[] { 16, 32, 48, 256 })
            Ui.IconWriter.SavePng(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outIco))!, $"icone-{size}.png"), Draw, size);
    }

    private static void KbDemo()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.AppendLine($"KbDemo {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();
            string Hex(byte[] b) => string.Join(" ", b.Select(x => x.ToString("X2")));
            var steps = new (string nome, AcerWmi.KbMode modo, byte dir)[]
            {
                ("1 respirar (laranja)", AcerWmi.KbMode.Breath, 1), ("2 neon", AcerWmi.KbMode.Neon, 1),
                ("3 onda para a direita", AcerWmi.KbMode.Wave, 2), ("4 onda para a esquerda", AcerWmi.KbMode.Wave, 1),
                ("5 shifting (laranja)", AcerWmi.KbMode.Shifting, 1), ("6 zoom (laranja)", AcerWmi.KbMode.Zoom, 1),
            };
            foreach (var s in steps)
            {
                uint st = w.ShowKeyboardEffect(s.modo, 5, s.dir, 0xF2, 0x54, 0x2D, 100);
                sb.AppendLine($"{s.nome}: status {st} leitura={Hex(w.GetKbBacklightRaw(0))}");
                Thread.Sleep(5000);
            }
            // brilho: mesmas cores fixas a 100, 40 e 100
            (byte r, byte g, byte b)[] cores = { (0xF2, 0x54, 0x2D), (0xE8, 0xB9, 0x31), (0xEC, 0xE6, 0xDA), (0xF2, 0x54, 0x2D) };
            for (int z = 0; z < AcerWmi.KbZones; z++) w.SetZoneColor(z, cores[z].r, cores[z].g, cores[z].b);
            foreach (byte bri in new byte[] { 100, 40, 100 })
            {
                w.ShowStaticZones(bri);
                sb.AppendLine($"7 fixo brilho {bri}: leitura={Hex(w.GetKbBacklightRaw(0))}");
                Thread.Sleep(3000);
            }
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex.Message); }
        finally { File.AppendAllText(Path.Combine(dir, "log.txt"), sb.ToString()); }
    }

    /// <summary>Assert-based check of the fan-curve rules (no hardware needed). Exit code = number of failures.</summary>
    private static void SelfTest()
    {
        var sb = new StringBuilder();
        int fails = 0;
        void Chk(string n, bool ok) { sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {n}"); if (!ok) fails++; }
        const int floor = 25;
        int[][] New() => FanCurve.Defaults[1].Points.Select(q => (int[])q.Clone()).ToArray();   // Equilibrado

        var c = New();
        Chk("antes do primeiro ponto vale o primeiro", FanCurve.Target(c, 30) == 25 && FanCurve.Target(c, 45) == 25);
        Chk("depois do ultimo ponto vale 100", FanCurve.Target(c, 100) == 100 && FanCurve.Target(c, 93) == 100);
        bool mono = true;
        for (int t = 35; t < 100; t++) if (FanCurve.Target(c, t + 1) < FanCurve.Target(c, t)) mono = false;
        Chk("a curva nunca desce com a temperatura", mono);
        Chk("69 C interpola entre 40 e 55", FanCurve.Target(c, 69) is >= 40 and <= 55);
        Chk("curva vazia = 100 % (lado seguro)", FanCurve.Target(Array.Empty<int[]>(), 50) == 100);

        Chk("ponto nao desce abaixo do piso", FanCurve.MovePoint(c, 0, 45, 0, floor).duty == floor);
        c = New();
        Chk("ponto nao desce abaixo do anterior", FanCurve.MovePoint(c, 3, 73, 10, floor).duty == c[2][1]);
        c = New();
        Chk("ponto nao sobe acima do seguinte", FanCurve.MovePoint(c, 3, 73, 100, floor).duty == c[4][1]);
        c = New();
        Chk("temperatura nao passa do ponto seguinte", FanCurve.MovePoint(c, 2, 99, 40, floor).temp == c[3][0] - 1);
        c = New();
        Chk("temperatura nao recua alem do ponto anterior", FanCurve.MovePoint(c, 2, 10, 40, floor).temp == c[1][0] + 1);
        c = New();
        Chk("ultimo ponto fica em 100 %", FanCurve.MovePoint(c, c.Length - 1, 93, 30, floor).duty == 100);
        Chk("ultimo ponto nao passa de 100 C", FanCurve.MovePoint(c, c.Length - 1, 140, 100, floor).temp == 100);
        c = New();
        Chk("primeiro ponto nao fica abaixo de 35 C", FanCurve.MovePoint(c, 0, 0, 25, floor).temp == 35);
        Chk("indice invalido nao altera nada", FanCurve.MovePoint(c, 99, 50, 50, floor) == (0, 0));

        var bad = FanCurve.Repair(new[] { new[] { 90, 10 }, new[] { 40, 80 }, new[] { 40, 5 }, new[] { 300, 50 } }, floor);
        bool okRepair = bad.Length >= 2 && bad[^1][1] == 100 && bad.All(q => q[1] >= floor && q[0] is >= 35 and <= 100);
        for (int i = 1; i < bad.Length; i++) if (bad[i][0] <= bad[i - 1][0] || bad[i][1] < bad[i - 1][1]) okRepair = false;
        Chk("curva estragada do disco e consertada (ordem, piso, 100 % no fim)", okRepair);
        Chk("curva nula vira a de fabrica", FanCurve.Repair(null, floor).Length == FanCurve.Defaults[1].Points.Length);
        Chk("perfis de fabrica respeitam o piso", FanCurve.DefaultProfiles().All(pr => pr.Cpu.All(q => q[1] >= floor) && pr.Cpu[^1][1] == 100));

        Chk("16 efeitos de 4 zonas", ZoneFx.CreateAll().Count == 16 && ZoneFx.CreateAll().Select(f => f.Id).Distinct().Count() == 16);
        Chk("tecla Q cai na zona 1 e a tecla P na zona 3", KeyZoneHook.ZoneOf(0x10, false) == 0 && KeyZoneHook.ZoneOf(0x19, false) == 2);
        Chk("teclado numerico e setas caem na zona 4", KeyZoneHook.ZoneOf(0x4F, false) == 3 && KeyZoneHook.ZoneOf(0x4B, true) == 3);

        SelfChecks.Run(Chk);

        sb.AppendLine(fails == 0 ? "TODOS OS TESTES PASSARAM" : $"{fails} FALHA(S)");
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-selftest.txt"), sb.ToString());
        Environment.ExitCode = fails;
    }

    /// <summary>
    /// Proves every keyboard effect on the hardware: for each effect this app plays, a few frames are
    /// written through the same call the app uses and the zone colours are read back; for the keyboard's
    /// own effects the command is sent and the reply compared. The state found is logged first and the
    /// keyboard is left on fixed colours (the ones stored before), brightness 100.
    /// </summary>
    private static void ZoneFxCheck()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        sb.AppendLine($"ZoneFxCheck {DateTime.Now:o}");
        AcerWmi? w = null; KbLightState? before = null; bool finished = false;
        try
        {
            w = new AcerWmi();
            string Hex(byte[] b) => string.Join(" ", b.Select(x => x.ToString("X2")));
            before = KbZones.Read(w, AcerWmi.KbMode.Static);
            sb.AppendLine($"ANTES: zonas={string.Join(" ", before.Zones)} bruto={Hex(w.GetKbBacklightRaw(0))}");

            w.ShowStaticZones(100);
            var settings = new FxSettings();
            int ok = 0, total = 0;
            long worst = 0;
            foreach (var fx in ZoneFx.CreateAll())
            {
                total++;
                var frame = new Rgb[ZoneFx.Zones];
                float[]? bands = fx.UsesAudio ? new[] { 0.9f, 0.6f, 0.4f, 0.8f } : null;   // synthetic level: the write path is what is being proven
                long ms = 0;
                for (int i = 0; i < 4; i++)
                {
                    Array.Fill(frame, Rgb.Black);
                    var presses = fx.UsesKeys ? new[] { i % ZoneFx.Zones } : Array.Empty<int>();
                    fx.Render(frame, new FxContext(1.3 + i * 0.4, 1.3 + i * 0.4, 0.1, settings, bands, 0.9, presses));
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    for (int z = 0; z < frame.Length; z++) w.SetZoneColor(z, frame[z].R, frame[z].G, frame[z].B);
                    w.SetKbBacklight(KbZones.StaticBacklight(100));
                    ms = watch.ElapsedMilliseconds;
                    worst = Math.Max(worst, ms);
                    Thread.Sleep(120);
                }
                var read = Enumerable.Range(0, ZoneFx.Zones).Select(z => { var c = w.GetZoneColor(z); return new Rgb(c.r, c.g, c.b); }).ToArray();
                bool match = read.SequenceEqual(frame);
                if (match) ok++;
                sb.AppendLine($"{(match ? "PASS" : "FAIL")}  {fx.Id,-20} enviado={string.Join(" ", frame.Select(c => c.Hex))} lido={string.Join(" ", read.Select(c => c.Hex))} {ms} ms");
            }
            sb.AppendLine($"efeitos do app: {ok} de {total} confirmados pela leitura; pior atualizacao {worst} ms; brilho lido={w.GetKbBacklightRaw(0)[1]}");

            int okBuiltin = 0;
            foreach (var mode in new[] { AcerWmi.KbMode.Breath, AcerWmi.KbMode.Neon, AcerWmi.KbMode.Wave, AcerWmi.KbMode.Shifting, AcerWmi.KbMode.Zoom })
                foreach (int speed in mode == AcerWmi.KbMode.Wave ? new[] { 1, 9 } : new[] { 5 })
                    foreach (int direction in mode == AcerWmi.KbMode.Wave ? new[] { 1, 2 } : new[] { 1 })
                    {
                        var state = new KbLightState(before.Zones, mode, speed, direction, 100);
                        var problem = KbZones.Apply(w, state, out bool accepted, "F2542D");
                        if (problem == null && accepted) okBuiltin++;
                        sb.AppendLine($"{(problem == null && accepted ? "PASS" : "FAIL")}  teclado:{mode,-9} vel {speed} dir {direction}: {problem ?? "confirmado"} bruto={Hex(w.GetKbBacklightRaw(0))}");
                        Thread.Sleep(700);
                    }
            sb.AppendLine($"efeitos do proprio teclado: {okBuiltin} de 8 combinacoes confirmadas (o efeito em si o firmware nao informa)");

            foreach (int bri in new[] { 30, 100 })
            {
                var problem = KbZones.Apply(w, new KbLightState(before.Zones, AcerWmi.KbMode.Static, 5, 1, bri));
                sb.AppendLine($"{(problem == null ? "PASS" : "FAIL")}  fixo brilho {bri}: {problem ?? "confirmado"}");
            }
            sb.AppendLine($"DEPOIS: zonas={string.Join(" ", KbZones.Read(w, AcerWmi.KbMode.Static).Zones)} bruto={Hex(w.GetKbBacklightRaw(0))} (cores fixas, brilho 100)");
            finished = true;
        }
        catch (Exception ex) { sb.AppendLine("FALHOU: " + ex.Message); }
        finally
        {
            // An error in the middle must not leave the keyboard on the last test effect: put the fixed colours found at the start back.
            if (!finished && w != null && before != null)
            {
                try { sb.AppendLine("restauracao do teclado: " + (KbZones.Apply(w, before with { Mode = AcerWmi.KbMode.Static, Brightness = 100 }) ?? "confirmada pela leitura")); }
                catch (Exception ex) { sb.AppendLine("ATENCAO: o teclado pode ter ficado em um efeito de teste: " + ex.Message); }
            }
            w?.Dispose();
            File.WriteAllText(Path.Combine(dir, "zonefx.txt"), sb.ToString());
        }
    }

    /// <summary>Each on/off setting of Acer's service: read, write the opposite, read, write the original back, read.</summary>
    private static void SysCheck()
    {
        var dir = Path.Combine(Path.GetTempPath(), "predatorforge-kb");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine($"SysCheck {DateTime.Now:o} servico {AcerAgent.Version() ?? "sem resposta"}");
            foreach (var fn in AcerAgent.Toggles.Keys)
            {
                try
                {
                    if (AcerAgent.GetToggle(fn) is not { } before) { sb.AppendLine($"SEM LEITURA  {fn}"); continue; }
                    bool flipped = false, restored = false;
                    try { flipped = AcerAgent.SetToggle(fn, !before); }
                    catch (Exception ex) { sb.AppendLine($"  {fn}: gravar falhou: {ex.Message}"); }
                    // The original goes back whatever happened above: twice if needed, and a failure here must not stop the other settings.
                    try { restored = AcerAgent.SetToggle(fn, before) || AcerAgent.SetToggle(fn, before); }
                    catch (Exception ex) { sb.AppendLine($"  {fn}: restaurar falhou: {ex.Message}"); }
                    var after = AcerAgent.GetToggle(fn);
                    bool pass = flipped && restored && after == before;
                    sb.AppendLine($"{(pass ? "PASS" : "FAIL")}  {fn,-14} antes={before} gravar {!before}: confirmado={flipped}; restaurar {before}: confirmado={restored}; depois={after}");
                    if (after != before) sb.AppendLine($"  ATENCAO: {fn} pode ter ficado diferente do original; confira na tela Sistema.");
                }
                catch (Exception ex) { sb.AppendLine($"FALHOU {fn}: {ex.Message}"); }
            }
            string gpu; try { gpu = AcerAgent.ReadData("GPU_MODE")?["mode"]?.ToString() ?? "sem leitura"; } catch (Exception) { gpu = "sem leitura"; }
            sb.AppendLine($"GPU_MODE (so leitura, nunca gravado) = {gpu}");
        }
        finally { File.WriteAllText(Path.Combine(dir, "syscheck.txt"), sb.ToString()); }
    }

    /// <summary>Diagnose custom fan control on real hardware: set 30% then 90%, measure RPM each.</summary>
    private static void TestCustom()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TestCustom {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();
            var (c, g) = w.GetFanBehavior();
            sb.AppendLine($"ANTES: behavior=({c},{g}) CPUfan={w.CpuFanRpm} GPUfan={w.GpuFanRpm}");

            w.SetFanBehavior(AcerWmi.FanMode.Custom, AcerWmi.FanMode.Custom);
            var (c2, g2) = w.GetFanBehavior();
            sb.AppendLine($"apos SetFanBehavior(Custom): behavior lido=({c2},{g2})");

            w.SetFanSpeed(AcerWmi.FANID_CPU, 30);
            w.SetFanSpeed(AcerWmi.FANID_GPU, 30);
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine($"custom 30%: CPUfan={w.CpuFanRpm} GPUfan={w.GpuFanRpm}");

            w.SetFanSpeed(AcerWmi.FANID_CPU, 90);
            w.SetFanSpeed(AcerWmi.FANID_GPU, 90);
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine($"custom 90%: CPUfan={w.CpuFanRpm} GPUfan={w.GpuFanRpm}");

            w.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
            sb.AppendLine("restaurado para Auto");
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex.Message); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-testcustom.txt"), sb.ToString());
    }

    /// <summary>
    /// Probe RGB encoding by firing 3 candidate schemes in 3 distinct colors, 5s apart.
    /// User watches the keyboard and reports which color showed -> that scheme is correct.
    ///  S1 = SetGamingRgbKb layout [mode|speed|bright|dir|R|G|B] in RED
    ///  S2 = SetGamingRgbKb layout [R|G|B|bright|mode]           in GREEN
    ///  S3 = SetGamingLEDColor per-zone [zone|R|G|B]             in BLUE
    /// </summary>
    private static void TestRgb()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"TestRgb {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();
            sb.AppendLine("VERMELHO (ret 0 = OK)");
            try { sb.AppendLine("  ret=" + Ret(w, 255, 0, 0)); } catch (Exception ex) { sb.AppendLine("  erro: " + ex.Message); }
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine("VERDE");
            try { sb.AppendLine("  ret=" + Ret(w, 0, 255, 0)); } catch (Exception ex) { sb.AppendLine("  erro: " + ex.Message); }
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine("AZUL");
            try { sb.AppendLine("  ret=" + Ret(w, 0, 0, 255)); } catch (Exception ex) { sb.AppendLine("  erro: " + ex.Message); }
            System.Threading.Thread.Sleep(5000);
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex.Message); }

        static uint Ret(AcerWmi w, byte r, byte g, byte b)
        { return w.SetKbBacklight(new byte[] { 0, 0, 100, 0, 1, r, g, b, 3, 1, 0, 0, 0, 0, 0, 0 }); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-testrgb.txt"), sb.ToString());
    }

    /// <summary>--fandiag → mede se SetFanSpeed custom baixo REALMENTE abaixa o RPM no perfil atual.</summary>
    private static void FanDiag()
    {
        var sb = new StringBuilder($"FanDiag {DateTime.Now:HH:mm:ss}\n");
        try
        {
            using var w = new AcerWmi();
            var startProfile = w.GetProfile();
            // opcional: --fandiag quiet  → testa sob perfil Quiet (0)
            if (Environment.GetCommandLineArgs().Contains("quiet"))
            {
                w.SetProfile(AcerWmi.Profile.Quiet);
                System.Threading.Thread.Sleep(2500);
                sb.AppendLine("[perfil forcado p/ Quiet]");
            }
            sb.AppendLine($"perfil ativo = {w.GetProfile()}");
            var fb = w.GetFanBehavior();
            sb.AppendLine($"fan behavior = CPU {fb.cpu} / GPU {fb.gpu}");
            sb.AppendLine($"RPM inicial = CPU {w.CpuFanRpm} / GPU {w.GpuFanRpm}");

            sb.AppendLine("\n-> set Custom + 15% (silencioso) ...");
            w.SetFanBehavior(AcerWmi.FanMode.Custom, AcerWmi.FanMode.Custom);
            w.SetFanSpeed(AcerWmi.FANID_CPU, 15);
            w.SetFanSpeed(AcerWmi.FANID_GPU, 15);
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine($"RPM apos 15% = CPU {w.CpuFanRpm} / GPU {w.GpuFanRpm}");

            sb.AppendLine("\n-> set Custom + 80% ...");
            w.SetFanSpeed(AcerWmi.FANID_CPU, 80);
            w.SetFanSpeed(AcerWmi.FANID_GPU, 80);
            System.Threading.Thread.Sleep(5000);
            sb.AppendLine($"RPM apos 80% = CPU {w.CpuFanRpm} / GPU {w.GpuFanRpm}");

            sb.AppendLine("\n-> volta Auto");
            w.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
            w.SetProfile(startProfile);   // restaura o perfil original
            sb.AppendLine($"perfil restaurado = {startProfile}");
            sb.AppendLine("CONCLUSAO: se RPM nao caiu com 15%, o perfil/firmware ignora o custom.");
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-fandiag.txt"), sb.ToString());
    }

    /// <summary>--lamp R G B → cor sólida via WinRT LampArray (caminho correto no Windows).</summary>
    private static void LampSet(string[] args)
    {
        int i = Array.IndexOf(args, "--lamp");
        byte r = (byte)int.Parse(args[i + 1]), g = (byte)int.Parse(args[i + 2]), b = (byte)int.Parse(args[i + 3]);
        var (ok, info) = KbLamp.SetAllAsync(r, g, b).GetAwaiter().GetResult();
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-lamp.txt"), $"lamp({r},{g},{b}) ok={ok} {info}");
        if (ok) System.Threading.Thread.Sleep(8000); // segura o processo pra cor nao sumir se for por-sessao
    }

    /// <summary>--rgbcolor R G B → cor estática única (0x42 + 14 00 00 RR GG BB). Teste de confirmação.</summary>
    private static void RgbColor(string[] args)
    {
        int i = Array.IndexOf(args, "--rgbcolor");
        byte r = (byte)int.Parse(args[i + 1]), g = (byte)int.Parse(args[i + 2]), b = (byte)int.Parse(args[i + 3]);
        string path = HidProbe.FindPath("col04") ?? "";
        int err = string.IsNullOrEmpty(path) ? -1 : KbRgb.SetStatic(path, r, g, b);
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-rgbcolor.txt"), $"RGB({r},{g},{b}) path={path} err={err}");
    }

    /// <summary>
    /// --rgbtry → tenta enquadramentos p/ VERMELHO estático no feature report 0x42 (257B) do col04.
    /// Protocolo herdado do irmão PH16-71 (fuho/rgbkb): cmd 8B 14=cor, 08 02 01=efeito estático.
    /// O usuario olha o teclado e diz qual candidato (log com timestamps) acendeu vermelho.
    /// </summary>
    private static void RgbTry()
    {
        var sb = new StringBuilder();
        string path = HidProbe.FindPath("col04") ?? "";
        sb.AppendLine($"RgbTry {DateTime.Now:HH:mm:ss}  path={path}");
        if (string.IsNullOrEmpty(path)) { sb.AppendLine("col04 nao encontrado"); File.WriteAllText(Log("rgbtry"), sb.ToString()); return; }

        // cada candidato: lista de buffers de 257B (reportId 0x42 + payload) enviados em sequencia
        byte[] Buf(params int[] cmd) { var b = new byte[257]; b[0] = 0x42; for (int i = 0; i < cmd.Length && i + 1 < 257; i++) b[i + 1] = (byte)cmd[i]; return b; }
        byte[] BufId(byte id, params int[] cmd) { var b = new byte[257]; b[0] = id; for (int i = 0; i < cmd.Length && i + 1 < 257; i++) b[i + 1] = (byte)cmd[i]; return b; }
        // per-key: 64 teclas x (00 RR GG BB) todas vermelhas
        byte[] PerKeyRed() { var b = new byte[257]; b[0] = 0x42; for (int k = 0; k < 64; k++) { int o = 1 + k * 4; b[o] = 0; b[o + 1] = 0xFF; b[o + 2] = 0; b[o + 3] = 0; } return b; }

        var cands = new (string desc, byte[][] bufs)[]
        {
            ("1: cor 14 00 00 FF0000",                   new[]{ Buf(0x14,0,0, 0xFF,0,0, 0,0) }),
            ("2: cor + efeito estatico 08 02 01",        new[]{ Buf(0x14,0,0, 0xFF,0,0, 0,0), Buf(0x08,0x02,0x01, 0x1b,0x32,0,0,0) }),
            ("3: so efeito estatico (cor via 08 02 01)", new[]{ Buf(0x08,0x02,0x01, 0x1b,0x32,0, 0,0) }),
            ("4: cor idx 14 00 01 FF0000",               new[]{ Buf(0x14,0,0x01, 0xFF,0,0, 0,0x24) }),
            ("5: per-key frame todas vermelhas",         new[]{ PerKeyRed() }),
            ("6: reportId 0x00 + cor 14",                new[]{ BufId(0x00, 0x14,0,0, 0xFF,0,0, 0,0) }),
        };

        foreach (var c in cands)
        {
            sb.AppendLine($"\n[{DateTime.Now:HH:mm:ss}] {c.desc}");
            foreach (var buf in c.bufs)
            {
                int err = HidProbe.SetFeature(path, buf);
                sb.AppendLine($"    SetFeature err={err} ({(err == 0 ? "OK" : "FALHA")})  head={BitConverter.ToString(buf, 0, 9)}");
            }
            File.WriteAllText(Log("rgbtry"), sb.ToString()); // grava incremental
            System.Threading.Thread.Sleep(4000);
        }
        sb.AppendLine("\nFIM. Qual candidato acendeu vermelho?");
        File.WriteAllText(Log("rgbtry"), sb.ToString());

        static string Log(string n) => Path.Combine(Path.GetTempPath(), $"predatorforge-{n}.txt");
    }

    /// <summary>--hid [filtro]  → dumpa caps das coleções HID (default filtro = pixa3807).</summary>
    private static void HidDump(string[] args)
    {
        int idx = Array.IndexOf(args, "--hid");
        string filter = idx >= 0 && idx + 1 < args.Length && !args[idx + 1].StartsWith("--") ? args[idx + 1] : "pixa3807";
        string outp = Path.Combine(Path.GetTempPath(), "predatorforge-hid.txt");
        try { File.WriteAllText(outp, HidProbe.DumpAll(filter)); }
        catch (Exception ex) { File.WriteAllText(outp, "ERRO: " + ex); }
    }

    /// <summary>--hidset col04|&lt;path&gt; feature|out B0 B1 B2 ...  → escreve um buffer bruto e loga o retorno.</summary>
    private static void HidSet(string[] args)
    {
        var sb = new StringBuilder();
        try
        {
            int i = Array.IndexOf(args, "--hidset");
            string target = args[i + 1];
            string path = target.Contains('\\') ? target : (HidProbe.FindPath(target) ?? "");
            string mode = args[i + 2];
            var bytes = new System.Collections.Generic.List<byte>();
            for (int j = i + 3; j < args.Length; j++)
                bytes.Add(Convert.ToByte(args[j].Replace("0x", ""), args[j].StartsWith("0x") ? 16 : 10));
            sb.AppendLine($"path={path} mode={mode} bytes={BitConverter.ToString(bytes.ToArray())}");
            if (string.IsNullOrEmpty(path)) { sb.AppendLine("device nao encontrado"); }
            else if (mode == "feature") sb.AppendLine("SetFeature err=" + HidProbe.SetFeature(path, bytes.ToArray()));
            else { var r = HidProbe.Write(path, bytes.ToArray()); sb.AppendLine($"Write ok={r.ok} err={r.err} len={r.len}"); }
        }
        catch (Exception ex) { sb.AppendLine("ERRO: " + ex.Message); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-hidset.txt"), sb.ToString());
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PROCESS_POWER_THROTTLING_STATE { public uint Version; public uint ControlMask; public uint StateMask; }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessInformation(IntPtr hProcess, int infoClass, ref PROCESS_POWER_THROTTLING_STATE info, int size);

    /// <summary>Opt out of EcoQoS so sensor polling stays responsive while minimized/in tray.</summary>
    private static void OptOutPowerThrottling()
    {
        try
        {
            var state = new PROCESS_POWER_THROTTLING_STATE { Version = 1, ControlMask = 1, StateMask = 0 }; // 1=EXECUTION_SPEED, 0=opt-out
            SetProcessInformation(System.Diagnostics.Process.GetCurrentProcess().Handle, 4 /*ProcessPowerThrottling*/,
                ref state, System.Runtime.InteropServices.Marshal.SizeOf(state));
        }
        catch { }
    }

    /// <summary>Paleta escura pro menu da bandeja (ContextMenuStrip default = cinza do Windows).</summary>
    private sealed class DarkMenuColors : System.Windows.Forms.ProfessionalColorTable
    {
        private static readonly System.Drawing.Color Card = System.Drawing.Color.FromArgb(0x14, 0x16, 0x1C);
        private static readonly System.Drawing.Color Accent = System.Drawing.Color.FromArgb(0xFF, 0x5C, 0x00);
        private static readonly System.Drawing.Color Stroke = System.Drawing.Color.FromArgb(0x24, 0x29, 0x33);
        public override System.Drawing.Color ToolStripDropDownBackground => Card;
        public override System.Drawing.Color ImageMarginGradientBegin => Card;
        public override System.Drawing.Color ImageMarginGradientMiddle => Card;
        public override System.Drawing.Color ImageMarginGradientEnd => Card;
        public override System.Drawing.Color MenuItemSelected => Accent;
        public override System.Drawing.Color MenuItemSelectedGradientBegin => Accent;
        public override System.Drawing.Color MenuItemSelectedGradientEnd => Accent;
        public override System.Drawing.Color MenuItemBorder => Accent;
        public override System.Drawing.Color MenuBorder => Stroke;
        public override System.Drawing.Color SeparatorDark => Stroke;
        public override System.Drawing.Color SeparatorLight => Stroke;
    }

    private static System.Drawing.Icon MakeTrayIcon()
    {
        // usa o ícone do próprio exe (ApplicationIcon branded); fallback = dot laranja
        try
        {
            var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
            if (exe != null)
            {
                var ico = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                if (ico != null) return ico;
            }
        }
        catch { }
        using var bmp = new System.Drawing.Bitmap(16, 16);
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0xFF, 0x5C, 0x00));
            g.FillEllipse(b, 2, 2, 12, 12);
        }
        return System.Drawing.Icon.FromHandle(bmp.GetHicon());
    }

    /// <summary>Headless self-check: read state + safest write (fans->Auto). Zero risk.</summary>
    private static void Probe()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PredatorForge probe {DateTime.Now:o}");
        try
        {
            using var wmi = new AcerWmi();
            var (c, g) = wmi.GetFanBehavior();
            sb.AppendLine($"FanBehavior: CPU={c} GPU={g} | Profile={wmi.GetProfile()}");
            sb.AppendLine($"Supported profiles: {string.Join(", ", wmi.SupportedProfiles())}");
            sb.AppendLine($"EC sensors: CPUtemp={wmi.CpuTempC}C GPUtemp={wmi.GpuTempC}C " +
                          $"CPUfan={wmi.CpuFanRpm}rpm GPUfan={wmi.GpuFanRpm}rpm");
            wmi.SetFanBehavior(AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto);
            sb.AppendLine("WRITE test (fans -> Auto): OK");
        }
        catch (Exception ex) { sb.AppendLine("WMI ERROR: " + ex.Message); }
        try
        {
            using var s = new Sensors();
            s.Read();
            System.Threading.Thread.Sleep(600);
            var r = s.Read();
            sb.AppendLine($"Sensors: CPU={r.CpuTemp}C GPU={r.GpuTemp}C Fans=[{string.Join(",", r.FanRpm)}]");
        }
        catch (Exception ex) { sb.AppendLine("SENSOR ERROR: " + ex.Message); }
        try
        {
            using var bat = new BatteryHealth();
            sb.AppendLine($"BatteryHealth: available={bat.Available} limiter={bat.GetLimiter()?.ToString() ?? "unknown"}");
        }
        catch (Exception ex) { sb.AppendLine("BATTERY ERROR: " + ex.Message); }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-probe.txt"), sb.ToString());
    }

    /// <summary>
    /// Read-only discovery of the whole Acer firmware surface: every misc toggle,
    /// profile setting, LED/RGB zone, OC profile, and live telemetry (SysInfo read
    /// idle vs under CPU load — the field that moves IS the sensor).
    /// </summary>
    private static void Discover()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PredatorForge discover {DateTime.Now:o}");
        try
        {
            using var w = new AcerWmi();

            sb.AppendLine("\n== GetGamingMiscSetting ctrl 0x00..0x1F (status 0 only) ==");
            for (uint c = 0; c <= 0x1F; c++)
                TryRead(sb, w, "GetGamingMiscSetting", c,
                    o => $"val={(o >> 8) & 0xFF} raw=0x{o:X16}");

            sb.AppendLine("\n== GetGamingProfileSetting idx 0x00..0x0F ==");
            for (uint c = 0; c <= 0x0F; c++)
                TryRead(sb, w, "GetGamingProfileSetting", c, o => $"raw=0x{o:X16}");

            sb.AppendLine("\n== RGB/LED zones 0..4 ==");
            foreach (var m in new[] { "GetGamingKBBacklight", "GetGamingLED", "GetGamingRgbKb", "GetGamingLEDColor", "GetGamingLEDBehavior" })
                for (uint z = 0; z <= 4; z++)
                    TryRead(sb, w, m, z, o => $"raw=0x{o:X16}");

            sb.AppendLine("\n== CPU OC profile 0..3 ==");
            for (uint z = 0; z <= 3; z++)
                TryRead(sb, w, "GetCPUOverclockingProfile", z, o => $"raw=0x{o:X16}");

            // ---- live telemetry: idle vs CPU load ----
            uint[] cmds = { 0x00,0x01,0x02,0x03,0x04,0x05,0x0A,0x0B,0x0C,0x10,0x14,
                            0x0100,0x0200,0x0101,0x0201,0x0301,0x0401,0x0102,0x0202,0x0002,0x0003,0x0004 };
            var idle = new Dictionary<uint, ulong>();
            foreach (var c in cmds) { try { ulong o = w.GetSysInfoRaw(c); if ((o & 0xFF) == 0) idle[c] = o; } catch { } }

            using (var cts = new System.Threading.CancellationTokenSource())
            {
                for (int i = 0; i < Environment.ProcessorCount; i++)
                    Task.Run(() => { double x = 0; while (!cts.Token.IsCancellationRequested) x += Math.Sqrt(Math.PI); });
                System.Threading.Thread.Sleep(4500);
                var load = new Dictionary<uint, ulong>();
                foreach (var c in cmds) { try { load[c] = w.GetSysInfoRaw(c); } catch { } }
                cts.Cancel();

                sb.AppendLine("\n== GetGamingSysInfo idle vs LOAD (MUDOU = telemetria viva) ==");
                foreach (var c in cmds)
                {
                    ulong a = idle.GetValueOrDefault(c), b = load.GetValueOrDefault(c);
                    if (a == 0 && b == 0) continue;
                    sb.AppendLine($"  cmd=0x{c:X4} idle=0x{a:X16} load=0x{b:X16}{(a != b ? "  <<< MUDOU" : "")}");
                }
            }
        }
        catch (Exception ex) { sb.AppendLine("WMI ERROR: " + ex.Message); }

        // BIOS options (separate WMI class)
        sb.AppendLine("\n== AcerBiosConfigurationTool.GetBiosOptions ==");
        try
        {
            var scope = new System.Management.ManagementScope(@"\\.\root\wmi");
            using var se = new System.Management.ManagementObjectSearcher(
                scope, new System.Management.ObjectQuery("SELECT * FROM AcerBiosConfigurationTool"));
            foreach (System.Management.ManagementObject mo in se.Get())
            {
                using var p = mo.GetMethodParameters("GetBiosOptions");
                try
                {
                    using var r = mo.InvokeMethod("GetBiosOptions", p, null);
                    foreach (var prop in r.Properties) sb.AppendLine($"  {prop.Name} = {prop.Value}");
                }
                catch (Exception ex) { sb.AppendLine("  GetBiosOptions err: " + ex.Message); }
                break;
            }
        }
        catch (Exception ex) { sb.AppendLine("  bios tool: " + ex.Message); }

        File.WriteAllText(Path.Combine(Path.GetTempPath(), "predatorforge-discover.txt"), sb.ToString());
    }

    /// <summary>Render MainWindow (demo data) to a PNG off-screen so the layout can be reviewed.</summary>
    private static void Render()
    {
        var supported = new[]
        {
            AcerWmi.Profile.Quiet, AcerWmi.Profile.Balanced, AcerWmi.Profile.Performance,
            AcerWmi.Profile.Turbo, AcerWmi.Profile.Eco
        };
        var demo = new Snapshot(72, 64, 4200, 3850, 38, 61, 2355, 70, 87,
            AcerWmi.Profile.Performance, AcerWmi.FanMode.Auto, AcerWmi.FanMode.Auto,
            supported, false, true, "Equilibrado", "Manual");

        var demoSensors = new List<SensorGroup>
        {
            new("Intel Core i9-14900HX", "CPU", new List<SensorRow>
            {
                new("CPU Package", "78,0 °C", "41,0 °C", "100,0 °C"),
                new("Core Max", "76,0 °C", "40,0 °C", "99,0 °C"),
                new("CPU Total", "38 %", "2 %", "100 %"),
                new("Core #1 Clock", "5295 MHz", "800 MHz", "5295 MHz"),
                new("Package Power", "45,2 W", "6,1 W", "157,0 W"),
            }),
            new("NVIDIA GeForce RTX 4070 Laptop", "GPU", new List<SensorRow>
            {
                new("GPU Core", "61,0 °C", "44,0 °C", "71,0 °C"),
                new("GPU Hot Spot", "70,5 °C", "50,0 °C", "82,0 °C"),
                new("GPU Core Load", "33 %", "0 %", "99 %"),
                new("GPU Core Clock", "2355 MHz", "210 MHz", "2580 MHz"),
            }),
        };
        // Uma imagem por tela, em %TEMP%\predatorforge-render. Iluminacao e Sistema leem o
        // servico da Acer em segundo plano, por isso a espera antes da captura.
        // --render LARGURAxALTURA confere o desenho em outro tamanho de janela (ex.: 880x620, o minimo).
        var sizeArg = Environment.GetCommandLineArgs().FirstOrDefault(a => System.Text.RegularExpressions.Regex.IsMatch(a, @"^\d+x\d+$"));
        var outDir = Path.Combine(Path.GetTempPath(), "predatorforge-render" + (sizeArg == null ? "" : "-" + sizeArg));
        Directory.CreateDirectory(outDir);
        foreach (var panel in new[] { "Dash", "Sensors", "Fans", "Battery", "Light", "System", "Settings" })
        {
            var w = new MainWindow(null, demo, panel, demoSensors)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -4000,
                Top = -4000,
                ShowInTaskbar = false
            };
            if (sizeArg != null) { var wh = sizeArg.Split('x'); w.Width = int.Parse(wh[0]); w.Height = int.Parse(wh[1]); }
            w.Show();
            var until = DateTime.UtcNow.AddMilliseconds(panel is "Light" or "System" ? 3500 : 600);
            while (DateTime.UtcNow < until)
            {
                w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                System.Threading.Thread.Sleep(30);
            }
            void Shot(string name)
            {
                w.UpdateLayout();
                int width = (int)w.ActualWidth, height = (int)w.ActualHeight;
                var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
                    width, height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                rtb.Render(w);
                var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                using var fs = File.Create(Path.Combine(outDir, name + ".png"));
                enc.Save(fs);
            }
            Shot(panel);
            // --resize LARGURAxALTURA: the same window is resized and shot again ("depois de redimensionar").
            var resizeArg = Environment.GetCommandLineArgs().SkipWhile(a => a != "--resize").Skip(1).FirstOrDefault();
            if (resizeArg != null && System.Text.RegularExpressions.Regex.IsMatch(resizeArg, @"^\d+x\d+$"))
            {
                var rs = resizeArg.Split('x'); w.Width = int.Parse(rs[0]); w.Height = int.Parse(rs[1]);
                var settle = DateTime.UtcNow.AddMilliseconds(500);
                while (DateTime.UtcNow < settle) { w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); System.Threading.Thread.Sleep(30); }
                Shot(panel + "-depois-" + resizeArg);
            }
            w.Close();
        }
    }

    private static void TryRead(StringBuilder sb, AcerWmi w, string method, uint input, Func<ulong, string> fmt)
    {
        try
        {
            ulong o = w.CallRaw(method, input);
            if ((o & 0xFF) == 0) sb.AppendLine($"  {method}[0x{input:X2}] {fmt(o)}");
        }
        catch { }
    }
}

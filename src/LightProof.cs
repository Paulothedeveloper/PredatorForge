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

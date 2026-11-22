using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace PredatorForge;

/// <summary>
/// Telas de Iluminacao (teclado de 4 zonas) e Sistema (ajustes do servico de controle da Acer).
/// Tudo que grava no hardware roda fora da thread da interface e so mostra "confirmado" depois
/// da leitura de volta.
/// </summary>
public partial class MainWindow
{
    // ======================= ILUMINACAO =======================
    private readonly List<ToggleButton> _zoneBtns = new();
    private readonly string[] _zoneHex = { "F2542D", "F2542D", "F2542D", "F2542D" };
    private readonly List<(ToggleButton btn, AcerWmi.KbMode mode)> _effectBtns = new();
    private readonly List<(ToggleButton btn, int dir)> _dirBtns = new();
    private AcerWmi.KbMode _kbMode = AcerWmi.KbMode.Static;
    private int _kbDir = 1;

    private static readonly (string label, AcerWmi.KbMode mode)[] KbEffects =
    {
        ("Fixo", AcerWmi.KbMode.Static), ("Respirar", AcerWmi.KbMode.Breath), ("Neon", AcerWmi.KbMode.Neon),
        ("Onda", AcerWmi.KbMode.Wave), ("Shifting", AcerWmi.KbMode.Shifting), ("Zoom", AcerWmi.KbMode.Zoom),
    };

    private static Brush HexBrush(string hex) =>
        new SolidColorBrush(Color.FromRgb(Convert.ToByte(hex[..2], 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16)));

    private void BuildKbPanel()
    {
        var seg = (Style)FindResource("Seg");
        var zoneStyle = (Style)FindResource("ZoneTile");
        var lbl = (Style)FindResource("Lbl");

        for (int z = 0; z < AcerWmi.KbZones; z++)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock { Text = $"ZONA {z + 1}", Style = lbl });
            content.Children.Add(new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 0) });
            var b = new ToggleButton { Style = zoneStyle, Content = content, IsChecked = true, ToolTip = "Marcada = recebe a próxima cor escolhida" };
            _zoneBtns.Add(b);
            ZonePanel.Children.Add(b);
        }

        foreach (var sw in _swatches)
        {
            var hex = $"{sw.r:X2}{sw.g:X2}{sw.b:X2}";
            var b = new System.Windows.Controls.Button
            {
                Width = 52, Height = 36, Margin = new Thickness(0, 0, 8, 8), Cursor = System.Windows.Input.Cursors.Hand,
                Background = HexBrush(hex), BorderBrush = (Brush)FindResource("Stroke"), BorderThickness = new Thickness(1),
                ToolTip = sw.name, FocusVisualStyle = null, Template = SwatchTemplate(),
            };
            b.Click += (_, _) => SetSelectedZones(hex);
            KbSwatchPanel.Children.Add(b);
        }

        foreach (var (label, mode) in KbEffects)
        {
            var b = new ToggleButton { Content = label, Style = seg };
            var m = mode;
            b.Click += (_, _) => { _kbMode = m; ShowKbControls(); };
            _effectBtns.Add((b, mode));
            KbEffectPanel.Children.Add(b);
        }
        foreach (var (label, dir) in new[] { ("Para a esquerda", 1), ("Para a direita", 2) })
        {
            var b = new ToggleButton { Content = label, Style = seg, FontSize = 12 };
            var d = dir;
            b.Click += (_, _) => { _kbDir = d; ShowKbControls(); };
            _dirBtns.Add((b, dir));
            KbDirPanel.Children.Add(b);
        }

        KbBrightSlider.ValueChanged += (_, _) => KbBrightLbl.Text = $"BRILHO  {(int)KbBrightSlider.Value}%";
        KbSpeedSlider.ValueChanged += (_, _) => KbSpeedLbl.Text = $"VELOCIDADE  {(int)KbSpeedSlider.Value}";

        ShowZones();
        ShowKbControls();
        WireAgentToggle(Backlight30Chk, Backlight30Note, "BACKLIGHT_30S");
        ReloadKeyboard();
    }

    private void ShowZones()
    {
        for (int z = 0; z < _zoneBtns.Count; z++)
        {
            _zoneBtns[z].BorderBrush = HexBrush(_zoneHex[z]);
            ((TextBlock)((StackPanel)_zoneBtns[z].Content).Children[1]).Text = "#" + _zoneHex[z];
        }
    }

    private void ShowKbControls()
    {
        foreach (var (btn, mode) in _effectBtns) btn.IsChecked = mode == _kbMode;
        foreach (var (btn, dir) in _dirBtns) btn.IsChecked = dir == _kbDir;
        bool isStatic = _kbMode == AcerWmi.KbMode.Static;
        KbSpeedBox.IsEnabled = !isStatic;
        KbSpeedBox.Opacity = isStatic ? 0.4 : 1;
        bool wave = _kbMode == AcerWmi.KbMode.Wave;
        KbDirBox.IsEnabled = wave;
        KbDirBox.Opacity = wave ? 1 : 0.4;
        KbEffectNote.Text = isStatic ? "Cada zona fica com a própria cor."
            : KbZones.UsesColor(_kbMode) ? "Este efeito usa uma cor só: a da zona 1. As cores das outras zonas ficam guardadas."
            : "Este efeito usa as cores do próprio firmware. As cores das zonas ficam guardadas.";
    }

    private void SetSelectedZones(string hex)
    {
        bool any = false;
        for (int z = 0; z < _zoneBtns.Count; z++)
            if (_zoneBtns[z].IsChecked == true) { _zoneHex[z] = hex.ToUpperInvariant(); any = true; }
        KbHexNote.Text = any ? "" : "Marque pelo menos uma zona.";
        ShowZones();
    }

    private void KbHex_Click(object sender, RoutedEventArgs e)
    {
        var hex = KbHexBox.Text.Trim().TrimStart('#');
        if (!KbZones.IsHex(hex)) { KbHexNote.Text = "Use 6 dígitos hexadecimais, ex.: F2542D."; return; }
        SetSelectedZones(hex);
    }

    private void KbHex_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter) KbHex_Click(sender, e);
    }

    private void KbReload_Click(object sender, RoutedEventArgs e) => ReloadKeyboard();

    private async void ReloadKeyboard()
    {
        if (_engine == null) { KbStatus.Text = "Modo demonstração: sem conexão com o hardware."; return; }
        KbStatus.Text = "Lendo o teclado...";
        var st = await Task.Run(() => _engine.ReadKeyboard());
        if (st == null) { KbStatus.Text = "Não foi possível ler o teclado pelo firmware. Nada foi alterado."; return; }
        for (int z = 0; z < _zoneHex.Length; z++) _zoneHex[z] = st.Zones[z];
        _kbDir = st.Direction;
        // Brilho 0 na leitura nao quer dizer apagado: ja veio 0 com a onda de fabrica rodando.
        // O controle fica onde estava, senao um "Aplicar" logo em seguida gravaria brilho 0.
        if (st.Brightness > 0) KbBrightSlider.Value = st.Brightness;
        // Estado fixo le velocidade 0: nao e uma escolha, o controle fica onde estava.
        if (st.Speed > 0) KbSpeedSlider.Value = st.Speed;
        ShowZones();
        ShowKbControls();
        KbStatus.Text = $"Lido do firmware: cores das 4 zonas, brilho {st.Brightness}%"
                      + (st.Brightness == 0 ? " (valor pouco confiável enquanto outro programa da Acer comanda a luz; o controle de brilho não foi alterado)" : "")
                      + $", velocidade {st.Speed}. O firmware não informa qual efeito está ativo; o marcado é o último aplicado por este app.";
    }

    private async void KbApply_Click(object sender, RoutedEventArgs e)
    {
        if (_engine == null) { KbStatus.Text = "Modo demonstração: nada foi gravado."; return; }
        var want = new LightConfig
        {
            Kind = _kbMode == AcerWmi.KbMode.Static ? "static" : "builtin", Id = _kbMode.ToString(), Zones = (string[])_zoneHex.Clone(),
            Color1 = _zoneHex[0], KbSpeed = (int)KbSpeedSlider.Value, Direction = _kbDir, Brightness = (int)KbBrightSlider.Value,
        };
        KbApplyBtn.IsEnabled = false;
        KbStatus.Text = "Gravando no teclado...";
        var problem = await Task.Run(() => _engine.ApplyLight(want));
        KbApplyBtn.IsEnabled = true;
        KbStatus.Text = problem == null
            ? "Aplicado. A leitura do firmware confirmou cores, brilho" + (want.Kind == "static" ? "." : ", velocidade e direção. O efeito em si o firmware não informa: confira no teclado.")
            : "Não confirmado pela leitura: " + problem + ".";
    }

    // ======================= SISTEMA =======================
    private bool _sysBuilt;

    private static readonly (string fn, string title, string desc)[] SysToggles =
    {
        ("LCD_OVERDRIVE", "LCD Overdrive", "Acelera a resposta dos pixels da tela."),
        ("BOOT_SOUND", "Som e animação de boot", "O som e a animação da Acer ao ligar."),
        ("WIN_KEY", "Tecla Windows e menu", "Desligado = tecla Windows e tecla de menu travadas."),
        ("STICKY_KEY", "Teclas de aderência", "O atalho de teclas de aderência do Windows."),
        ("BATTERY_BOOST", "Battery Boost", "Recurso de economia na bateria."),
    };

    /// <summary>
    /// Liga um CheckBox a um ajuste liga/desliga do servico da Acer: le o estado, e a cada clique
    /// grava e confere por leitura. Se a leitura nao confirmar, a caixa volta ao que o servico diz.
    /// </summary>
    private async void WireAgentToggle(System.Windows.Controls.CheckBox chk, TextBlock note, string fn)
    {
        string Label(bool on) => on ? "Ligado" : "Desligado";
        bool? now = await Task.Run(() => AcerAgent.GetToggle(fn));
        chk.IsChecked = now == true;
        chk.IsEnabled = now != null;
        note.Text = now == null ? "Sem leitura: o recurso não existe neste modelo ou o serviço da Acer está parado." : Label(now.Value) + " (lido do serviço da Acer).";
        chk.Click += async (_, _) =>
        {
            bool want = chk.IsChecked == true;
            chk.IsEnabled = false;
            note.Text = "Gravando...";
            bool ok = await Task.Run(() => AcerAgent.SetToggle(fn, want));
            bool? after = await Task.Run(() => AcerAgent.GetToggle(fn));
            chk.IsChecked = after ?? !want;
            chk.IsEnabled = after != null;
            note.Text = ok ? Label(want) + " · confirmado pela leitura."
                : after == null ? "Não confirmado: o serviço da Acer parou de responder."
                : "Não confirmado: o serviço continua informando " + Label(after.Value).ToLowerInvariant() + ".";
        };
    }

    private FrameworkElement AgentRow(string title, string desc, out TextBlock note, System.Windows.Controls.CheckBox? chk)
    {
        var grid = new Grid { Margin = new Thickness(0, 12, 0, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, Foreground = (Brush)FindResource("Fg"), FontSize = 15, FontWeight = FontWeights.SemiBold });
        text.Children.Add(new TextBlock { Text = desc, Foreground = (Brush)FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
        note = new TextBlock { Text = "Lendo...", Foreground = (Brush)FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
        text.Children.Add(note);
        grid.Children.Add(text);
        if (chk != null)
        {
            chk.VerticalAlignment = VerticalAlignment.Center;
            chk.Margin = new Thickness(18, 0, 0, 0);
            chk.IsEnabled = false;
            Grid.SetColumn(chk, 1);
            grid.Children.Add(chk);
        }
        return new Border { BorderBrush = (Brush)FindResource("Stroke"), BorderThickness = new Thickness(0, 0, 0, 1), Child = grid };
    }

    private async void BuildSystemPanel()
    {
        if (_sysBuilt) return;
        _sysBuilt = true;

        foreach (var (fn, title, desc) in SysToggles)
        {
            var chk = new System.Windows.Controls.CheckBox { ToolTip = title };
            AgentList.Children.Add(AgentRow(title, desc, out var note, chk));
            WireAgentToggle(chk, note, fn);
        }

        AgentReadOnlyList.Children.Add(AgentRow("Modo de GPU", "Um valor errado aqui pode deixar o notebook sem vídeo. Este app só lê.", out var gpuNote, null));
        AgentReadOnlyList.Children.Add(AgentRow("Logo de boot personalizado", "Grava na área de boot do firmware. Este app só lê.", out var logoNote, null));
        AgentReadOnlyList.Children.Add(AgentRow("Overclock, carga USB com o PC desligado e botão Turbo", "Consultados no serviço da Acer.", out var absentNote, null));

        var (ver, gpu, logo, absent) = await Task.Run(() =>
        {
            string? v = AcerAgent.Version();
            string g = "Sem leitura.";
            try
            {
                if ((AcerAgent.ReadData("GPU_MODE") as System.Text.Json.Nodes.JsonObject)?["mode"]?.ToString() is { } m)
                    g = $"Valor atual: {m}. O significado de cada valor ainda não foi mapeado.";
            }
            catch { }
            string l = "Sem leitura.";
            try
            {
                if (AcerAgent.ReadData("SUPPORT_CUSTOM_BOOT_LOGO", capability: true) is System.Text.Json.Nodes.JsonArray a && a.Count >= 2)
                    l = a[0]?.ToString() == "1" ? $"Existe neste modelo (imagem de {a[1]?.ToString().Replace(",", " × ")})." : "Não existe neste modelo.";
            }
            catch { }
            var missing = new List<string>();
            if (v != null)
            {
                if (AcerAgent.ReadData("OVERCLOCKING_MODE") == null) missing.Add("overclock");
                if (AcerAgent.ReadData("USB_CONTROL") == null) missing.Add("carga USB desligado");
                if (AcerAgent.ReadData("TURBO_BUTTON_STATUS") == null) missing.Add("botão Turbo");
            }
            string ab = v == null ? "Sem leitura." : missing.Count == 0 ? "O serviço informa que existem neste modelo; ainda sem controle neste app."
                : "Não existem neste modelo: " + string.Join(", ", missing) + ".";
            return (v, g, l, ab);
        });

        AgentStatus.Text = ver == null
            ? "O serviço de controle da Acer (AcerAgentService) não respondeu. Os recursos abaixo ficam indisponíveis; nada é gravado."
            : $"Serviço de controle da Acer {ver}. Cada clique é gravado e conferido por leitura antes de aparecer como confirmado.";
        gpuNote.Text = gpu; logoNote.Text = logo; absentNote.Text = absent;
    }
}

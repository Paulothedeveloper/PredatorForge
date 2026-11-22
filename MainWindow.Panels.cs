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
    private async void WireAgentToggle(RockerSwitch sw, TextBlock note, string fn)
    {
        string Label(bool on) => on ? "Ligado" : "Desligado";
        bool? now = await Task.Run(() => AcerAgent.GetToggle(fn));
        sw.IsOn = now == true;
        sw.State = now == null ? SwitchState.Locked : SwitchState.Idle;
        note.Text = now == null ? "Só leitura: o recurso não existe neste modelo ou o serviço da Acer está parado." : Label(now.Value) + " (lido do serviço da Acer).";
        sw.Requested += async want =>
        {
            sw.State = SwitchState.Pending;   // the face stays "checking" until the read-back answers
            note.Text = "conferindo...";
            bool ok = await Task.Run(() => AcerAgent.SetToggle(fn, want));
            bool? after = await Task.Run(() => AcerAgent.GetToggle(fn));
            if (after != null) sw.IsOn = after.Value;
            sw.State = ok ? SwitchState.Idle : SwitchState.Refused;
            note.Text = ok ? Label(want) + " · confirmado pela leitura."
                : after == null ? "Recusado: o serviço da Acer parou de responder."
                : "Recusado: o serviço continua informando " + Label(after.Value).ToLowerInvariant() + ".";
        };
    }

    private FrameworkElement AgentRow(string title, string desc, out TextBlock note, RockerSwitch? chk)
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
            var chk = new RockerSwitch { ToolTip = title };
            System.Windows.Automation.AutomationProperties.SetName(chk, title);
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

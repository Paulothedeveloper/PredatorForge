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

    private static readonly (string fn, string titleKey, string descKey)[] SysToggles =
    {
        ("LCD_OVERDRIVE", "sys.lcd_overdrive", "sys.acelera_a_resposta_dos_pixels"),
        ("BOOT_SOUND", "sys.som_e_animacao_de_boot", "sys.o_som_e_a_animacao"),
        ("WIN_KEY", "sys.tecla_windows_e_menu", "sys.desligado_tecla_windows_e_tecla"),
        ("STICKY_KEY", "sys.teclas_de_aderencia", "sys.o_atalho_de_teclas_de"),
        ("BATTERY_BOOST", "sys.battery_boost", "sys.recurso_de_economia_na_bateria"),
    };

    /// <summary>
    /// Liga um RockerSwitch a um ajuste liga/desliga do servico da Acer: le o estado, e a cada clique
    /// grava e confere por leitura. Se a leitura nao confirmar, a chave volta ao que o servico diz.
    /// </summary>
    private async void WireAgentToggle(RockerSwitch sw, TextBlock note, string fn)
    {
        string Label(bool on) => on ? Loc.T("sys.ligado") : Loc.T("sys.desligado");
        bool? now = await Task.Run(() => AcerAgent.GetToggle(fn));
        sw.IsOn = now == true;
        sw.State = now == null ? SwitchState.Locked : SwitchState.Idle;
        note.Text = now == null ? Loc.T("sys.so_leitura_o_recurso_nao") : Label(now.Value) + Loc.T("sys.lido_do_servico_da_acer");
        sw.Requested += async want =>
        {
            sw.State = SwitchState.Pending;   // the face stays "checking" until the read-back answers
            note.Text = "conferindo...";
            bool ok = await Task.Run(() => AcerAgent.SetToggle(fn, want));
            bool? after = await Task.Run(() => AcerAgent.GetToggle(fn));
            if (after != null) sw.IsOn = after.Value;
            sw.State = ok ? SwitchState.Idle : SwitchState.Refused;
            note.Text = ok ? Label(want) + Loc.T("sys.confirmado_pela_leitura")
                : after == null ? Loc.T("sys.recusado_o_servico_da_acer")
                : Loc.T("sys.recusado_o_servico_continua_informando") + Label(after.Value).ToLowerInvariant() + ".";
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

        foreach (var (fn, titleKey, descKey) in SysToggles)
        {
            string title = Loc.T(titleKey), desc = Loc.T(descKey);
            var chk = new RockerSwitch { ToolTip = title };
            System.Windows.Automation.AutomationProperties.SetName(chk, title);
            AgentList.Children.Add(AgentRow(title, desc, out var note, chk));
            WireAgentToggle(chk, note, fn);
        }

        AgentReadOnlyList.Children.Add(AgentRow(Loc.T("sys.modo_de_gpu"), Loc.T("sys.um_valor_errado_aqui_pode"), out var gpuNote, null));
        AgentReadOnlyList.Children.Add(AgentRow(Loc.T("sys.logo_de_boot_personalizado"), Loc.T("sys.grava_na_area_de_boot"), out var logoNote, null));
        AgentReadOnlyList.Children.Add(AgentRow(Loc.T("sys.overclock_carga_usb_com_o"), Loc.T("sys.consultados_no_servico_da_acer"), out var absentNote, null));

        var (ver, gpu, logo, absent) = await Task.Run(() =>
        {
            string? v = AcerAgent.Version();
            string g = Loc.T("sys.sem_leitura");
            try
            {
                if ((AcerAgent.ReadData("GPU_MODE") as System.Text.Json.Nodes.JsonObject)?["mode"]?.ToString() is { } m)
                    g = Loc.T("sys.valor_atual_o_significado_de", (object)(m));
            }
            catch { }
            string l = Loc.T("sys.sem_leitura");
            try
            {
                if (AcerAgent.ReadData("SUPPORT_CUSTOM_BOOT_LOGO", capability: true) is System.Text.Json.Nodes.JsonArray a && a.Count >= 2)
                    l = a[0]?.ToString() == "1" ? $"Existe neste modelo (imagem de {a[1]?.ToString().Replace(",", " × ")})." : Loc.T("sys.nao_existe_neste_modelo");
            }
            catch { }
            var missing = new List<string>();
            if (v != null)
            {
                if (AcerAgent.ReadData("OVERCLOCKING_MODE") == null) missing.Add("overclock");
                if (AcerAgent.ReadData("USB_CONTROL") == null) missing.Add(Loc.T("sys.carga_usb_desligado"));
                if (AcerAgent.ReadData("TURBO_BUTTON_STATUS") == null) missing.Add(Loc.T("sys.botao_turbo"));
            }
            string ab = v == null ? Loc.T("sys.sem_leitura") : missing.Count == 0 ? Loc.T("sys.o_servico_informa_que_existem")
                : Loc.T("sys.nao_existem_neste_modelo") + string.Join(", ", missing) + ".";
            return (v, g, l, ab);
        });

        AgentStatus.Text = ver == null
            ? Loc.T("sys.o_servico_de_controle_da")
            : Loc.T("sys.servico_de_controle_da_acer", (object)(ver));
        gpuNote.Text = gpu; logoNote.Text = logo; absentNote.Text = absent;
    }
}

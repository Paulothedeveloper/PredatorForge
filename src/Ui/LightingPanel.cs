using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

using Point = System.Windows.Point;
using Size = System.Windows.Size;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using ComboBox = System.Windows.Controls.ComboBox;
using TextBox = System.Windows.Controls.TextBox;
using Button = System.Windows.Controls.Button;

using Pen = System.Windows.Media.Pen;
using Cursors = System.Windows.Input.Cursors;
using FlowDirection = System.Windows.FlowDirection;
using Orientation = System.Windows.Controls.Orientation;
using PredatorForge.Ui;

namespace PredatorForge;

/// <summary>
/// The Lighting screen, built from code so its looks can be replaced without touching the logic (the approved drawing comes from
/// docs/ui-codex/v2/rascunhos/pf-iluminacao.html). Everything shown comes from the Engine: the keyboard is drawn from the frames of the
/// same ZoneStreamer that writes to the real one. Hardware writes run off the UI thread; the preview stops when the window is hidden.
/// </summary>
public sealed class LightingPanel : StackPanel
{
    private sealed record EffectItem(string Kind, string Id, string Name, string Group, int Colors, bool Audio, bool Keys)
    {
        public override string ToString() => Name;
    }

    private static readonly string[] GroupOrder = { "Básico", "Do teclado (roda sozinho)", "Animados", "Natureza", "Música", "Digitação", "Seus" };
    private static readonly (string name, string hex)[] Palette =
    {
        ("Brasa", "F2542D"), ("Papel", "ECE6DA"), ("Vermelho", "FF0000"), ("Amarelo", "FFC800"), ("Verde", "00FF00"),
        ("Ciano", "00FFFF"), ("Azul", "0050FF"), ("Roxo", "A000FF"), ("Rosa", "FF00A0"), ("Preto", "000000"),
    };

    private readonly Engine? _engine;
    private readonly FrameworkElement _res;
    private LightConfig _draft;
    private readonly KeyboardView _view = new() { MinHeight = 150 };
    private readonly DispatcherTimer _frames = new() { Interval = TimeSpan.FromMilliseconds(100 ) };
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly ComboBox _effect = new() { MinWidth = 260, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
    private readonly TextBlock _effectNote = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 6, 0, 10) };
    private readonly ComboBox _paintTarget = new() { MinWidth = 130 };
    private readonly Slider _bright = new() { Minimum = 0, Maximum = 100, Value = 100 };
    private readonly Slider _speed = new() { Minimum = 1, Maximum = 9, Value = 5, IsSnapToTickEnabled = true, TickFrequency = 1 };
    private readonly TextBlock _brightLbl = new(), _speedLbl = new(), _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly ComboBox _direction = new() { MinWidth = 160 }, _overlay = new() { MinWidth = 200 };
    private readonly TextBox _hex = new() { Width = 96, MaxLength = 6, CharacterCasing = System.Windows.Controls.CharacterCasing.Upper };
    private readonly RockerSwitch _auto = new();
    private readonly StackPanel _colorBox = new(), _dirBox = new(), _overlayBox = new(), _speedBox = new();
    private readonly ComboBox _presets = new() { MinWidth = 200 };
    private readonly TextBox _presetName = new() { Width = 180, MaxLength = 24 };
    private readonly StackPanel _rulesBox = new();
    private bool _loading, _hidden = true;
    private List<EffectItem> _items = new();

    public LightingPanel(Engine? engine, FrameworkElement resources)
    {
        _engine = engine; _res = resources;
        _draft = (engine?.Light ?? new LightConfig()).Clone();
        Margin = new Thickness(0, 0, 0, 8);
        Brush Fg() => (Brush)_res.FindResource("Fg");
        foreach (var t in new[] { _effectNote, _brightLbl, _speedLbl }) t.Foreground = (Brush)_res.FindResource("Muted");
        _status.Foreground = Fg();

        BuildEffectList();
        Children.Add(Tile(PreviewTile()));
        Children.Add(Tile(EffectTile()));
        Children.Add(Tile(ProfilesTile()));
        Children.Add(Tile(KeyboardTile()));
        Children.Add(Tile(RulesTile()));
        var notice = new Border { Style = (Style)_res.FindResource("Notice"), Margin = new Thickness(0, 0, 0, 14), Child = _status };
        Children.Add(notice);

        _frames.Tick += (_, _) => Tick();
        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = ApplyAsync(); };
        IsVisibleChanged += (_, _) => Visibility_Changed();
        Loaded += (_, _) =>
        {
            if (Window.GetWindow(this) is { } w) w.StateChanged += (_, _) => Visibility_Changed();
            Visibility_Changed();
        };
        Unloaded += (_, _) => Halt();

        LoadFromDraft();
        _view.ZoneClicked += (zone, add) =>
        {
            var sel = _view.Selection.ToList();
            if (add) { if (!sel.Remove(zone)) sel.Add(zone); } else { sel.Clear(); sel.Add(zone); }
            _view.SetSelection(sel);
            _status.Text = sel.Count == 0 ? "Nenhuma zona marcada." : "Zonas marcadas: " + string.Join(", ", sel.Select(z => z + 1).OrderBy(z => z)) + ". Escolha uma cor para pintá-las (Ctrl+clique marca várias).";
        };
        if (engine == null) _status.Text = "Modo demonstração: o teclado desenhado mostra a escolha, nada é gravado.";
        else if (!engine.KeyboardAvailable) _status.Text = "Sem o controle Acer neste PC: a prévia funciona, o teclado não é alterado.";
        else _status.Text = "Escolha um efeito: ele aparece no teclado desenhado e é aplicado no teclado real em instantes.";
    }

    // ---------------- building blocks ----------------

    private Border Tile(UIElement content) => new() { Style = (Style)_res.FindResource("Tile"), Margin = new Thickness(0, 0, 0, 14), Child = content };
    private TextBlock Label(string text) => new() { Text = text, Style = (Style)_res.FindResource("Lbl"), Margin = new Thickness(0, 0, 0, 6) };
    private Button Btn(string text, Action click, bool primary = false)
    {
        var b = new Button { Content = text, Style = (Style)_res.FindResource(primary ? "PrimaryBtn" : "Ghost"), Margin = new Thickness(0, 0, 10, 0), FontSize = 12 };
        b.Click += (_, _) => click();
        return b;
    }

    private UIElement SwitchRow(string title, string desc, RockerSwitch sw, out TextBlock note)
    {
        var grid = new Grid { Margin = new Thickness(0, 8, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, Foreground = (Brush)_res.FindResource("Fg"), FontSize = 14, FontWeight = FontWeights.SemiBold });
        text.Children.Add(new TextBlock { Text = desc, Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        note = new TextBlock { Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        text.Children.Add(note);
        grid.Children.Add(text);
        sw.VerticalAlignment = VerticalAlignment.Center; sw.Margin = new Thickness(18, 0, 0, 0);
        System.Windows.Automation.AutomationProperties.SetName(sw, title);
        System.Windows.Automation.AutomationProperties.SetHelpText(sw, desc);
        Grid.SetColumn(sw, 1); grid.Children.Add(sw);
        return grid;
    }

    /// <summary>
    /// The click only asks. The switch waits (face fixed) until <paramref name="set"/> answers: null = done, text = why it was refused.
    /// </summary>
    private static void Wire(RockerSwitch sw, TextBlock note, Func<bool, string?> set)
    {
        sw.Requested += async want =>
        {
            sw.State = SwitchState.Pending; note.Text = "conferindo...";
            string? error;
            try { error = await Task.Run(() => set(want)); } catch (Exception e) { error = e.Message; }
            if (error == null) { sw.IsOn = want; sw.State = SwitchState.Idle; note.Text = ""; }
            else { sw.State = SwitchState.Refused; note.Text = error + " Continua " + (sw.IsOn ? "ligado" : "desligado") + "."; }
        };
    }

    private void BuildEffectList()
    {
        _items = new List<EffectItem> { new("static", "", "Cor fixa por zona", GroupOrder[0], 0, false, false) };
        foreach (var (label, mode) in new[] { ("Respirar", AcerWmi.KbMode.Breath), ("Neon", AcerWmi.KbMode.Neon), ("Onda", AcerWmi.KbMode.Wave), ("Shifting", AcerWmi.KbMode.Shifting), ("Zoom", AcerWmi.KbMode.Zoom) })
            _items.Add(new("builtin", mode.ToString(), label, GroupOrder[1], KbZones.UsesColor(mode) ? 1 : 0, false, false));
        foreach (var fx in ZoneFx.CreateAll()) _items.Add(new("fx", fx.Id, fx.Name, fx.Group, fx.ColorsUsed, fx.UsesAudio, fx.UsesKeys));
        _items.Add(new("fx", SequenceFx.FxId, "Sequência dos seus perfis", GroupOrder[6], 0, false, false));
        _effect.ItemsSource = _items.OrderBy(i => Array.IndexOf(GroupOrder, i.Group)).ToList();
        var cv = new ListCollectionView((System.Collections.IList)_effect.ItemsSource);
        cv.GroupDescriptions.Add(new PropertyGroupDescription(nameof(EffectItem.Group)));
        _effect.ItemsSource = cv;
        _effect.GroupStyle.Add(new GroupStyle
        {
            HeaderTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><TextBlock Text='{Binding Name}' FontWeight='Bold' FontSize='11' Margin='4,8,0,2' Opacity='0.7'/></DataTemplate>"),
        });
        _effect.SelectionChanged += (_, _) =>
        {
            if (_loading || _effect.SelectedItem is not EffectItem it) return;
            _draft.Kind = it.Kind; _draft.Id = it.Id;
            if (it.Kind == "fx" && it.Id.StartsWith("nitro-type") ) _draft.Overlay = "";
            Changed();
            Reveal();
        };
    }

    private UIElement PreviewTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("TECLADO · PRÉVIA AO VIVO"));
        var layoutRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        layoutRow.Children.Add(new TextBlock { Text = "Layout desenhado:", Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var layoutBox = new ComboBox { ItemsSource = KeyboardLayout.Names, MinWidth = 110 };
        _view.LayoutName = _engine?.KeyboardLayoutName ?? "ABNT2";
        layoutBox.SelectedItem = _view.LayoutName;
        layoutBox.SelectionChanged += (_, _) => { if (layoutBox.SelectedItem is string n) { _view.LayoutName = n; if (_engine != null) _engine.KeyboardLayoutName = n; } };
        layoutRow.Children.Add(layoutBox);
        s.Children.Add(layoutRow);
        s.Children.Add(_view);
        s.Children.Add(new TextBlock
        {
            Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
            Text = "As teclas mostram a cor da zona em que estão (quatro zonas, da esquerda para a direita; setas e bloco numérico na zona 4). Os limites das zonas no desenho ainda não foram conferidos neste teclado. "
                 + "Os efeitos do aplicativo usam os mesmos quadros que vão ao teclado. Os efeitos do próprio teclado (grupo \"roda sozinho\") têm prévia aproximada: o resultado real só se vê no teclado.",
        });
        return s;
    }

    private UIElement EffectTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("EFEITO"));
        s.Children.Add(_effect);
        s.Children.Add(_effectNote);

        // colours
        _colorBox.Children.Add(Label("COR"));
        var wrap = new WrapPanel();
        foreach (var (name, hex) in Palette)
        {
            var b = new Button
            {
                Width = 44, Height = 30, Margin = new Thickness(0, 0, 8, 8), ToolTip = name, Cursor = System.Windows.Input.Cursors.Hand, FocusVisualStyle = null,
                Background = new SolidColorBrush(Color.FromRgb(Convert.ToByte(hex[..2], 16), Convert.ToByte(hex[2..4], 16), Convert.ToByte(hex[4..], 16))),
                BorderBrush = (Brush)_res.FindResource("Stroke"), BorderThickness = new Thickness(1),
            };
            b.Template = Swatch();
            var h = hex; b.Click += (_, _) => Paint(h);
            wrap.Children.Add(b);
        }
        _colorBox.Children.Add(wrap);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        _paintTarget.ItemsSource = new[] { "Zonas marcadas", "Cor 1", "Cor 2" };
        _paintTarget.SelectedIndex = 0;
        row.Children.Add(new TextBlock { Text = "Pintar:", Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        row.Children.Add(_paintTarget);
        row.Children.Add(new TextBlock { Text = "#", Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 4, 0) });
        row.Children.Add(_hex);
        row.Children.Add(Btn("Usar esta cor", () => { if (KbZones.IsHex(_hex.Text)) Paint(_hex.Text); else _status.Text = "Use 6 dígitos hexadecimais, ex.: F2542D."; }));
        _hex.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && KbZones.IsHex(_hex.Text)) Paint(_hex.Text); };
        _colorBox.Children.Add(row);
        var autoRow = SwitchRow("Cor automática", "Arco-íris que flui em vez da cor 1 (efeitos que usam cor).", _auto, out var autoNote);
        Wire(_auto, autoNote, want => { _draft.AutoColor = want; Dispatcher.Invoke(Changed); return null; });
        _colorBox.Children.Add(autoRow);
        s.Children.Add(_colorBox);

        // sliders
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
        var b1 = new StackPanel(); b1.Children.Add(_brightLbl); b1.Children.Add(_bright);
        Grid.SetColumn(b1, 0); grid.Children.Add(b1);
        _speedBox.Children.Add(_speedLbl); _speedBox.Children.Add(_speed);
        Grid.SetColumn(_speedBox, 2); grid.Children.Add(_speedBox);
        s.Children.Add(grid);
        _bright.ValueChanged += (_, _) => { _brightLbl.Text = $"BRILHO  {(int)_bright.Value}%"; if (_loading) return; _draft.Brightness = (int)_bright.Value; _view.Brightness = _draft.Brightness; Changed(); };
        _speed.ValueChanged += (_, _) =>
        {
            if (_loading) return;
            if (_draft.Kind == "fx") _draft.FxSpeed = Math.Round(_speed.Value, 2); else _draft.KbSpeed = (int)_speed.Value;
            _speedLbl.Text = SpeedText(); Changed();
        };

        _dirBox.Children.Add(Label("DIREÇÃO DA ONDA"));
        _direction.ItemsSource = new[] { "Para a esquerda", "Para a direita" };
        _direction.SelectionChanged += (_, _) => { if (_loading) return; _draft.Direction = _direction.SelectedIndex == 1 ? 2 : 1; Changed(); };
        _dirBox.Children.Add(_direction);
        s.Children.Add(_dirBox);

        _overlayBox.Children.Add(Label("DIGITAÇÃO POR CIMA"));
        _overlay.ItemsSource = new[] { "Nenhuma" }.Concat(ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).Select(f => f.Name)).ToList();
        _overlay.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            var typing = ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).ToList();
            _draft.Overlay = _overlay.SelectedIndex <= 0 ? "" : typing[_overlay.SelectedIndex - 1].Id;
            Changed();
        };
        _overlayBox.Children.Add(_overlay);
        _overlayBox.Children.Add(new TextBlock { Text = "Um efeito de digitação desenhado por cima do efeito escolhido.", Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 4, 0, 0) });
        s.Children.Add(_overlayBox);
        return s;
    }

    private static ControlTemplate Swatch()
    {
        var t = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        t.VisualTree = border;
        return t;
    }

    private UIElement ProfilesTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("PERFIS DE LUZ"));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_presets);
        row.Children.Add(new TextBlock { Width = 10 });
        row.Children.Add(Btn("Carregar", LoadPreset));
        row.Children.Add(Btn("Apagar", DeletePreset));
        s.Children.Add(row);
        var save = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        save.Children.Add(_presetName);
        save.Children.Add(new TextBlock { Width = 10 });
        save.Children.Add(Btn("Salvar o que está na tela", SavePreset, primary: true));
        s.Children.Add(save);
        s.Children.Add(new TextBlock
        {
            Text = "Um perfil guarda o efeito, as cores, a velocidade, o brilho e a direção. Até 24. A \"Sequência\" toca em ordem os perfis de cor fixa.",
            Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
        });
        RefreshPresets();
        return s;
    }

    private readonly RockerSwitch _output = new(), _show = new(), _onStart = new(), _off30 = new();

    private UIElement KeyboardTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("TECLADO"));
        s.Children.Add(SwitchRow("Controlar o teclado", "Desligado = só prévia: a tela mostra o efeito e o teclado fica como está.", _output, out var n1));
        Wire(_output, n1, want => _engine?.SetLightOutput(want));
        s.Children.Add(SwitchRow("Show de luzes ao abrir", "Alguns segundos de luzes de festa quando o app abre (pisca forte e dá clarões brancos); depois volta ao seu efeito.", _show, out var n2));
        Wire(_show, n2, want => { if (_engine != null) _engine.StartupShowEnabled = want; return null; });
        s.Children.Add(SwitchRow("Aplicar a luz ao iniciar", "Reaplica a luz salva quando o app abre (cor fixa e efeitos do teclado também).", _onStart, out var n3));
        Wire(_onStart, n3, want => { if (_engine != null) _engine.LightOnStart = want; return null; });
        s.Children.Add(SwitchRow("Apagar a luz após 30 s sem uso", "Ajuste do serviço da Acer, conferido por leitura.", _off30, out var n4));
        Wire(_off30, n4, want => AcerAgent.SetToggle("BACKLIGHT_30S", want) ? null : "O serviço da Acer não confirmou.");
        var buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(Btn("Apagar as luzes", () => RunAction("Apagando as luzes...", () => _engine?.LightsOff(), "Luzes apagadas (leitura confirmou).")));
        buttons.Children.Add(Btn("Devolver ao teclado (onda de fábrica)", () => RunAction("Devolvendo...", () => _engine?.HandBackToKeyboard(), "O teclado voltou à onda de fábrica.")));
        buttons.Children.Add(Btn("Tocar o show de abertura", () => { if (_engine?.PlayStartupShow() != true) _status.Text = "Não foi possível tocar o show (teclado indisponível ou só prévia)."; else _status.Text = "Show tocando (6,6 s); depois volta a luz salva."; }));
        s.Children.Add(buttons);

        // initial states, read off the UI thread
        _output.IsOn = _engine?.LightOutput ?? true;
        _show.IsOn = _engine?.StartupShowEnabled ?? false;
        _onStart.IsOn = _engine?.LightOnStart ?? true;
        if (_engine == null) { foreach (var sw in new[] { _output, _show, _onStart, _off30 }) sw.State = SwitchState.Locked; }
        else _ = Task.Run(() => AcerAgent.GetToggle("BACKLIGHT_30S")).ContinueWith(t => Dispatcher.Invoke(() =>
        {
            if (t.Result is { } v) _off30.IsOn = v; else { _off30.State = SwitchState.Locked; n4.Text = "Só leitura: o recurso não existe neste modelo ou o serviço da Acer está parado."; }
        }));
        return s;
    }

    private UIElement RulesTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("AUTOMAÇÕES DE LUZ"));
        s.Children.Add(new TextBlock
        {
            Text = "Enquanto a condição valer, a luz usa o perfil escolhido; quando deixa de valer, volta à sua escolha. A primeira regra da lista que valer ganha.",
            Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
        });
        s.Children.Add(_rulesBox);
        s.Children.Add(Btn("Adicionar regra", () => { var r = _engine?.LightRules.ToList() ?? new(); if (r.Count >= 12) return; r.Add(new LightRule()); _engine?.SetLightRules(r); BuildRules(); }));
        BuildRules();
        return s;
    }

    private void BuildRules()
    {
        _rulesBox.Children.Clear();
        var rules = _engine?.LightRules.ToList() ?? new List<LightRule>();
        if (rules.Count == 0) _rulesBox.Children.Add(new TextBlock { Text = "Nenhuma regra ainda.", Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 0, 0, 8) });
        void Save() => _engine?.SetLightRules(rules);
        foreach (var rule in rules)
        {
            var r = rule;
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            for (int i = 0; i < 5; i++) row.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? GridLength.Auto : GridLength.Auto });
            var sw = new RockerSwitch { IsOn = r.Enabled, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(sw, "Regra ligada");
            sw.Requested += want => { r.Enabled = want; sw.IsOn = want; Save(); };
            var trig = new ComboBox { ItemsSource = LightAutomation.Triggers.Select(LightAutomation.TriggerLabel).ToList(), SelectedIndex = Math.Max(0, Array.IndexOf(LightAutomation.Triggers, r.Trigger)), Margin = new Thickness(0, 0, 10, 0), MinWidth = 150 };
            var arg = new TextBox { Width = 120, Text = r.Trigger == "idle" ? r.IdleMinutes.ToString() : r.App, Margin = new Thickness(0, 0, 10, 0), ToolTip = "Programa (ex.: Resolve) ou minutos sem uso", Visibility = r.Trigger is "app" or "idle" ? Visibility.Visible : Visibility.Hidden };
            var names = new List<string> { "Apagar as luzes" }; names.AddRange((_engine?.LightPresets ?? Array.Empty<LightPreset>()).Select(p => p.Name));
            var preset = new ComboBox { ItemsSource = names, SelectedIndex = r.Preset == LightAutomation.LightsOff ? 0 : Math.Max(0, names.IndexOf(r.Preset)), MinWidth = 160, Margin = new Thickness(0, 0, 10, 0) };
            trig.SelectionChanged += (_, _) => { r.Trigger = LightAutomation.Triggers[Math.Max(0, trig.SelectedIndex)]; arg.Visibility = r.Trigger is "app" or "idle" ? Visibility.Visible : Visibility.Hidden; arg.Text = r.Trigger == "idle" ? r.IdleMinutes.ToString() : r.App; Save(); };
            arg.LostFocus += (_, _) => { if (r.Trigger == "idle") { if (int.TryParse(arg.Text, out var m)) r.IdleMinutes = Math.Clamp(m, 1, 240); arg.Text = r.IdleMinutes.ToString(); } else r.App = arg.Text.Trim(); Save(); };
            preset.SelectionChanged += (_, _) => { r.Preset = preset.SelectedIndex <= 0 ? LightAutomation.LightsOff : names[preset.SelectedIndex]; Save(); };
            var del = Btn("Remover", () => { rules.Remove(r); Save(); BuildRules(); });
            var els = new UIElement[] { sw, trig, arg, preset, del };
            for (int i = 0; i < els.Length; i++) { Grid.SetColumn(els[i], i); row.Children.Add(els[i]); }
            _rulesBox.Children.Add(row);
        }
    }

    // ---------------- behaviour ----------------

    private string SpeedText() => _draft.Kind == "fx" ? $"VELOCIDADE  {_draft.FxSpeed:0.##}×" : $"VELOCIDADE  {_draft.KbSpeed}";

    private EffectItem CurrentItem => _items.FirstOrDefault(i => i.Kind == _draft.Kind && (i.Kind == "static" || i.Id == _draft.Id)) ?? _items[0];

    private void LoadFromDraft()
    {
        _loading = true;
        var item = CurrentItem;
        _effect.SelectedItem = item;
        _bright.Value = _draft.Brightness; _brightLbl.Text = $"BRILHO  {_draft.Brightness}%"; _view.Brightness = _draft.Brightness;
        _auto.IsOn = _draft.AutoColor;
        _direction.SelectedIndex = _draft.Direction == 2 ? 1 : 0;
        var typing = ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).Select(f => f.Id).ToList();
        _overlay.SelectedIndex = _draft.Overlay.Length == 0 ? 0 : Math.Max(0, typing.IndexOf(_draft.Overlay) + 1);
        _view.SetSelection(new[] { 0, 1, 2, 3 });
        _loading = false;
        Reveal();
        _engine?.SetLightPreview(_draft);
        _view.Frame = _engine?.LightFrame(_draft) ?? _draft.Zones.Select(Rgb.Parse).ToArray();
    }

    /// <summary>Shows only the controls the chosen effect uses.</summary>
    private void Reveal()
    {
        _loading = true;
        var it = CurrentItem;
        bool fx = it.Kind == "fx", builtin = it.Kind == "builtin", stat = it.Kind == "static";
        _colorBox.Visibility = stat || it.Colors > 0 || fx && it.Colors > 0 ? Visibility.Visible : Visibility.Collapsed;
        _paintTarget.ItemsSource = stat ? new[] { "Zonas marcadas" } : it.Colors >= 2 ? new[] { "Cor 1", "Cor 2" } : new[] { "Cor 1" };
        _paintTarget.SelectedIndex = 0;
        bool movingColor = fx && it.Colors > 0 || builtin && it.Colors > 0;
        _auto.Visibility = fx && it.Colors > 0 ? Visibility.Visible : Visibility.Collapsed;
        _speedBox.Visibility = stat || fx && it.Id == SequenceFx.FxId && false ? Visibility.Collapsed : Visibility.Visible;
        if (fx) { _speed.Minimum = 0.25; _speed.Maximum = 3; _speed.TickFrequency = 0.25; _speed.Value = Math.Clamp(_draft.FxSpeed, 0.25, 3); }
        else { _speed.Minimum = 1; _speed.Maximum = 9; _speed.TickFrequency = 1; _speed.Value = Math.Clamp(_draft.KbSpeed, 1, 9); }
        _speedLbl.Text = SpeedText();
        _dirBox.Visibility = builtin && it.Id == "Wave" ? Visibility.Visible : Visibility.Collapsed;
        _overlayBox.Visibility = fx && !it.Keys && !it.Audio ? Visibility.Visible : Visibility.Collapsed;
        _effectNote.Text = stat ? "Cada zona fica com a própria cor: clique nas teclas para marcar zonas e escolha a cor."
            : builtin ? "Roda no próprio teclado, continua com o app fechado e não gasta processador. " + (it.Colors > 0 ? "Usa a cor 1." : "Usa cores do próprio firmware.") + " A prévia é aproximada."
            : it.Audio ? "Acompanha o som que o computador está tocando (só o nível de cada faixa é lido, nada é gravado). Roda enquanto o app estiver aberto."
            : it.Keys ? "Reage às teclas digitadas (só a zona de cada tecla é lida, nada é guardado). Roda enquanto o app estiver aberto."
            : it.Id == SequenceFx.FxId ? "Toca em ordem os perfis de cor fixa salvos (precisa de pelo menos dois)."
            : "Roda enquanto o app estiver aberto; o último quadro fica no teclado ao fechar.";
        _loading = false;
    }

    private void Paint(string hex)
    {
        hex = hex.ToUpperInvariant();
        var it = CurrentItem;
        if (it.Kind == "static")
        {
            var sel = _view.Selection;
            if (sel.Count == 0) { _status.Text = "Marque pelo menos uma zona clicando nas teclas."; return; }
            foreach (var z in sel) _draft.Zones[z] = hex;
            _draft.Color1 = _draft.Zones[0];
        }
        else if (_paintTarget.SelectedIndex == 1) _draft.Color2 = hex;
        else { _draft.Color1 = hex; if (it.Kind == "builtin") _draft.Zones[0] = hex; }
        Changed();
    }

    private void Changed()
    {
        if (_loading) return;
        _engine?.SetLightPreview(_draft);
        if (_engine == null) _view.Frame = _draft.Zones.Select(Rgb.Parse).ToArray();
        _debounce.Stop(); _debounce.Start();   // writes to the keyboard once the user stops moving things
    }

    private async Task ApplyAsync()
    {
        if (_engine == null) return;
        var want = _draft.Clone();
        _status.Text = _engine.LightOutput ? "Gravando no teclado..." : "Só prévia: o teclado não foi alterado.";
        var problem = await Task.Run(() => _engine.ApplyLight(want));
        if (!_engine.LightOutput) return;
        _status.Text = problem == null
            ? (want.Kind == "fx" ? "Aplicado: o app toca o efeito no teclado (cada atualização conferida pelo firmware)." : want.Kind == "static" ? "Aplicado. A leitura do firmware confirmou cores e brilho." : "Aplicado. A leitura confirmou cor, brilho, velocidade e direção; o efeito em si o firmware não informa: confira no teclado.")
            : "Não confirmado: " + problem + ".";
    }

    private async void RunAction(string working, Func<string?> action, string done)
    {
        _status.Text = working;
        var problem = await Task.Run(action);
        _status.Text = problem == null ? done : "Não confirmado: " + problem + ".";
        if (problem == null && _engine != null) { _draft = _engine.Light.Clone(); LoadFromDraft(); }
    }

    private void RefreshPresets()
    {
        var names = (_engine?.LightPresets ?? Array.Empty<LightPreset>()).Select(p => p.Name).ToList();
        _presets.ItemsSource = names;
        if (names.Count > 0) _presets.SelectedIndex = 0;
    }

    private void SavePreset()
    {
        var err = _engine?.SaveLightPreset(_presetName.Text, _draft);
        _status.Text = err ?? $"Perfil \"{_presetName.Text.Trim()}\" salvo.";
        if (err == null) { RefreshPresets(); BuildRules(); }
    }

    private void LoadPreset()
    {
        var p = _engine?.LightPresets.FirstOrDefault(x => x.Name == _presets.SelectedItem as string);
        if (p == null) { _status.Text = "Escolha um perfil."; return; }
        _draft = p.Config.Clone(); LoadFromDraft(); Changed();
        _status.Text = $"Perfil \"{p.Name}\" carregado.";
    }

    private void DeletePreset()
    {
        if (_presets.SelectedItem is not string name) return;
        _engine?.DeleteLightPreset(name);
        RefreshPresets(); BuildRules();
        _status.Text = $"Perfil \"{name}\" apagado.";
    }

    // ---- live frames: only while the screen is actually visible ----

    private void Tick()
    {
        var frame = _engine?.LightFrame(_draft);
        if (frame != null) _view.Frame = frame;
    }

    private void Visibility_Changed()
    {
        bool show = IsVisible && Window.GetWindow(this) is { WindowState: not WindowState.Minimized, IsVisible: true };
        if (show == !_hidden) return;
        _hidden = !show;
        if (show) { _engine?.SetLightPreview(_draft); Tick(); _frames.Start(); }
        else Halt();
    }

    private void Halt()
    {
        _frames.Stop();
        _engine?.PausePreview();
        _hidden = true;
    }
}

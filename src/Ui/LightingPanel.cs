using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using PredatorForge.Ui;
using RaptorSense.Audio;
using RaptorSense.Layout;
using RaptorSense.Lighting;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using CharacterCasing = System.Windows.Controls.CharacterCasing;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;
using CoreFrame = RaptorSense.Lighting.Frame;
using Cursors = System.Windows.Input.Cursors;
using Key = System.Windows.Input.Key;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using RgbCore = RaptorSense.Lighting.Rgb;
using TextBox = System.Windows.Controls.TextBox;

namespace PredatorForge;

/// <summary>
/// Lighting screen powered by RaptorSense.Core's 147-effect engine, styled in Forge UI v2 (charcoal + Brasa).
/// Three sub-views: Iluminacao (60 fps per-key preview + HSV color wheel + controls + 13-category sidebar),
/// Galeria (147 live animated mini-keyboards), and Automacoes (rules including screen_off).
/// Hardware writes on 4-zone keyboards average the per-key frame via FourZoneLayout.Average through Engine/KbZones.
/// </summary>
public sealed class LightingPanel : StackPanel
{
    private static readonly (string name, string hex)[] Palette =
    {
        ("light.brasa", "F2542D"), ("light.papel", "ECE6DA"), ("light.vermelho", "FF0000"), ("light.amarelo", "FFC800"), ("light.verde", "00FF00"),
        ("light.ciano", "00FFFF"), ("light.azul", "0050FF"), ("light.roxo", "A000FF"), ("light.rosa", "FF00A0"), ("light.preto", "000000"),
    };

    private readonly Engine? _engine;
    private readonly FrameworkElement _res;
    private LightConfig _draft;

    // Sub-views
    private readonly ToggleButton _tabMain = new(), _tabGallery = new(), _tabRules = new();
    private readonly Grid _mainView = new();
    private readonly StackPanel _galleryView = new() { Visibility = Visibility.Collapsed };
    private readonly StackPanel _rulesView = new() { Visibility = Visibility.Collapsed };

    // Live 60 fps per-key preview state
    private readonly KeyboardView _view = new() { MinHeight = 165 };
    private readonly TextBlock _activeEffectLbl = new() { FontSize = 15, FontWeight = FontWeights.Bold };
    private readonly TextBlock _activeCatLbl = new() { FontSize = 12, Margin = new Thickness(10, 2, 0, 0) };
    private IEffect? _liveFx;
    private IEffect? _liveOverlay;
    private readonly CoreFrame _overlayBuf = new();
    private readonly EffectSettings _liveSettings = new();
    private readonly DemoAudio _liveDemoAudio = new();
    private readonly Stopwatch _liveClock = Stopwatch.StartNew();
    private double _livePrevSec, _livePhase, _nextDemoTap;
    private readonly List<int> _demoTaps = new();
    private int _demoTapIdx;

    // Color wheel & RGB/Hex
    private readonly ColorWheel _wheel = new() { Width = 144, Height = 144 };
    private readonly ComboBox _paintTarget = new() { MinWidth = 130 };
    private readonly TextBox _rBox = new() { Width = 52, MaxLength = 3 }, _gBox = new() { Width = 52, MaxLength = 3 }, _bBox = new() { Width = 52, MaxLength = 3 };
    private readonly TextBox _hex = new() { Width = 88, MaxLength = 6, CharacterCasing = CharacterCasing.Upper };
    private readonly RockerSwitch _auto = new();

    // Controls
    private readonly Slider _bright = new() { Minimum = 0, Maximum = 100, Value = 100 };
    private readonly Slider _speed = new() { Minimum = 0.25, Maximum = 3, Value = 1, IsSnapToTickEnabled = true, TickFrequency = 0.25 };
    private readonly TextBlock _brightLbl = new(), _speedLbl = new(), _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly ComboBox _direction = new() { MinWidth = 150 }, _overlay = new() { MinWidth = 180 };
    private readonly StackPanel _dirBox = new(), _overlayBox = new();
    private readonly RockerSwitch _favSwitch = new(), _output = new(), _show = new(), _onStart = new(), _off30 = new();
    private readonly ComboBox _presets = new() { MinWidth = 170 };
    private readonly TextBox _presetName = new() { Width = 160, MaxLength = 24 };
    private readonly StackPanel _rulesBox = new();

    // Right sidebar (13 categories)
    private readonly TextBox _sideSearch = new() { Margin = new Thickness(0, 0, 0, 8) };
    private readonly StackPanel _sideList = new();
    private readonly HashSet<string> _expandedCats = new() { EffectCategory.Basic, EffectCategory.Animated };

    // Gallery (147 live animated mini-keyboards)
    private readonly TextBox _galSearch = new() { Width = 260 };
    private readonly RockerSwitch _playAll = new() { IsOn = true };
    private readonly WrapPanel _galFilters = new() { Margin = new Thickness(0, 8, 0, 8) };
    private readonly ScrollViewer _galScroll = new() { MaxHeight = 520, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private readonly WrapPanel _galWrap = new();
    private readonly List<(EffectThumbnail thumb, Border card, TextBlock playingBadge, TextBlock favBadge, IEffect fx)> _galCards = new();
    private readonly List<(ToggleButton btn, string filter)> _galFilterBtns = new();
    private string _galFilter = "all";
    private readonly DispatcherTimer _galTimer = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly DemoAudio _galDemoAudio = new();
    private readonly Stopwatch _galClock = Stopwatch.StartNew();
    private double _galPrevSec, _galNextTap;
    private int _galTapIdx;

    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(420) };
    private readonly HashSet<string> _localFavs = new(StringComparer.OrdinalIgnoreCase);
    private readonly IReadOnlyList<IEffect> _all = RaptorBridge.FourZoneEffects;
    private readonly List<IEffect> _overlayOptions;
    private bool _loading, _hidden = true, _syncingColor;

    public LightingPanel(Engine? engine, FrameworkElement resources)
    {
        _engine = engine; _res = resources;
        _draft = (engine?.Light ?? new LightConfig()).Clone();
        _overlayOptions = _all.Where(e => e.WorksAsOverlay).ToList();
        Margin = new Thickness(0, 0, 0, 8);

        var fg = (Brush)_res.FindResource("Fg");
        var muted = (Brush)_res.FindResource("Muted");
        _activeEffectLbl.Foreground = fg;
        _activeCatLbl.Foreground = muted;
        _brightLbl.Foreground = muted;
        _speedLbl.Foreground = muted;
        _status.Foreground = fg;

        foreach (var cb in new[] { _paintTarget, _direction, _overlay, _presets }) LiveMotion.AnimateDropdown(cb);

        Children.Add(BuildSubNav());
        BuildMainView();
        BuildGalleryView();
        BuildRulesView();
        Children.Add(_mainView);
        Children.Add(_galleryView);
        Children.Add(_rulesView);

        var notice = new Border { Style = (Style)_res.FindResource("Notice"), Margin = new Thickness(0, 12, 0, 14), Child = _status };
        Children.Add(notice);

        _view.Pull = buf => { if (_engine != null) _engine.CopyLightFrame(_draft, buf); else for (int z = 0; z < 4; z++) buf[z] = Rgb.Parse(_draft.Zones[z]); };
        _view.PullPerKey = null;   // 1:1 4-zone preview: matches the exact 4 zone colors sent to the PHN16-72 keyboard
        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = ApplyAsync(); };
        _galTimer.Tick += (_, _) => TickGallery();

        IsVisibleChanged += (_, _) => Visibility_Changed();
        Loaded += (_, _) =>
        {
            if (Window.GetWindow(this) is { } w) w.StateChanged += (_, _) => Visibility_Changed();
            Visibility_Changed();
        };
        Unloaded += (_, _) => Halt();

        _view.ZoneClicked += (zone, add) =>
        {
            var sel = _view.Selection.ToList();
            if (add) { if (!sel.Remove(zone)) sel.Add(zone); } else { sel.Clear(); sel.Add(zone); }
            _view.SetSelection(sel);
            _status.Text = sel.Count == 0 ? Loc.T("light.nenhuma_zona_marcada") : Loc.T("light.zonas_marcadas") + string.Join(", ", sel.Select(z => z + 1).OrderBy(z => z)) + Loc.T("light.escolha_uma_cor_para_pinta");
        };

        LoadFromDraft();
        if (engine == null) _status.Text = Loc.T("light.modo_demonstracao_o_teclado_desenhado");
        else if (!engine.KeyboardAvailable) _status.Text = Loc.T("light.sem_o_controle_acer_neste");
        else _status.Text = Loc.T("light.escolha_um_efeito_ele_aparece");
    }

    // ---------------- Helpers ----------------

    private Border Tile(UIElement content, double bottomMargin = 12) => new() { Style = (Style)_res.FindResource("Tile"), Margin = new Thickness(0, 0, 0, bottomMargin), Child = content };
    private TextBlock Label(string text) => new() { Text = text, Style = (Style)_res.FindResource("Lbl"), Margin = new Thickness(0, 0, 0, 6) };
    private Button Btn(string text, Action click, bool primary = false)
    {
        var b = new Button { Content = text, Style = (Style)_res.FindResource(primary ? "PrimaryBtn" : "Ghost"), Margin = new Thickness(0, 0, 8, 0), FontSize = 12 };
        b.Click += (_, _) => click();
        return b;
    }

    private UIElement SwitchRow(string title, string desc, RockerSwitch sw, out TextBlock note)
    {
        var grid = new Grid { Margin = new Thickness(0, 6, 0, 6) };
        grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var text = new StackPanel();
        text.Children.Add(new TextBlock { Text = title, Foreground = (Brush)_res.FindResource("Fg"), FontSize = 13, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        if (!string.IsNullOrEmpty(desc))
            text.Children.Add(new TextBlock { Text = desc, Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
        note = new TextBlock { Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        text.Children.Add(note);
        grid.Children.Add(text);
        sw.VerticalAlignment = VerticalAlignment.Center; sw.Margin = new Thickness(14, 0, 0, 0);
        System.Windows.Automation.AutomationProperties.SetName(sw, title);
        Grid.SetColumn(sw, 1); grid.Children.Add(sw);
        return grid;
    }

    private static void Wire(RockerSwitch sw, TextBlock note, Func<bool, string?> set)
    {
        sw.Requested += async want =>
        {
            sw.State = SwitchState.Pending; note.Text = "conferindo...";
            string? error;
            try { error = await Task.Run(() => set(want)); } catch (Exception e) { error = e.Message; }
            if (error == null) { sw.IsOn = want; sw.State = SwitchState.Idle; note.Text = ""; }
            else { sw.State = SwitchState.Refused; note.Text = error; }
        };
    }

    private bool IsFavorite(string id) => _engine != null ? _engine.IsFavoriteEffect(id) : _localFavs.Contains(id);

    private IEffect CurrentEffect
    {
        get
        {
            if (_draft.Kind == "static") return Effects.Static;
            if (_draft.Kind == "builtin")
            {
                string kbId = _draft.Id switch
                {
                    "Breath" => "kb-breathing",
                    "Wave" => "kb-wave",
                    "Neon" => "kb-neon",
                    _ => "kb-static",
                };
                return RaptorBridge.FindCoreEffect(kbId) ?? Effects.Static;
            }
            return RaptorBridge.FindCoreEffect(_draft.Id) ?? _all[0];
        }
    }

    // ---------------- Sub-Nav ----------------

    private UIElement BuildSubNav()
    {
        var seg = (Style)_res.FindResource("Seg");
        _tabMain.Content = Loc.T("light.tab_main"); _tabMain.Style = seg; _tabMain.IsChecked = true;
        _tabGallery.Content = Loc.T("light.tab_gallery", _all.Count); _tabGallery.Style = seg;
        _tabRules.Content = Loc.T("light.tab_rules"); _tabRules.Style = seg;

        _tabMain.Click += (_, _) => SwitchSubView(0);
        _tabGallery.Click += (_, _) => SwitchSubView(1);
        _tabRules.Click += (_, _) => SwitchSubView(2);

        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        bar.Children.Add(_tabMain);
        bar.Children.Add(_tabGallery);
        bar.Children.Add(_tabRules);
        return bar;
    }

    private void SwitchSubView(int idx)
    {
        _tabMain.IsChecked = idx == 0;
        _tabGallery.IsChecked = idx == 1;
        _tabRules.IsChecked = idx == 2;
        _mainView.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
        _galleryView.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
        _rulesView.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;

        if (idx == 1)
        {
            if (_galCards.Count == 0) RebuildGalleryCards();
            UpdateGalleryTimer();
        }
        else
        {
            _galTimer.Stop();
            foreach (var c in _galCards) if (c.thumb.HoldsPicture) c.thumb.Release();
        }
    }

    // ---------------- Sub-View 1: Iluminacao ----------------

    private void BuildMainView()
    {
        _mainView.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _mainView.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        _mainView.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(264) });

        var left = new StackPanel();
        left.Children.Add(Tile(BuildPreviewCard()));
        left.Children.Add(Tile(BuildColorCard()));
        left.Children.Add(Tile(BuildControlsCard()));
        left.Children.Add(Tile(BuildProfilesCard(), bottomMargin: 0));
        Grid.SetColumn(left, 0);
        _mainView.Children.Add(left);

        var right = Tile(BuildSidebarCard(), bottomMargin: 0);
        right.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(right, 2);
        _mainView.Children.Add(right);
    }

    private UIElement BuildPreviewCard()
    {
        var s = new StackPanel();
        var top = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(_activeEffectLbl);
        titleRow.Children.Add(_activeCatLbl);
        Grid.SetColumn(titleRow, 0);
        top.Children.Add(titleRow);

        var layoutRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        layoutRow.Children.Add(new TextBlock { Text = Loc.T("light.layout_label"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        var layoutBox = new ComboBox { ItemsSource = KeyboardLayout.Names, MinWidth = 96 };
        _view.LayoutName = _engine?.KeyboardLayoutName ?? "ABNT2";
        layoutBox.SelectedItem = _view.LayoutName;
        layoutBox.SelectionChanged += (_, _) => { if (layoutBox.SelectedItem is string n) { _view.LayoutName = n; if (_engine != null) _engine.KeyboardLayoutName = n; } };
        layoutRow.Children.Add(layoutBox);
        Grid.SetColumn(layoutRow, 1);
        top.Children.Add(layoutRow);

        s.Children.Add(top);
        s.Children.Add(_view);
        s.Children.Add(new TextBlock
        {
            Text = Loc.T("light.perkey_projection_hint"),
            Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
        });
        return s;
    }

    private UIElement BuildColorCard()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.cores_header")));

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _wheel.VerticalAlignment = VerticalAlignment.Top;
        _wheel.ColorChanged += (r, g, b) =>
        {
            if (_syncingColor) return;
            string hex = $"{r:X2}{g:X2}{b:X2}";
            SyncColorBoxes(r, g, b);
            Paint(hex, fromWheel: true);
        };
        Grid.SetColumn(_wheel, 0);
        row.Children.Add(_wheel);

        var right = new StackPanel();
        var targetRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        _paintTarget.ItemsSource = new[] { Loc.T("light.cor_1"), Loc.T("light.cor_2"), Loc.T("light.zonas_marcadas_2") };
        _paintTarget.SelectedIndex = 0;
        _paintTarget.SelectionChanged += (_, _) => SyncWheelFromDraft();
        targetRow.Children.Add(_paintTarget);
        right.Children.Add(targetRow);

        // R / G / B + Hex inputs
        var rgbRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        void AddChan(string lbl, TextBox tb)
        {
            rgbRow.Children.Add(new TextBlock { Text = lbl, Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 4) });
            tb.Margin = new Thickness(0, 0, 10, 4);
            tb.KeyDown += (_, e) => { if (e.Key == Key.Enter) ApplyRgbBoxes(); };
            tb.LostFocus += (_, _) => ApplyRgbBoxes();
            rgbRow.Children.Add(tb);
        }
        AddChan("R", _rBox);
        AddChan("G", _gBox);
        AddChan("B", _bBox);
        rgbRow.Children.Add(new TextBlock { Text = "#", Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 4, 4) });
        _hex.Margin = new Thickness(0, 0, 8, 4);
        _hex.KeyDown += (_, e) => { if (e.Key == Key.Enter && KbZones.IsHex(_hex.Text)) Paint(_hex.Text); };
        rgbRow.Children.Add(_hex);
        rgbRow.Children.Add(Btn(Loc.T("light.usar_esta_cor"), () => { if (KbZones.IsHex(_hex.Text)) Paint(_hex.Text); else _status.Text = Loc.T("light.use_6_digitos_hexadecimais_ex"); }));
        right.Children.Add(rgbRow);

        // Swatches
        var wrap = new WrapPanel { Margin = new Thickness(0, 2, 0, 6) };
        foreach (var (name, hex) in Palette)
        {
            var b = new Button
            {
                Width = 34, Height = 24, Margin = new Thickness(0, 0, 6, 6), ToolTip = Loc.T(name), Cursor = Cursors.Hand, FocusVisualStyle = null,
                Background = new SolidColorBrush(Color.FromRgb(Convert.ToByte(hex[..2], 16), Convert.ToByte(hex[2..4], 16), Convert.ToByte(hex[4..], 16))),
                BorderBrush = (Brush)_res.FindResource("Stroke"), BorderThickness = new Thickness(1),
            };
            b.Template = SwatchTemplate();
            var h = hex; b.Click += (_, _) => Paint(h);
            wrap.Children.Add(b);
        }
        right.Children.Add(wrap);

        right.Children.Add(SwitchRow(Loc.T("light.cor_automatica"), Loc.T("light.arco_iris_que_flui_em"), _auto, out var autoNote));
        Wire(_auto, autoNote, want => { _draft.AutoColor = want; Dispatcher.Invoke(Changed); return null; });

        Grid.SetColumn(right, 2);
        row.Children.Add(right);
        s.Children.Add(row);
        return s;
    }

    private UIElement BuildControlsCard()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.ajustes_header")));

        var sliders = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        sliders.ColumnDefinitions.Add(new ColumnDefinition());
        sliders.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        sliders.ColumnDefinitions.Add(new ColumnDefinition());
        var b1 = new StackPanel(); b1.Children.Add(_brightLbl); b1.Children.Add(_bright);
        Grid.SetColumn(b1, 0); sliders.Children.Add(b1);
        var b2 = new StackPanel(); b2.Children.Add(_speedLbl); b2.Children.Add(_speed);
        Grid.SetColumn(b2, 2); sliders.Children.Add(b2);
        s.Children.Add(sliders);

        _bright.ValueChanged += (_, _) => { _brightLbl.Text = Loc.T("light.brilho", (object)((int)_bright.Value)); if (_loading) return; _draft.Brightness = (int)_bright.Value; _view.Brightness = _draft.Brightness; Changed(); };
        _speed.ValueChanged += (_, _) =>
        {
            if (_loading) return;
            _draft.FxSpeed = Math.Round(_speed.Value, 2);
            _speedLbl.Text = Loc.T("light.velocidade", (object)_draft.FxSpeed);
            Changed();
        };

        _dirBox.Children.Add(Label(Loc.T("light.direcao_da_onda")));
        _direction.ItemsSource = new[] { Loc.T("light.para_a_esquerda"), Loc.T("light.para_a_direita") };
        _direction.SelectionChanged += (_, _) => { if (_loading) return; _draft.Direction = _direction.SelectedIndex == 1 ? 2 : 1; Changed(); };
        _dirBox.Children.Add(_direction);
        _dirBox.Margin = new Thickness(0, 0, 0, 8);
        s.Children.Add(_dirBox);

        _overlayBox.Children.Add(Label(Loc.T("light.digitacao_por_cima")));
        _overlay.ItemsSource = new[] { Loc.T("light.nenhuma") }.Concat(_overlayOptions.Select(o => o.Name)).ToList();
        _overlay.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            _draft.Overlay = _overlay.SelectedIndex <= 0 ? "" : _overlayOptions[_overlay.SelectedIndex - 1].Id;
            SyncLiveEffectInstance();
            Changed();
        };
        _overlayBox.Children.Add(_overlay);
        _overlayBox.Margin = new Thickness(0, 0, 0, 6);
        s.Children.Add(_overlayBox);

        s.Children.Add(SwitchRow(Loc.T("light.fav_label"), Loc.T("light.fav_desc"), _favSwitch, out _));
        _favSwitch.Requested += want =>
        {
            var id = CurrentEffect.Id;
            if (_engine != null) _engine.SetFavoriteEffect(id, want);
            else { if (want) _localFavs.Add(id); else _localFavs.Remove(id); }
            _favSwitch.IsOn = want;
            BuildSidebarList();
            UpdateGalleryBadges();
        };

        s.Children.Add(SwitchRow(Loc.T("light.controlar_o_teclado"), Loc.T("light.desligado_so_previa_a_tela"), _output, out var n1));
        Wire(_output, n1, want => _engine?.SetLightOutput(want));
        s.Children.Add(SwitchRow(Loc.T("light.show_de_luzes_ao_abrir"), Loc.T("light.alguns_segundos_de_luzes_de"), _show, out var n2));
        Wire(_show, n2, want => { if (_engine != null) _engine.StartupShowEnabled = want; return null; });
        s.Children.Add(SwitchRow(Loc.T("light.aplicar_a_luz_ao_iniciar"), Loc.T("light.reaplica_a_luz_salva_quando"), _onStart, out var n3));
        Wire(_onStart, n3, want => { if (_engine != null) _engine.LightOnStart = want; return null; });
        s.Children.Add(SwitchRow(Loc.T("light.apagar_a_luz_apos_30"), Loc.T("light.ajuste_do_servico_da_acer"), _off30, out var n4));
        Wire(_off30, n4, want => AcerAgent.SetToggle("BACKLIGHT_30S", want) ? null : Loc.T("light.o_servico_da_acer_nao"));

        var buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(Btn(Loc.T("light.apagar_as_luzes"), () => RunAction(Loc.T("light.apagando_as_luzes"), () => _engine?.LightsOff(), Loc.T("light.luzes_apagadas_leitura_confirmou"))));
        buttons.Children.Add(Btn(Loc.T("light.devolver_ao_teclado_onda_de"), () => RunAction("Devolvendo...", () => _engine?.HandBackToKeyboard(), Loc.T("light.o_teclado_voltou_a_onda"))));
        buttons.Children.Add(Btn(Loc.T("light.tocar_o_show_de_abertura"), () => { if (_engine?.PlayStartupShow() != true) _status.Text = Loc.T("light.nao_foi_possivel_tocar_o"); else _status.Text = Loc.T("light.show_tocando_6_6_s"); }));
        s.Children.Add(buttons);

        _output.IsOn = _engine?.LightOutput ?? true;
        _show.IsOn = _engine?.StartupShowEnabled ?? false;
        _onStart.IsOn = _engine?.LightOnStart ?? true;
        if (_engine == null) { foreach (var sw in new[] { _output, _show, _onStart, _off30 }) sw.State = SwitchState.Locked; }
        else _ = Task.Run(() => AcerAgent.GetToggle("BACKLIGHT_30S")).ContinueWith(t => Dispatcher.Invoke(() =>
        {
            if (t.Result is { } v) _off30.IsOn = v; else { _off30.State = SwitchState.Locked; n4.Text = Loc.T("light.so_leitura_o_recurso_nao"); }
        }));
        return s;
    }

    private UIElement BuildProfilesCard()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.perfis_de_luz")));
        var row = new WrapPanel();
        row.Children.Add(_presets);
        row.Children.Add(new TextBlock { Width = 8 });
        row.Children.Add(Btn(Loc.T("light.carregar"), LoadPreset));
        row.Children.Add(Btn(Loc.T("light.apagar"), DeletePreset));
        s.Children.Add(row);
        var save = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        save.Children.Add(_presetName);
        save.Children.Add(new TextBlock { Width = 8 });
        save.Children.Add(Btn(Loc.T("light.salvar_o_que_esta_na"), SavePreset, primary: true));
        s.Children.Add(save);
        RefreshPresets();
        return s;
    }

    private UIElement BuildSidebarCard()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.efeitos_header", _all.Count)));

        var searchWrap = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        var hint = new TextBlock { Text = Loc.T("light.search_hint"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), IsHitTestVisible = false };
        _sideSearch.Margin = new Thickness(0);
        _sideSearch.TextChanged += (_, _) => { hint.Visibility = string.IsNullOrEmpty(_sideSearch.Text) ? Visibility.Visible : Visibility.Collapsed; BuildSidebarList(); };
        searchWrap.Children.Add(_sideSearch);
        searchWrap.Children.Add(hint);
        s.Children.Add(searchWrap);

        var openGal = Btn(Loc.T("light.open_gallery_all", _all.Count), () => SwitchSubView(1), primary: true);
        openGal.HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch;
        openGal.Margin = new Thickness(0, 0, 0, 10);
        s.Children.Add(openGal);

        var scroll = new ScrollViewer { MaxHeight = 560, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _sideList };
        s.Children.Add(scroll);
        BuildSidebarList();
        return s;
    }

    private void BuildSidebarList()
    {
        _sideList.Children.Clear();
        string q = _sideSearch.Text.Trim();
        var currentId = CurrentEffect.Id;
        var fg = (Brush)_res.FindResource("Fg");
        var muted = (Brush)_res.FindResource("Muted");
        var accent = (Brush)_res.FindResource("Accent");
        var bgActive = Tok.B("raised");
        var lineB = (Brush)_res.FindResource("Line");

        foreach (var cat in EffectCategory.Order)
        {
            var inCat = _all.Where(e => e.Category == cat &&
                (q.Length == 0 || e.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || RaptorBridge.CategoryLabel(cat).Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
            if (inCat.Count == 0) continue;

            bool expanded = q.Length > 0 || _expandedCats.Contains(cat);
            var catKey = cat;
            var hdr = new Button
            {
                Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand, FocusVisualStyle = null,
                HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch, Margin = new Thickness(0, 4, 0, 2),
                Template = FlatBtnTemplate(),
            };
            var hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition());
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var hName = new TextBlock { Text = RaptorBridge.CategoryLabel(cat), Foreground = fg, FontSize = 12, FontWeight = FontWeights.Bold };
            var hCnt = new TextBlock { Text = $"{inCat.Count}", Foreground = muted, FontSize = 12, FontWeight = FontWeights.SemiBold };
            Grid.SetColumn(hName, 0); Grid.SetColumn(hCnt, 1);
            hGrid.Children.Add(hName); hGrid.Children.Add(hCnt);
            hdr.Content = new Border { BorderBrush = lineB, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(2, 4, 2, 4), Child = hGrid };
            hdr.Click += (_, _) =>
            {
                if (_expandedCats.Contains(catKey)) _expandedCats.Remove(catKey); else _expandedCats.Add(catKey);
                BuildSidebarList();
            };
            _sideList.Children.Add(hdr);

            if (!expanded) continue;
            foreach (var fx in inCat)
            {
                var e = fx;
                bool active = e.Id == currentId;
                bool fav = IsFavorite(e.Id);
                var itemGrid = new Grid();
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition());
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                itemGrid.Children.Add(new TextBlock { Text = e.Name, Foreground = active ? accent : fg, FontSize = 12, FontWeight = active ? FontWeights.Bold : FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis });
                if (fav)
                {
                    var fb = new TextBlock { Text = Loc.T("light.fav_badge"), Foreground = accent, FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(6, 0, 0, 0) };
                    Grid.SetColumn(fb, 1); itemGrid.Children.Add(fb);
                }
                var btn = new Button
                {
                    Content = new Border { Background = active ? bgActive : Brushes.Transparent, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Child = itemGrid },
                    Cursor = Cursors.Hand, FocusVisualStyle = null, HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch,
                    Template = FlatBtnTemplate(),
                };
                btn.Click += (_, _) => ActivateEffect(e);
                _sideList.Children.Add(btn);
            }
        }
    }

    // ---------------- Sub-View 2: Galeria (147) ----------------

    private void BuildGalleryView()
    {
        var top = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var searchWrap = new Grid();
        var hint = new TextBlock { Text = Loc.T("light.search_hint"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), IsHitTestVisible = false };
        _galSearch.TextChanged += (_, _) => { hint.Visibility = string.IsNullOrEmpty(_galSearch.Text) ? Visibility.Visible : Visibility.Collapsed; RebuildGalleryCards(); };
        searchWrap.Children.Add(_galSearch);
        searchWrap.Children.Add(hint);
        Grid.SetColumn(searchWrap, 0);
        top.Children.Add(searchWrap);

        var playPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        playPanel.Children.Add(new TextBlock { Text = Loc.T("light.play_all"), Foreground = (Brush)_res.FindResource("Fg"), FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        _playAll.Requested += want => { _playAll.IsOn = want; UpdateGalleryTimer(); };
        playPanel.Children.Add(_playAll);
        Grid.SetColumn(playPanel, 2);
        top.Children.Add(playPanel);

        _galleryView.Children.Add(top);

        // Category filter bar (Todos 147, Favoritos, + 13 categories with counts)
        var seg = (Style)_res.FindResource("Seg");
        var filters = new List<(string key, string label)>
        {
            ("all", $"{Loc.T("light.filter_all")} ({_all.Count})"),
            ("fav", Loc.T("light.filter_fav")),
        };
        foreach (var cat in EffectCategory.Order)
        {
            int count = _all.Count(e => e.Category == cat);
            if (count > 0) filters.Add((cat, $"{RaptorBridge.CategoryLabel(cat)} ({count})"));
        }
        foreach (var (key, label) in filters)
        {
            var fk = key;
            var b = new ToggleButton { Content = label, Style = seg, FontSize = 12, Padding = new Thickness(11, 5, 11, 5), IsChecked = fk == _galFilter };
            b.Click += (_, _) =>
            {
                _galFilter = fk;
                foreach (var (btn, f) in _galFilterBtns) btn.IsChecked = f == fk;
                RebuildGalleryCards();
            };
            _galFilterBtns.Add((b, fk));
            _galFilters.Children.Add(b);
        }
        _galleryView.Children.Add(_galFilters);

        _galScroll.Content = _galWrap;
        _galleryView.Children.Add(Tile(_galScroll, bottomMargin: 0));
    }

    private void RebuildGalleryCards()
    {
        foreach (var c in _galCards) c.thumb.Release();
        _galCards.Clear();
        _galWrap.Children.Clear();

        string q = _galSearch.Text.Trim();
        var filtered = _all.Where(e =>
        {
            bool catOk = _galFilter == "all" || (_galFilter == "fav" ? IsFavorite(e.Id) : e.Category == _galFilter);
            if (!catOk) return false;
            if (q.Length == 0) return true;
            return e.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || RaptorBridge.CategoryLabel(e.Category).Contains(q, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        if (filtered.Count == 0)
        {
            _galWrap.Children.Add(new TextBlock { Text = Loc.T("light.no_effects_match"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, Margin = new Thickness(4, 8, 0, 8) });
            return;
        }

        var currentId = CurrentEffect.Id;
        var bgNormal = (Brush)_res.FindResource("Control");
        var bgActive = Tok.B("raised");
        var strokeNormal = (Brush)_res.FindResource("Stroke");
        var accent = (Brush)_res.FindResource("Accent");
        var fg = (Brush)_res.FindResource("Fg");
        var muted = (Brush)_res.FindResource("Muted");

        foreach (var fx in filtered)
        {
            var e = fx;
            bool active = e.Id == currentId;
            bool fav = IsFavorite(e.Id);
            var thumb = new EffectThumbnail(e, zoned: true) { Width = 188, Height = 62 };

            var header = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            header.ColumnDefinitions.Add(new ColumnDefinition());
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nameTxt = new TextBlock { Text = e.Name, Foreground = fg, FontSize = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            var playBadge = new TextBlock
            {
                Text = Loc.T("light.playing_badge"), Foreground = accent, FontSize = 12, FontWeight = FontWeights.Bold,
                Margin = new Thickness(6, 0, 0, 0), Visibility = active ? Visibility.Visible : Visibility.Collapsed,
            };
            Grid.SetColumn(nameTxt, 0); Grid.SetColumn(playBadge, 1);
            header.Children.Add(nameTxt); header.Children.Add(playBadge);

            var sub = new Grid { Margin = new Thickness(0, 2, 0, 0) };
            sub.ColumnDefinitions.Add(new ColumnDefinition());
            sub.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var catTxt = new TextBlock
            {
                Text = e.UsesKeys ? $"{RaptorBridge.CategoryLabel(e.Category)} · {Loc.T("light.badge_keys")}"
                     : e.UsesAudio ? $"{RaptorBridge.CategoryLabel(e.Category)} · {Loc.T("light.badge_audio")}"
                     : RaptorBridge.CategoryLabel(e.Category),
                Foreground = muted, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis,
            };
            var favBadge = new TextBlock
            {
                Text = Loc.T("light.fav_badge"), Foreground = accent, FontSize = 12, FontWeight = FontWeights.Bold,
                Margin = new Thickness(6, 0, 0, 0), Visibility = fav ? Visibility.Visible : Visibility.Collapsed,
            };
            Grid.SetColumn(catTxt, 0); Grid.SetColumn(favBadge, 1);
            sub.Children.Add(catTxt); sub.Children.Add(favBadge);

            var stack = new StackPanel();
            stack.Children.Add(thumb);
            stack.Children.Add(header);
            stack.Children.Add(sub);

            var cardBorder = new Border
            {
                Width = 208, Background = active ? bgActive : bgNormal,
                BorderBrush = active ? accent : strokeNormal, BorderThickness = new Thickness(active ? 1.5 : 1),
                CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 8, 9, 8), Margin = new Thickness(0, 0, 10, 10),
                Child = stack,
            };
            var btn = new Button { Content = cardBorder, Cursor = Cursors.Hand, FocusVisualStyle = null, Template = FlatBtnTemplate() };
            btn.Click += (_, _) =>
            {
                ActivateEffect(e);
                UpdateGalleryBadges();
            };
            _galCards.Add((thumb, cardBorder, playBadge, favBadge, e));
            _galWrap.Children.Add(btn);
        }
        // Render one initial frame immediately for visible cards
        Dispatcher.BeginInvoke(new Action(TickGallery), DispatcherPriority.Loaded);
    }

    private void UpdateGalleryBadges()
    {
        var currentId = CurrentEffect.Id;
        var bgNormal = (Brush)_res.FindResource("Control");
        var bgActive = Tok.B("raised");
        var strokeNormal = (Brush)_res.FindResource("Stroke");
        var accent = (Brush)_res.FindResource("Accent");
        foreach (var (_, card, playBadge, favBadge, fx) in _galCards)
        {
            bool active = fx.Id == currentId;
            card.Background = active ? bgActive : bgNormal;
            card.BorderBrush = active ? accent : strokeNormal;
            card.BorderThickness = new Thickness(active ? 1.5 : 1);
            playBadge.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            favBadge.Visibility = IsFavorite(fx.Id) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateGalleryTimer()
    {
        bool shouldRun = !_hidden && _galleryView.Visibility == Visibility.Visible && _playAll.IsOn && LiveMotion.Motion;
        if (shouldRun) { _galPrevSec = _galClock.Elapsed.TotalSeconds; _galTimer.Start(); }
        else _galTimer.Stop();
    }

    private void TickGallery()
    {
        if (_galleryView.Visibility != Visibility.Visible || _galCards.Count == 0) return;
        double now = _galClock.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _galPrevSec, 0.016, 0.1);
        _galPrevSec = now;
        _galDemoAudio.Time = now;

        var presses = new List<int>();
        if (now >= _galNextTap && KeyGeometry.Cells.Count > 0)
        {
            _galNextTap = now + 0.35;
            presses.Add(KeyGeometry.Cells[(_galTapIdx++ * 17) % KeyGeometry.Cells.Count]);
        }

        SyncLiveSettings();
        double viewTop = _galScroll.VerticalOffset;
        double viewBot = viewTop + Math.Max(400, _galScroll.ViewportHeight);

        foreach (var (thumb, card, _, _, _) in _galCards)
        {
            try
            {
                var pos = card.TranslatePoint(new Point(0, 0), _galWrap);
                bool visible = pos.Y + card.ActualHeight >= viewTop - 80 && pos.Y <= viewBot + 80;
                if (visible)
                {
                    thumb.LastSeen = now;
                    thumb.Advance(dt, _liveSettings, _galDemoAudio, presses);
                }
                else if (thumb.HoldsPicture && now - thumb.LastSeen > 2.5)
                {
                    thumb.Release();
                }
            }
            catch { }
        }
    }

    // ---------------- Sub-View 3: Automacoes ----------------

    private void BuildRulesView()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.automacoes_de_luz")));
        s.Children.Add(new TextBlock
        {
            Text = Loc.T("light.enquanto_a_condicao_valer_a"),
            Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
        });
        s.Children.Add(_rulesBox);
        s.Children.Add(Btn(Loc.T("light.adicionar_regra"), () => { var r = _engine?.LightRules.ToList() ?? new(); if (r.Count >= 12) return; r.Add(new LightRule()); _engine?.SetLightRules(r); BuildRules(); }));
        BuildRules();
        _rulesView.Children.Add(Tile(s, bottomMargin: 0));
    }

    private void BuildRules()
    {
        _rulesBox.Children.Clear();
        var rules = _engine?.LightRules.ToList() ?? new List<LightRule>();
        if (rules.Count == 0) _rulesBox.Children.Add(new TextBlock { Text = Loc.T("light.no_rules"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 0, 0, 8) });
        void Save() => _engine?.SetLightRules(rules);
        foreach (var rule in rules)
        {
            var r = rule;
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            for (int i = 0; i < 5; i++) row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var sw = new RockerSwitch { IsOn = r.Enabled, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(sw, Loc.T("light.rule_on"));
            sw.Requested += want => { r.Enabled = want; sw.IsOn = want; Save(); };
            var trig = new ComboBox { ItemsSource = LightAutomation.Triggers.Select(LightAutomation.TriggerLabel).ToList(), SelectedIndex = Math.Max(0, Array.IndexOf(LightAutomation.Triggers, r.Trigger)), Margin = new Thickness(0, 0, 10, 0), MinWidth = 150 };
            var arg = new TextBox { Width = 120, Text = r.Trigger == "idle" ? r.IdleMinutes.ToString() : r.App, Margin = new Thickness(0, 0, 10, 0), ToolTip = Loc.T("light.programa_ex_resolve_ou_minutos"), Visibility = r.Trigger is "app" or "idle" ? Visibility.Visible : Visibility.Hidden };
            var names = new List<string> { Loc.T("light.apagar_as_luzes") }; names.AddRange((_engine?.LightPresets ?? Array.Empty<LightPreset>()).Select(p => p.Name));
            var preset = new ComboBox { ItemsSource = names, SelectedIndex = r.Preset == LightAutomation.LightsOff ? 0 : Math.Max(0, names.IndexOf(r.Preset)), MinWidth = 160, Margin = new Thickness(0, 0, 10, 0) };
            trig.SelectionChanged += (_, _) => { r.Trigger = LightAutomation.Triggers[Math.Max(0, trig.SelectedIndex)]; arg.Visibility = r.Trigger is "app" or "idle" ? Visibility.Visible : Visibility.Hidden; arg.Text = r.Trigger == "idle" ? r.IdleMinutes.ToString() : r.App; Save(); };
            arg.LostFocus += (_, _) => { if (r.Trigger == "idle") { if (int.TryParse(arg.Text, out var m)) r.IdleMinutes = Math.Clamp(m, 1, 240); arg.Text = r.IdleMinutes.ToString(); } else r.App = arg.Text.Trim(); Save(); };
            preset.SelectionChanged += (_, _) => { r.Preset = preset.SelectedIndex <= 0 ? LightAutomation.LightsOff : names[preset.SelectedIndex]; Save(); };
            var del = Btn(Loc.T("light.remover"), () => { rules.Remove(r); Save(); BuildRules(); });
            var els = new UIElement[] { sw, trig, arg, preset, del };
            for (int i = 0; i < els.Length; i++) { Grid.SetColumn(els[i], i); row.Children.Add(els[i]); }
            _rulesBox.Children.Add(row);
        }
    }

    // ---------------- Effect Activation & 60 fps Per-Key Rendering ----------------

    private void ActivateEffect(IEffect fx)
    {
        if (fx == Effects.Static)
        {
            _draft.Kind = "static";
            _draft.Id = "";
        }
        else if (RaptorBridge.TryMapToHardwareMode(fx) is { } hwMode && hwMode != AcerWmi.KbMode.Static)
        {
            _draft.Kind = "builtin";
            _draft.Id = hwMode.ToString();
        }
        else
        {
            _draft.Kind = "fx";
            _draft.Id = fx.Id;
        }
        if (fx.UsesKeys) _draft.Overlay = "";
        _view.Crossfade();
        SyncLiveEffectInstance();
        Reveal();
        BuildSidebarList();
        // Discrete effect click (Gallery or Sidebar): apply immediately without waiting 420 ms slider debounce
        _debounce.Stop();
        _engine?.SetLightPreview(_draft);
        _ = ApplyAsync();
    }

    private void SyncLiveEffectInstance()
    {
        var cur = CurrentEffect;
        _liveFx = Effects.CreateCopy(cur) ?? cur;
        _liveOverlay = _draft.Overlay.Length > 0 && !cur.UsesKeys && RaptorBridge.FindCoreEffect(_draft.Overlay) is { WorksAsOverlay: true } ov
            ? (Effects.CreateCopy(ov) ?? ov)
            : null;
        _view.PullPerKey = null;   // Always render the true 4-zone output so screen == physical keyboard 1:1
    }

    private void SyncLiveSettings()
    {
        var c1 = Rgb.Parse(_draft.Color1);
        var c2 = Rgb.Parse(_draft.Color2);
        _liveSettings.Color = new RgbCore(c1.R, c1.G, c1.B);
        _liveSettings.Color2 = new RgbCore(c2.R, c2.G, c2.B);
        _liveSettings.AutoColor = _draft.AutoColor;
        _liveSettings.Speed = _draft.FxSpeed;
    }

    private void RenderLivePerKeyFrame(CoreFrame dst)
    {
        double now = _liveClock.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _livePrevSec, 0.001, 0.1);
        _livePrevSec = now;
        SyncLiveSettings();
        _livePhase += dt * _liveSettings.Speed;
        _liveDemoAudio.Time = now;

        _demoTaps.Clear();
        if ((_liveFx?.UsesKeys == true || _liveOverlay != null) && now >= _nextDemoTap && KeyGeometry.Cells.Count > 0)
        {
            _nextDemoTap = now + 0.42;
            _demoTaps.Add(KeyGeometry.Cells[(_demoTapIdx++ * 23) % KeyGeometry.Cells.Count]);
        }

        dst.Fill(RgbCore.Black);
        var ctx = new EffectContext(_livePhase, now, dt, _liveSettings, _liveFx?.UsesAudio == true ? _liveDemoAudio : null, _demoTaps);
        try { _liveFx?.Render(dst, ctx); } catch { }
        if (_liveOverlay != null)
        {
            _overlayBuf.Fill(RgbCore.Black);
            try
            {
                _liveOverlay.Render(_overlayBuf, ctx);
                for (int i = 0; i < CoreFrame.CellCount; i++) dst[i] = EffectMath.Max(dst[i], _overlayBuf[i]);
            }
            catch { }
        }
    }

    private void LoadFromDraft()
    {
        _loading = true;
        _bright.Value = _draft.Brightness;
        _brightLbl.Text = Loc.T("light.brilho", (object)_draft.Brightness);
        _view.Brightness = _draft.Brightness;
        _speed.Value = Math.Clamp(_draft.FxSpeed, 0.25, 3);
        _speedLbl.Text = Loc.T("light.velocidade", (object)_draft.FxSpeed);
        _auto.IsOn = _draft.AutoColor;
        _direction.SelectedIndex = _draft.Direction == 2 ? 1 : 0;
        int ovIdx = _draft.Overlay.Length == 0 ? 0 : _overlayOptions.FindIndex(o => o.Id == _draft.Overlay) + 1;
        _overlay.SelectedIndex = Math.Max(0, ovIdx);
        _view.SetSelection(new[] { 0, 1, 2, 3 });
        SyncLiveEffectInstance();
        SyncWheelFromDraft();
        _loading = false;
        Reveal();
        BuildSidebarList();
        _engine?.SetLightPreview(_draft);
    }

    private void Reveal()
    {
        var cur = CurrentEffect;
        _activeEffectLbl.Text = cur.Name;
        _activeCatLbl.Text = RaptorBridge.CategoryLabel(cur.Category);
        _favSwitch.IsOn = IsFavorite(cur.Id);
        _dirBox.Visibility = _draft.Kind == "builtin" && _draft.Id == "Wave" ? Visibility.Visible : Visibility.Collapsed;
        _overlayBox.Visibility = _draft.Kind == "fx" && !cur.UsesKeys ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SyncWheelFromDraft()
    {
        string hex = _paintTarget.SelectedIndex == 1 ? _draft.Color2 : _draft.Color1;
        if (!KbZones.IsHex(hex)) hex = "F2542D";
        var c = Rgb.Parse(hex);
        _syncingColor = true;
        _wheel.SetRgb(c.R, c.G, c.B);
        SyncColorBoxes(c.R, c.G, c.B);
        _syncingColor = false;
    }

    private void SyncColorBoxes(byte r, byte g, byte b)
    {
        _syncingColor = true;
        _rBox.Text = r.ToString();
        _gBox.Text = g.ToString();
        _bBox.Text = b.ToString();
        _hex.Text = $"{r:X2}{g:X2}{b:X2}";
        _syncingColor = false;
    }

    private void ApplyRgbBoxes()
    {
        if (_syncingColor) return;
        if (byte.TryParse(_rBox.Text, out byte r) && byte.TryParse(_gBox.Text, out byte g) && byte.TryParse(_bBox.Text, out byte b))
            Paint($"{r:X2}{g:X2}{b:X2}");
    }

    private void Paint(string hex, bool fromWheel = false)
    {
        hex = hex.ToUpperInvariant();
        if (!KbZones.IsHex(hex)) return;
        if (_draft.Kind == "static" || _paintTarget.SelectedIndex == 2)
        {
            var sel = _view.Selection;
            if (sel.Count == 0) { _status.Text = Loc.T("light.marque_pelo_menos_uma_zona"); return; }
            foreach (var z in sel) _draft.Zones[z] = hex;
            _draft.Color1 = _draft.Zones[0];
        }
        else if (_paintTarget.SelectedIndex == 1) _draft.Color2 = hex;
        else { _draft.Color1 = hex; if (_draft.Kind == "builtin") _draft.Zones[0] = hex; }

        if (!fromWheel) SyncWheelFromDraft();
        Changed();
    }

    private void Changed()
    {
        if (_loading) return;
        _engine?.SetLightPreview(_draft);
        _debounce.Stop(); _debounce.Start();
    }

    private async Task ApplyAsync()
    {
        if (_engine == null) return;
        var want = _draft.Clone();
        _status.Text = _engine.LightOutput ? Loc.T("light.gravando_no_teclado") : Loc.T("light.so_previa_o_teclado_nao");
        var problem = await Task.Run(() => _engine.ApplyLight(want));
        if (!_engine.LightOutput) return;
        _status.Text = problem == null
            ? (want.Kind == "fx"
                ? (CurrentEffect.UsesKeys ? Loc.T("light.aplicado_teclas_hint") : Loc.T("light.aplicado_o_app_toca_o"))
                : want.Kind == "static" ? Loc.T("light.aplicado_a_leitura_do_firmware") : Loc.T("light.aplicado_a_leitura_confirmou_cor"))
            : Loc.T("light.nao_confirmado") + problem + ".";
    }

    private async void RunAction(string working, Func<string?> action, string done)
    {
        _status.Text = working;
        var problem = await Task.Run(action);
        _status.Text = problem == null ? done : Loc.T("light.nao_confirmado") + problem + ".";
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
        _status.Text = err ?? Loc.T("light.perfil_salvo", (object)_presetName.Text.Trim());
        if (err == null) { RefreshPresets(); BuildRules(); }
    }

    private void LoadPreset()
    {
        var p = _engine?.LightPresets.FirstOrDefault(x => x.Name == _presets.SelectedItem as string);
        if (p == null) { _status.Text = Loc.T("light.escolha_um_perfil"); return; }
        _draft = p.Config.Clone(); LoadFromDraft(); Changed();
        _status.Text = Loc.T("light.perfil_carregado", (object)p.Name);
    }

    private void DeletePreset()
    {
        if (_presets.SelectedItem is not string name) return;
        _engine?.DeleteLightPreset(name);
        RefreshPresets(); BuildRules();
        _status.Text = Loc.T("light.perfil_apagado", (object)name);
    }

    private static ControlTemplate SwatchTemplate()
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

    private static ControlTemplate FlatBtnTemplate()
    {
        var t = new ControlTemplate(typeof(Button));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        t.VisualTree = cp;
        return t;
    }

    private void Visibility_Changed()
    {
        bool show = IsVisible && Window.GetWindow(this) is { WindowState: not WindowState.Minimized, IsVisible: true };
        if (show == !_hidden) return;
        _hidden = !show;
        if (show) { _engine?.SetLightPreview(_draft); UpdateGalleryTimer(); }
        else Halt();
    }

    private void Halt()
    {
        _galTimer.Stop();
        foreach (var c in _galCards) if (c.thumb.HoldsPicture) c.thumb.Release();
        _engine?.PausePreview();
        _hidden = true;
    }
}

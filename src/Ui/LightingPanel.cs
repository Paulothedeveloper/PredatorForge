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
        public string Key => Kind == "static" ? "static" : $"{Kind}:{Id}";
        public string GroupLabel => ZoneFx.GroupLabel(Group);
        public override string ToString() => Name;
    }

    private static readonly string[] GroupOrder = { "basic", "kb", "Animados", "Natureza", "Música", "Digitação", "Seus" };
    private static readonly (string name, string hex)[] Palette =
    {
        ("light.brasa", "F2542D"), ("light.papel", "ECE6DA"), ("light.vermelho", "FF0000"), ("light.amarelo", "FFC800"), ("light.verde", "00FF00"),
        ("light.ciano", "00FFFF"), ("light.azul", "0050FF"), ("light.roxo", "A000FF"), ("light.rosa", "FF00A0"), ("light.preto", "000000"),
    };

    private readonly Engine? _engine;
    private readonly FrameworkElement _res;
    private LightConfig _draft;
    private readonly KeyboardView _view = new() { MinHeight = 150 };
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly TextBox _search = new() { MinWidth = 240, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
    private readonly WrapPanel _filterBar = new() { Margin = new Thickness(0, 8, 0, 6) };
    private readonly WrapPanel _gallery = new();
    private readonly RockerSwitch _favSwitch = new();
    private readonly HashSet<string> _localFavs = new(StringComparer.OrdinalIgnoreCase);
    private string _activeFilter = "all";
    private readonly List<(System.Windows.Controls.Primitives.ToggleButton btn, string filter)> _filterBtns = new();
    private readonly TextBlock _effectNote = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 8, 0, 10) };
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
        foreach (var cb in new[] { _paintTarget, _direction, _overlay, _presets }) LiveMotion.AnimateDropdown(cb);
        Children.Add(Tile(PreviewTile()));
        Children.Add(Tile(EffectTile()));
        Children.Add(Tile(ProfilesTile()));
        Children.Add(Tile(KeyboardTile()));
        Children.Add(Tile(RulesTile()));
        var notice = new Border { Style = (Style)_res.FindResource("Notice"), Margin = new Thickness(0, 0, 0, 14), Child = _status };
        Children.Add(notice);

        _view.Pull = buf => { if (_engine != null) _engine.CopyLightFrame(_draft, buf); else for (int z = 0; z < 4; z++) buf[z] = Rgb.Parse(_draft.Zones[z]); };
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
            _status.Text = sel.Count == 0 ? Loc.T("light.nenhuma_zona_marcada") : Loc.T("light.zonas_marcadas") + string.Join(", ", sel.Select(z => z + 1).OrderBy(z => z)) + Loc.T("light.escolha_uma_cor_para_pinta");
        };
        if (engine == null) _status.Text = Loc.T("light.modo_demonstracao_o_teclado_desenhado");
        else if (!engine.KeyboardAvailable) _status.Text = Loc.T("light.sem_o_controle_acer_neste");
        else _status.Text = Loc.T("light.escolha_um_efeito_ele_aparece");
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

    private bool IsFavorite(string key) => _engine != null ? _engine.IsFavoriteEffect(key) : _localFavs.Contains(key);

    private void BuildEffectList()
    {
        _items = new List<EffectItem> { new("static", "", Loc.T("light.cor_fixa_por_zona"), GroupOrder[0], 0, false, false) };
        foreach (var (label, mode) in new[] { (Loc.T("light.respirar"), AcerWmi.KbMode.Breath), (Loc.T("light.neon"), AcerWmi.KbMode.Neon), (Loc.T("light.onda"), AcerWmi.KbMode.Wave), (Loc.T("light.shifting"), AcerWmi.KbMode.Shifting), (Loc.T("light.zoom"), AcerWmi.KbMode.Zoom) })
            _items.Add(new("builtin", mode.ToString(), label, GroupOrder[1], KbZones.UsesColor(mode) ? 1 : 0, false, false));
        foreach (var fx in ZoneFx.CreateAll()) _items.Add(new("fx", fx.Id, fx.Name, fx.Group, fx.ColorsUsed, fx.UsesAudio, fx.UsesKeys));
        _items.Add(new("fx", SequenceFx.FxId, Loc.T("light.sequencia_dos_seus_perfis"), GroupOrder[6], 0, false, false));
        _items = _items.OrderBy(i => Array.IndexOf(GroupOrder, i.Group)).ToList();
    }

    private void SelectEffect(EffectItem it)
    {
        if (_loading) return;
        _view.Crossfade();   // a different effect: blend to it instead of jumping
        _draft.Kind = it.Kind; _draft.Id = it.Id;
        if (it.Kind == "fx" && it.Id.StartsWith("nitro-type")) _draft.Overlay = "";
        Changed();
        Reveal();
        RenderGallery();
    }

    private Rgb[] SampleSwatch(EffectItem it)
    {
        var z = new Rgb[4];
        try
        {
            if (it.Kind == "static")
            {
                for (int i = 0; i < 4; i++) z[i] = Rgb.Parse(_draft.Zones[i]);
                return z;
            }
            var settings = new FxSettings
            {
                Color = Rgb.Parse(_draft.Color1), Color2 = Rgb.Parse(_draft.Color2),
                AutoColor = _draft.AutoColor, Speed = 1.0, Direction = _draft.Direction,
            };
            var bands = new float[] { 0.75f, 0.55f, 0.85f, 0.45f };
            var ctx = new FxContext(0.5, 0.5, 0.05, settings, bands, 0.7f, new[] { 1 });
            if (it.Kind == "builtin" && Enum.TryParse<AcerWmi.KbMode>(it.Id, out var mode))
                new KbPreviewFx(mode).Render(z, ctx);
            else if (ZoneFx.Create(it.Id) is { } fx)
                fx.Render(z, ctx);
            else
                for (int i = 0; i < 4; i++) z[i] = Rgb.Parse(_draft.Zones[i]);
        }
        catch { for (int i = 0; i < 4; i++) z[i] = Rgb.Parse(_draft.Color1); }
        return z;
    }

    private void RenderGallery()
    {
        _gallery.Children.Clear();
        string q = _search.Text.Trim();
        var current = CurrentItem;
        var filtered = _items.Where(it =>
        {
            bool catOk = _activeFilter switch
            {
                "all" => true,
                "fav" => IsFavorite(it.Key),
                "kb" => it.Group is "basic" or "kb" or "Seus",
                _ => it.Group == _activeFilter,
            };
            if (!catOk) return false;
            if (q.Length == 0) return true;
            return it.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || it.GroupLabel.Contains(q, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        if (filtered.Count == 0)
        {
            _gallery.Children.Add(new TextBlock
            {
                Text = Loc.T("light.no_effects_match"),
                Foreground = (Brush)_res.FindResource("Muted"),
                FontSize = 12, Margin = new Thickness(2, 6, 0, 6),
            });
            return;
        }

        var bgNormal = (Brush)_res.FindResource("Control");
        var bgActive = Tok.B("raised");
        var strokeNormal = (Brush)_res.FindResource("Stroke");
        var strokeActive = (Brush)_res.FindResource("Accent");
        var fg = (Brush)_res.FindResource("Fg");
        var muted = (Brush)_res.FindResource("Muted");

        foreach (var item in filtered)
        {
            var it = item;
            bool selected = it.Key == current.Key;
            bool fav = IsFavorite(it.Key);
            var swatch = SampleSwatch(it);

            var strip = new Grid { Height = 8, Margin = new Thickness(0, 0, 0, 6) };
            for (int i = 0; i < 4; i++)
            {
                strip.ColumnDefinitions.Add(new ColumnDefinition());
                var c = swatch[i];
                var seg = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B)),
                    Margin = new Thickness(i == 0 ? 0 : 1, 0, 0, 0),
                };
                Grid.SetColumn(seg, i);
                strip.Children.Add(seg);
            }

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition());
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nameTxt = new TextBlock { Text = it.Name, Foreground = fg, FontSize = 13, FontWeight = selected ? FontWeights.Bold : FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            Grid.SetColumn(nameTxt, 0);
            header.Children.Add(nameTxt);
            if (fav)
            {
                var badge = new TextBlock { Text = Loc.T("light.fav_badge"), Foreground = strokeActive, FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(8, 0, 0, 0) };
                Grid.SetColumn(badge, 1);
                header.Children.Add(badge);
            }

            var grpTxt = new TextBlock { Text = it.GroupLabel, Foreground = muted, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var body = new StackPanel();
            body.Children.Add(strip);
            body.Children.Add(header);
            body.Children.Add(grpTxt);

            var card = new Button
            {
                Width = 196, Margin = new Thickness(0, 0, 8, 8), Cursor = Cursors.Hand, FocusVisualStyle = null,
                Background = selected ? bgActive : bgNormal,
                BorderBrush = selected ? strokeActive : strokeNormal,
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                Content = body,
            };
            card.Template = GalleryCardTemplate();
            card.Click += (_, _) => SelectEffect(it);
            _gallery.Children.Add(card);
        }
    }

    private static ControlTemplate GalleryCardTemplate()
    {
        var t = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        border.SetValue(Border.PaddingProperty, new Thickness(10, 8, 10, 8));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
        border.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        border.AppendChild(cp);
        t.VisualTree = border;
        return t;
    }

    private UIElement PreviewTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label(Loc.T("light.teclado_previa_ao_vivo")));
        var layoutRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        layoutRow.Children.Add(new TextBlock { Text = Loc.T("light.layout_label"), Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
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
            Text = Loc.T("light.as_teclas_mostram_a_cor")
                 + Loc.T("light.os_efeitos_do_aplicativo_usam"),
        });
        return s;
    }

    private UIElement EffectTile()
    {
        var s = new StackPanel();
        s.Children.Add(Label("EFEITO"));

        // Search box with inline placeholder hint
        var searchGrid = new Grid { HorizontalAlignment = System.Windows.HorizontalAlignment.Left, MinWidth = 280 };
        var hint = new TextBlock
        {
            Text = Loc.T("light.search_hint"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(11, 0, 0, 0), IsHitTestVisible = false,
        };
        _search.Width = 280;
        _search.ToolTip = Loc.T("light.search_hint");
        _search.TextChanged += (_, _) => { hint.Visibility = string.IsNullOrEmpty(_search.Text) ? Visibility.Visible : Visibility.Collapsed; RenderGallery(); };
        searchGrid.Children.Add(_search);
        searchGrid.Children.Add(hint);
        s.Children.Add(searchGrid);

        // Mutually exclusive category filter chips (no stars, no checkmarks)
        var segStyle = (Style)_res.FindResource("Seg");
        var filters = new (string key, string label)[]
        {
            ("all", Loc.T("light.filter_all")),
            ("fav", Loc.T("light.filter_fav")),
            ("kb", Loc.T("group.kb")),
            ("Animados", Loc.T("group.Animados")),
            ("Natureza", Loc.T("group.Natureza")),
            ("Música", Loc.T("group.Música")),
            ("Digitação", Loc.T("group.Digitação")),
        };
        _filterBtns.Clear();
        _filterBar.Children.Clear();
        foreach (var (key, label) in filters)
        {
            var fk = key;
            var btn = new System.Windows.Controls.Primitives.ToggleButton
            {
                Content = label, Style = segStyle, FontSize = 12, Padding = new Thickness(12, 6, 12, 6), IsChecked = fk == _activeFilter,
            };
            btn.Click += (_, _) =>
            {
                _activeFilter = fk;
                foreach (var (b, f) in _filterBtns) b.IsChecked = f == fk;
                RenderGallery();
            };
            _filterBtns.Add((btn, fk));
            _filterBar.Children.Add(btn);
        }
        s.Children.Add(_filterBar);

        var galleryScroll = new ScrollViewer
        {
            MaxHeight = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _gallery, Margin = new Thickness(0, 2, 0, 6),
        };
        s.Children.Add(galleryScroll);

        // Favorite RockerSwitch for the currently selected effect (NO star icons!)
        s.Children.Add(SwitchRow(Loc.T("light.fav_label"), Loc.T("light.fav_desc"), _favSwitch, out _));
        _favSwitch.Requested += want =>
        {
            var key = CurrentItem.Key;
            if (_engine != null) _engine.SetFavoriteEffect(key, want);
            else { if (want) _localFavs.Add(key); else _localFavs.Remove(key); }
            _favSwitch.IsOn = want;
            RenderGallery();
        };

        s.Children.Add(_effectNote);

        // colours
        _colorBox.Children.Add(Label("COR"));
        var wrap = new WrapPanel();
        foreach (var (name, hex) in Palette)
        {
            var b = new Button
            {
                Width = 44, Height = 30, Margin = new Thickness(0, 0, 8, 8), ToolTip = Loc.T(name), Cursor = System.Windows.Input.Cursors.Hand, FocusVisualStyle = null,
                Background = new SolidColorBrush(Color.FromRgb(Convert.ToByte(hex[..2], 16), Convert.ToByte(hex[2..4], 16), Convert.ToByte(hex[4..], 16))),
                BorderBrush = (Brush)_res.FindResource("Stroke"), BorderThickness = new Thickness(1),
            };
            b.Template = Swatch();
            var h = hex; b.Click += (_, _) => Paint(h);
            wrap.Children.Add(b);
        }
        _colorBox.Children.Add(wrap);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        _paintTarget.ItemsSource = new[] { Loc.T("light.zonas_marcadas_2"), Loc.T("light.cor_1"), Loc.T("light.cor_2") };
        _paintTarget.SelectedIndex = 0;
        row.Children.Add(new TextBlock { Text = "Pintar:", Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        row.Children.Add(_paintTarget);
        row.Children.Add(new TextBlock { Text = "#", Foreground = (Brush)_res.FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 4, 0) });
        row.Children.Add(_hex);
        row.Children.Add(Btn(Loc.T("light.usar_esta_cor"), () => { if (KbZones.IsHex(_hex.Text)) Paint(_hex.Text); else _status.Text = Loc.T("light.use_6_digitos_hexadecimais_ex"); }));
        _hex.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && KbZones.IsHex(_hex.Text)) Paint(_hex.Text); };
        _colorBox.Children.Add(row);
        var autoRow = SwitchRow(Loc.T("light.cor_automatica"), Loc.T("light.arco_iris_que_flui_em"), _auto, out var autoNote);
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
        _bright.ValueChanged += (_, _) => { _brightLbl.Text = Loc.T("light.brilho", (object)((int)_bright.Value)); if (_loading) return; _draft.Brightness = (int)_bright.Value; _view.Brightness = _draft.Brightness; Changed(); };
        _speed.ValueChanged += (_, _) =>
        {
            if (_loading) return;
            if (_draft.Kind == "fx") _draft.FxSpeed = Math.Round(_speed.Value, 2); else _draft.KbSpeed = (int)_speed.Value;
            _speedLbl.Text = SpeedText(); Changed();
        };

        _dirBox.Children.Add(Label(Loc.T("light.direcao_da_onda")));
        _direction.ItemsSource = new[] { Loc.T("light.para_a_esquerda"), Loc.T("light.para_a_direita") };
        _direction.SelectionChanged += (_, _) => { if (_loading) return; _draft.Direction = _direction.SelectedIndex == 1 ? 2 : 1; Changed(); };
        _dirBox.Children.Add(_direction);
        s.Children.Add(_dirBox);

        _overlayBox.Children.Add(Label(Loc.T("light.digitacao_por_cima")));
        _overlay.ItemsSource = new[] { Loc.T("light.nenhuma") }.Concat(ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).Select(f => f.Name)).ToList();
        _overlay.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            var typing = ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).ToList();
            _draft.Overlay = _overlay.SelectedIndex <= 0 ? "" : typing[_overlay.SelectedIndex - 1].Id;
            Changed();
        };
        _overlayBox.Children.Add(_overlay);
        _overlayBox.Children.Add(new TextBlock { Text = Loc.T("light.overlay_hint"), Foreground = (Brush)_res.FindResource("Muted"), FontSize = 12, Margin = new Thickness(0, 4, 0, 0) });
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
        s.Children.Add(Label(Loc.T("light.perfis_de_luz")));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_presets);
        row.Children.Add(new TextBlock { Width = 10 });
        row.Children.Add(Btn(Loc.T("light.carregar"), LoadPreset));
        row.Children.Add(Btn(Loc.T("light.apagar"), DeletePreset));
        s.Children.Add(row);
        var save = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        save.Children.Add(_presetName);
        save.Children.Add(new TextBlock { Width = 10 });
        save.Children.Add(Btn(Loc.T("light.salvar_o_que_esta_na"), SavePreset, primary: true));
        s.Children.Add(save);
        s.Children.Add(new TextBlock
        {
            Text = Loc.T("light.um_perfil_guarda_o_efeito"),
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

        // initial states, read off the UI thread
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

    private UIElement RulesTile()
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
        return s;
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
            for (int i = 0; i < 5; i++) row.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 0 ? GridLength.Auto : GridLength.Auto });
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

    // ---------------- behaviour ----------------

    private string SpeedText() => _draft.Kind == "fx" ? Loc.T("light.velocidade", (object)(_draft.FxSpeed)) : $"VELOCIDADE  {_draft.KbSpeed}";

    private EffectItem CurrentItem => _items.FirstOrDefault(i => i.Kind == _draft.Kind && (i.Kind == "static" || i.Id == _draft.Id)) ?? _items[0];

    private void LoadFromDraft()
    {
        _loading = true;
        var item = CurrentItem;
        _favSwitch.IsOn = IsFavorite(item.Key);
        _bright.Value = _draft.Brightness; _brightLbl.Text = Loc.T("light.brilho", (object)(_draft.Brightness)); _view.Brightness = _draft.Brightness;
        _auto.IsOn = _draft.AutoColor;
        _direction.SelectedIndex = _draft.Direction == 2 ? 1 : 0;
        var typing = ZoneFx.CreateAll().Where(f => f.Group == ZoneFx.Typing).Select(f => f.Id).ToList();
        _overlay.SelectedIndex = _draft.Overlay.Length == 0 ? 0 : Math.Max(0, typing.IndexOf(_draft.Overlay) + 1);
        _view.SetSelection(new[] { 0, 1, 2, 3 });
        _loading = false;
        Reveal();
        RenderGallery();
        _engine?.SetLightPreview(_draft);
    }

    /// <summary>Shows only the controls the chosen effect uses.</summary>
    private void Reveal()
    {
        _loading = true;
        var it = CurrentItem;
        _favSwitch.IsOn = IsFavorite(it.Key);
        bool fx = it.Kind == "fx", builtin = it.Kind == "builtin", stat = it.Kind == "static";
        _colorBox.Visibility = stat || it.Colors > 0 || fx && it.Colors > 0 ? Visibility.Visible : Visibility.Collapsed;
        _paintTarget.ItemsSource = stat ? new[] { Loc.T("light.zonas_marcadas_2") } : it.Colors >= 2 ? new[] { Loc.T("light.cor_1"), Loc.T("light.cor_2") } : new[] { Loc.T("light.cor_1") };
        _paintTarget.SelectedIndex = 0;
        bool movingColor = fx && it.Colors > 0 || builtin && it.Colors > 0;
        _auto.Visibility = fx && it.Colors > 0 ? Visibility.Visible : Visibility.Collapsed;
        _speedBox.Visibility = stat || fx && it.Id == SequenceFx.FxId && false ? Visibility.Collapsed : Visibility.Visible;
        if (fx) { _speed.Minimum = 0.25; _speed.Maximum = 3; _speed.TickFrequency = 0.25; _speed.Value = Math.Clamp(_draft.FxSpeed, 0.25, 3); }
        else { _speed.Minimum = 1; _speed.Maximum = 9; _speed.TickFrequency = 1; _speed.Value = Math.Clamp(_draft.KbSpeed, 1, 9); }
        _speedLbl.Text = SpeedText();
        _dirBox.Visibility = builtin && it.Id == "Wave" ? Visibility.Visible : Visibility.Collapsed;
        _overlayBox.Visibility = fx && !it.Keys && !it.Audio ? Visibility.Visible : Visibility.Collapsed;
        _effectNote.Text = stat ? Loc.T("light.cada_zona_fica_com_a")
            : builtin ? Loc.T("light.roda_no_proprio_teclado_continua") + (it.Colors > 0 ? Loc.T("light.usa_a_cor_1") : Loc.T("light.usa_cores_do_proprio_firmware")) + Loc.T("light.a_previa_e_aproximada")
            : it.Audio ? Loc.T("light.acompanha_o_som_que_o")
            : it.Keys ? Loc.T("light.reage_as_teclas_digitadas_so")
            : it.Id == SequenceFx.FxId ? Loc.T("light.toca_em_ordem_os_perfis")
            : Loc.T("light.roda_enquanto_o_app_estiver");
        _loading = false;
    }

    private void Paint(string hex)
    {
        hex = hex.ToUpperInvariant();
        var it = CurrentItem;
        if (it.Kind == "static")
        {
            var sel = _view.Selection;
            if (sel.Count == 0) { _status.Text = Loc.T("light.marque_pelo_menos_uma_zona"); return; }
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
        _debounce.Stop(); _debounce.Start();   // writes to the keyboard once the user stops moving things
    }

    private async Task ApplyAsync()
    {
        if (_engine == null) return;
        var want = _draft.Clone();
        _status.Text = _engine.LightOutput ? Loc.T("light.gravando_no_teclado") : Loc.T("light.so_previa_o_teclado_nao");
        var problem = await Task.Run(() => _engine.ApplyLight(want));
        if (!_engine.LightOutput) return;
        _status.Text = problem == null
            ? (want.Kind == "fx" ? Loc.T("light.aplicado_o_app_toca_o") : want.Kind == "static" ? Loc.T("light.aplicado_a_leitura_do_firmware") : Loc.T("light.aplicado_a_leitura_confirmou_cor"))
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
        _status.Text = err ?? Loc.T("light.perfil_salvo", (object)(_presetName.Text.Trim()));
        if (err == null) { RefreshPresets(); BuildRules(); }
    }

    private void LoadPreset()
    {
        var p = _engine?.LightPresets.FirstOrDefault(x => x.Name == _presets.SelectedItem as string);
        if (p == null) { _status.Text = Loc.T("light.escolha_um_perfil"); return; }
        _draft = p.Config.Clone(); LoadFromDraft(); Changed();
        _status.Text = Loc.T("light.perfil_carregado", (object)(p.Name));
    }

    private void DeletePreset()
    {
        if (_presets.SelectedItem is not string name) return;
        _engine?.DeleteLightPreset(name);
        RefreshPresets(); BuildRules();
        _status.Text = Loc.T("light.perfil_apagado", (object)(name));
    }

    // ---- live frames: only while the screen is actually visible ----

    private void Visibility_Changed()
    {
        bool show = IsVisible && Window.GetWindow(this) is { WindowState: not WindowState.Minimized, IsVisible: true };
        if (show == !_hidden) return;
        _hidden = !show;
        if (show) { _engine?.SetLightPreview(_draft); }
        else Halt();
    }

    private void Halt()
    {
        _engine?.PausePreview();
        _hidden = true;
    }
}

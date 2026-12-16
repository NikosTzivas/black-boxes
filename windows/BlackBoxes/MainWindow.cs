using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace BlackBoxes;

/// <summary>
/// The small pink control panel. A normal window (visible in the taskbar), so it is not
/// stuck on top of everything. It can collapse to a pill. Closing it hides it to the tray.
/// </summary>
internal sealed class MainWindow : Window
{
    private const double CollapsedW = 270, CollapsedH = 80;
    private const double ExpandedW = 360;

    private readonly AppState _s;
    private readonly Action _quit;
    private readonly Border _root = new();

    private UIElement _card = null!;
    private UIElement _pill = null!;
    private bool _collapsedShown;

    // dynamic parts of the expanded card
    private readonly TextBlock _count = Theme.Text("0", 34, FontWeights.ExtraBold, Theme.Pink2Brush);
    private readonly TextBlock _nowLine = Theme.Text("", 10, null, Theme.Muted);
    private readonly TextBlock _pillText = Theme.Text("", 12, FontWeights.Bold);
    private readonly Ellipse _pillDot = new() { Width = 8, Height = 8, Margin = new Thickness(0, 0, 5, 0) };
    private PillButton _editBtn = null!;
    private PillButton _hideBtn = null!;
    private PillButton _clearBtn = null!;
    private Border _ocrWarn = null!;
    private readonly StackPanel _list = new() { Margin = new Thickness(0, 6, 0, 0) };
    private readonly StackPanel _detail = new();
    private Guid? _detailFor;

    /// <summary>Set by Quit: without it, closing the window only hides it to the tray.</summary>
    public bool AllowClose { get; set; }

    public MainWindow(AppState state, Action quit)
    {
        _s = state;
        _quit = quit;

        Title = AppInfo.Name;
        if (Theme.Logo != null) Icon = Theme.Logo;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = true;

        _root.Margin = new Thickness(10);
        _root.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = 0.3 };
        Content = _root;

        _card = BuildCard();
        _pill = BuildPill();

        Closing += (_, e) =>
        {
            if (AllowClose) return;
            e.Cancel = true;   // Alt+F4 hides to the tray
            Hide();
        };

        _collapsedShown = !_s.Collapsed;   // force the first ApplyCollapse
        PlaceInitial();
        Refresh();
        _s.Changed += Refresh;
    }

    // MARK: window placement

    private void PlaceInitial()
    {
        var wa = SystemParameters.WorkArea;
        Width = _s.Collapsed ? CollapsedW : ExpandedW;
        Height = _s.Collapsed ? CollapsedH : ExpandedHeight();
        Left = wa.Right - Width - 6;
        Top = wa.Bottom - Height - 6;
    }

    private static double ExpandedHeight() => Math.Min(740, SystemParameters.WorkArea.Height - 30);

    private void ApplyCollapse()
    {
        _collapsedShown = _s.Collapsed;
        _root.Child = _s.Collapsed ? _pill : _card;

        var wa = SystemParameters.WorkArea;
        double newW = _s.Collapsed ? CollapsedW : ExpandedW;
        double newH = _s.Collapsed ? CollapsedH : ExpandedHeight();
        double right = Left + Width;
        bool nearBottom = Top + Height / 2 > wa.Top + wa.Height / 2;
        double bottom = Top + Height;

        Width = newW;
        Height = newH;
        Left = Math.Max(wa.Left, right - newW);
        Top = nearBottom ? Math.Max(wa.Top, bottom - newH) : Top;
    }

    /// <summary>Show the panel again (tray click, second launch) on the CURRENT virtual desktop.</summary>
    public void Restore()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        if (_s.CurrentDesktop != "") Desktops.Move(hwnd, _s.CurrentDesktop);
        Activate();
    }

    private void DragWindow(object sender, MouseButtonEventArgs e)
    {
        try { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
        catch { /* ignore: happens if the button was released meanwhile */ }
    }

    // MARK: collapsed pill

    private UIElement BuildPill()
    {
        var row = new Grid { Margin = new Thickness(14, 0, 8, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var logo = LogoTitle(15);
        Grid.SetColumn(logo, 0);
        row.Children.Add(logo);

        var expand = new GlyphButton(Theme.GlyphAdd, Brushes.White, Theme.Solid(Color.FromArgb(64, 255, 255, 255)));
        expand.Click += () => _s.SetCollapsed(false);
        Grid.SetColumn(expand, 2);
        row.Children.Add(expand);

        var pill = new Border
        {
            Background = Theme.Gradient(),
            CornerRadius = new CornerRadius(40),
            BorderBrush = Theme.Solid(Color.FromArgb(100, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            Child = row
        };
        pill.MouseLeftButtonDown += DragWindow;
        return pill;
    }

    private static UIElement LogoTitle(double size)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (Theme.Logo != null)
            row.Children.Add(new Image { Source = Theme.Logo, Width = 34, Height = 34, Margin = new Thickness(0, 0, 8, 0) });
        var t = Theme.Text(AppInfo.Name, size, FontWeights.Bold, Brushes.White);
        t.VerticalAlignment = VerticalAlignment.Center;
        t.TextWrapping = TextWrapping.NoWrap;
        row.Children.Add(t);
        return row;
    }

    // MARK: expanded card

    private UIElement BuildCard()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // header
        var header = new Grid { Height = 50 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = LogoTitle(15);
        ((FrameworkElement)title).Margin = new Thickness(12, 0, 0, 0);
        header.Children.Add(title);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
        var tint = Theme.Solid(Color.FromArgb(64, 255, 255, 255));
        var collapse = new GlyphButton(Theme.GlyphMinus, Brushes.White, tint) { Margin = new Thickness(0, 0, 6, 0) };
        collapse.Click += () => _s.SetCollapsed(true);
        var minimize = new GlyphButton(Theme.GlyphMinimize, Brushes.White, tint);
        minimize.Click += () => WindowState = WindowState.Minimized;
        buttons.Children.Add(collapse);
        buttons.Children.Add(minimize);
        Grid.SetColumn(buttons, 1);
        header.Children.Add(buttons);
        var headerBar = new Border
        {
            Background = Theme.Gradient(),
            CornerRadius = new CornerRadius(22, 22, 0, 0),
            Child = header
        };
        headerBar.MouseLeftButtonDown += DragWindow;
        Grid.SetRow(headerBar, 0);
        grid.Children.Add(headerBar);

        // body
        var body = new StackPanel { Margin = new Thickness(14) };

        body.Children.Add(BuildStatus());
        body.Children.Add(BuildActions());
        _ocrWarn = BuildOcrWarning();
        body.Children.Add(_ocrWarn);

        var tplHeader = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        tplHeader.Children.Add(SectionTitle(L.T("section.templates")));
        var add = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Cursor = Cursors.Hand };
        add.Children.Add(Theme.Icon(Theme.GlyphAdd, 10, Theme.Pink2Brush));
        var addText = Theme.Text(" " + L.T("btn.new"), 12, FontWeights.SemiBold, Theme.Pink2Brush);
        addText.TextWrapping = TextWrapping.NoWrap;
        add.Children.Add(addText);
        add.MouseLeftButtonUp += (_, _) => CreateTemplate();
        tplHeader.Children.Add(add);
        body.Children.Add(tplHeader);
        body.Children.Add(_list);
        body.Children.Add(_detail);
        body.Children.Add(BuildFooter());

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = body
        };
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);

        return new Border
        {
            Background = Theme.Surface,
            CornerRadius = new CornerRadius(22),
            BorderBrush = Theme.Border,
            BorderThickness = new Thickness(1),
            Child = grid
        };
    }

    private static TextBlock SectionTitle(string text)
    {
        var t = Theme.Text(text.ToUpperInvariant(), 10, FontWeights.Bold, Theme.Muted);
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }

    private UIElement BuildStatus()
    {
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var countRow = new StackPanel { Orientation = Orientation.Horizontal };
        countRow.Children.Add(_count);
        var label = Theme.Text(L.T("count.label"), 13, null, Theme.Muted);
        label.Margin = new Thickness(6, 0, 0, 5);
        label.VerticalAlignment = VerticalAlignment.Bottom;
        countRow.Children.Add(label);
        top.Children.Add(countRow);

        var pillRow = new StackPanel { Orientation = Orientation.Horizontal };
        pillRow.Children.Add(_pillDot);
        _pillDot.VerticalAlignment = VerticalAlignment.Center;
        _pillText.VerticalAlignment = VerticalAlignment.Center;
        pillRow.Children.Add(_pillText);
        var pill = new Border
        {
            Background = Theme.Solid(Color.FromRgb(0xFF, 0xF0, 0xF5)),
            BorderBrush = Theme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(20),
            Padding = new Thickness(10, 5, 10, 5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = pillRow
        };
        Grid.SetColumn(pill, 2);
        top.Children.Add(pill);

        var box = new StackPanel();
        box.Children.Add(top);
        _nowLine.Margin = new Thickness(0, 4, 0, 0);
        box.Children.Add(_nowLine);
        return box;
    }

    private UIElement BuildActions()
    {
        var box = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };

        _editBtn = new PillButton(Theme.GlyphEdit, L.T("btn.edit"), prominent: true);
        _editBtn.Click += () =>
        {
            if (_s.Editing) _s.SetEditing(false);
            else _s.StartEditing();
        };
        box.Children.Add(_editBtn);

        var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _hideBtn = new PillButton(Theme.GlyphHide, L.T("btn.hide"));
        _hideBtn.Click += () => _s.ToggleVisible();
        Grid.SetColumn(_hideBtn, 0);
        row.Children.Add(_hideBtn);

        _clearBtn = new PillButton(Theme.GlyphTrash, L.T("btn.clear"), danger: true);
        _clearBtn.Click += () => _s.ClearSelectedBoxes();
        Grid.SetColumn(_clearBtn, 2);
        row.Children.Add(_clearBtn);

        box.Children.Add(row);
        return box;
    }

    private Border BuildOcrWarning()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = Theme.Icon(Theme.GlyphWarning, 14, Theme.Warning);
        icon.Margin = new Thickness(0, 0, 8, 0);
        icon.VerticalAlignment = VerticalAlignment.Top;
        row.Children.Add(icon);
        var text = Theme.Text(L.T("warn.ocr"), 11, null, Theme.Ink);
        text.MaxWidth = 270;
        row.Children.Add(text);
        return new Border
        {
            Margin = new Thickness(0, 12, 0, 0),
            Padding = new Thickness(10),
            CornerRadius = new CornerRadius(12),
            Background = Theme.WarnBack,
            BorderBrush = Theme.Warning,
            BorderThickness = new Thickness(1),
            Visibility = Visibility.Collapsed,
            Child = row
        };
    }

    private UIElement BuildFooter()
    {
        var grid = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        grid.Children.Add(Theme.Text("v" + AppInfo.Version, 10, null, Theme.Muted));

        var quit = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Cursor = Cursors.Hand };
        quit.Children.Add(Theme.Icon(Theme.GlyphPower, 10, Theme.Muted));
        var q = Theme.Text(" " + L.T("btn.quit"), 12, null, Theme.Muted);
        q.TextWrapping = TextWrapping.NoWrap;
        quit.Children.Add(q);
        quit.MouseLeftButtonUp += (_, _) => _quit();
        grid.Children.Add(quit);
        return grid;
    }

    // MARK: refresh

    private void Refresh()
    {
        if (_collapsedShown != _s.Collapsed) ApplyCollapse();

        _count.Text = _s.ShownCount.ToString();
        _nowLine.Text = L.T("now.line",
            _s.Context.AppName == "" ? "—" : _s.Context.AppName,
            _s.Context.Title ?? "—");

        if (_s.Editing) { _pillText.Text = L.T("status.editing"); _pillDot.Fill = Theme.Orange; }
        else if (_s.BoxesVisible) { _pillText.Text = L.T("status.active"); _pillDot.Fill = Theme.Green; }
        else { _pillText.Text = L.T("status.hidden"); _pillDot.Fill = Theme.Grey; }

        _editBtn.Set(_s.Editing ? Theme.GlyphDone : Theme.GlyphEdit, L.T(_s.Editing ? "btn.done" : "btn.edit"));
        _hideBtn.Set(_s.BoxesVisible ? Theme.GlyphHide : Theme.GlyphShow, L.T(_s.BoxesVisible ? "btn.hide" : "btn.show"));
        _clearBtn.IsEnabled = _s.Selected != null;
        _ocrWarn.Visibility = (_s.UsesKeywords && _s.OcrMissing) ? Visibility.Visible : Visibility.Collapsed;

        RebuildList();
        // the settings area holds text boxes: rebuild it only when the selection changes,
        // otherwise typing would lose focus on every keystroke
        if (_detailFor != _s.SelectedId) RebuildDetail();
    }

    private void CreateTemplate()
    {
        var name = Prompt.Ask(L.T("prompt.title"), L.T("prompt.info"),
            L.T("template.default", _s.Templates.Count + 1));
        if (name != null) _s.NewTemplate(name);
    }

    // MARK: template list

    private void RebuildList()
    {
        _list.Children.Clear();
        if (_s.Templates.Count == 0)
        {
            var empty = Theme.Text(L.T("empty.templates"), 12, null, Theme.Muted);
            empty.Margin = new Thickness(0, 6, 0, 0);
            _list.Children.Add(empty);
            return;
        }
        foreach (var t in _s.Templates) _list.Children.Add(TemplateRow(t));
    }

    private string ScopeSummary(Template t)
    {
        var parts = new System.Collections.Generic.List<string> { t.Scope.AppName ?? L.T("scope.anyapp") };
        if (!string.IsNullOrEmpty(t.Scope.TitleContains)) parts.Add("“" + t.Scope.TitleContains + "”");
        if (!string.IsNullOrEmpty(t.Scope.DesktopId)) parts.Add(L.T("scope.desktop"));
        if (t.Keywords.Count > 0) parts.Add(L.T("scope.words", t.Keywords.Count));
        return string.Join(" · ", parts);
    }

    private UIElement TemplateRow(Template t)
    {
        bool selected = _s.SelectedId == t.Id;
        bool live = _s.IsActive(t);
        int count = t.Layout.Values.Sum(l => l.Count);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = new Ellipse { Width = 8, Height = 8, Fill = live ? Theme.Green : Theme.Grey, Margin = new Thickness(0, 0, 8, 0) };
        Grid.SetColumn(dot, 0);
        grid.Children.Add(dot);

        var info = new StackPanel();
        var name = Theme.Text($"{t.Name}  ·  {count}", 13, FontWeights.SemiBold, Theme.AccentText);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.TextWrapping = TextWrapping.NoWrap;
        info.Children.Add(name);
        var scope = Theme.Text(ScopeSummary(t), 10, null, Theme.Muted);
        scope.TextTrimming = TextTrimming.CharacterEllipsis;
        scope.TextWrapping = TextWrapping.NoWrap;
        info.Children.Add(scope);
        var why = _s.MismatchReason(t);
        if (why != null) info.Children.Add(Theme.Text("✗ " + why, 10, null, Theme.Warning));
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var enabled = new CheckBox { IsChecked = t.Enabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
        enabled.Click += (_, e) =>
        {
            bool on = enabled.IsChecked == true;
            _s.Mutate(t.Id, x => x.Enabled = on);
            e.Handled = true;
        };
        Grid.SetColumn(enabled, 2);
        grid.Children.Add(enabled);

        var del = new GlyphButton(Theme.GlyphClose, Theme.Muted, null, 22, 10);
        del.Click += () => _s.Delete(t.Id);
        Grid.SetColumn(del, 3);
        grid.Children.Add(del);

        var row = new Border
        {
            Margin = new Thickness(0, 0, 0, 6),
            Padding = new Thickness(10, 8, 6, 8),
            CornerRadius = new CornerRadius(10),
            Background = selected ? Theme.RowSelected : Brushes.White,
            BorderBrush = selected ? Theme.Pink2Brush : Theme.Border,
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Child = grid
        };
        row.MouseLeftButtonUp += (_, _) => _s.Select(t.Id);
        return row;
    }

    // MARK: settings of the selected template

    private void RebuildDetail()
    {
        _detail.Children.Clear();
        var t = _s.Selected;
        _detailFor = _s.SelectedId;
        if (t == null) return;

        var title = SectionTitle(L.T("section.settings"));
        title.Margin = new Thickness(0, 14, 0, 6);
        _detail.Children.Add(title);

        // name
        var nameBox = new TextBox { Text = t.Name, Padding = new Thickness(4) };
        nameBox.TextChanged += (_, _) => _s.Mutate(t.Id, x => x.Name = nameBox.Text);
        _detail.Children.Add(nameBox);

        // only in this app
        var appCheck = new CheckBox
        {
            Content = L.T("toggle.app", t.Scope.AppName ?? "—"),
            IsChecked = !string.IsNullOrEmpty(t.Scope.ProcessName),
            Margin = new Thickness(0, 10, 0, 0)
        };
        appCheck.Click += (_, _) =>
        {
            bool on = appCheck.IsChecked == true;
            var ctx = _s.Context;
            _detailFor = null;   // label changes: rebuild the settings after this change
            _s.Mutate(t.Id, x =>
            {
                if (on && ctx.ProcessName != "") { x.Scope.ProcessName = ctx.ProcessName; x.Scope.AppName = ctx.AppName; }
                else { x.Scope.ProcessName = null; x.Scope.AppName = null; }
            });
        };
        _detail.Children.Add(appCheck);

        // window title
        var titleLabel = Theme.Text(L.T("label.title"), 12);
        titleLabel.Margin = new Thickness(0, 10, 0, 4);
        _detail.Children.Add(titleLabel);
        var titleBox = new TextBox { Text = t.Scope.TitleContains ?? "", Padding = new Thickness(4) };
        titleBox.TextChanged += (_, _) =>
            _s.Mutate(t.Id, x => x.Scope.TitleContains = titleBox.Text == "" ? null : titleBox.Text);
        _detail.Children.Add(titleBox);

        // virtual desktop
        var deskCheck = new CheckBox
        {
            Content = L.T("toggle.space"),
            IsChecked = !string.IsNullOrEmpty(t.Scope.DesktopId),
            Margin = new Thickness(0, 10, 0, 0)
        };
        deskCheck.Click += (_, _) =>
        {
            bool on = deskCheck.IsChecked == true;
            string current = _s.CurrentDesktop;
            _s.Mutate(t.Id, x => x.Scope.DesktopId = (on && current != "") ? current : null);
        };
        _detail.Children.Add(deskCheck);

        // keywords
        var kwLabel = Theme.Text(L.T("label.keywords"), 12);
        kwLabel.Margin = new Thickness(0, 10, 0, 4);
        _detail.Children.Add(kwLabel);
        var kwBox = new TextBox { Text = t.KeywordsText, Padding = new Thickness(4) };
        kwBox.TextChanged += (_, _) => _s.Mutate(t.Id, x => x.KeywordsText = kwBox.Text);
        _detail.Children.Add(kwBox);

        // re-capture
        var recapture = new PillButton(Theme.GlyphSync, L.T("btn.recapture")) { Margin = new Thickness(0, 12, 0, 0) };
        recapture.Click += () =>
        {
            _detailFor = null;
            _s.Recapture(t.Id);
        };
        _detail.Children.Add(recapture);
    }
}

/// <summary>A tiny modal dialog that asks for one line of text.</summary>
internal static class Prompt
{
    public static string? Ask(string title, string info, string def)
    {
        string? result = null;
        var box = new TextBox { Text = def, Padding = new Thickness(4), Margin = new Thickness(0, 10, 0, 0) };
        var ok = new Button { Content = L.T("prompt.create"), IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(8, 4, 8, 4) };
        var cancel = new Button { Content = L.T("prompt.cancel"), IsCancel = true, MinWidth = 80, Padding = new Thickness(8, 4, 8, 4) };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(Theme.Text(info, 12));
        panel.Children.Add(box);
        panel.Children.Add(buttons);

        var win = new Window
        {
            Title = title,
            Content = panel,
            Width = 360,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,   // the overlay windows are topmost too: stay above them
            ShowInTaskbar = false
        };
        ok.Click += (_, _) =>
        {
            var text = box.Text.Trim();
            if (text != "") { result = text; win.DialogResult = true; }
        };
        win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        win.ShowDialog();
        return result;
    }
}

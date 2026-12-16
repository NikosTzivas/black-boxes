using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace BlackBoxes;

// MARK: - One transparent element per window. Draws the boxes and handles editing.

internal sealed class BoxesCanvas : FrameworkElement
{
    private readonly AppState _state;
    private readonly int _screen;
    private readonly bool _keywordLayer;

    private Guid? _selected;
    private Rect? _draft;

    private enum DragKind { None, Draw, Move, Resize }
    private DragKind _drag = DragKind.None;
    private Point _start;
    private Guid _dragId;
    private Vector _offset;
    private Point _anchor;

    private static readonly Brush Solid = Frozen(new SolidColorBrush(Colors.Black));
    private static readonly Brush EditTint = Frozen(new SolidColorBrush(Color.FromArgb(32, 0, 0, 0)));
    private static readonly Brush EditFill = Frozen(new SolidColorBrush(Color.FromArgb(153, 0, 0, 0)));
    private static readonly Brush DraftFill = Frozen(new SolidColorBrush(Color.FromArgb(128, 0, 0, 0)));
    private static readonly Color Accent = Color.FromRgb(0xEB, 0x5C, 0x99);
    private static readonly Pen SelectedPen = FrozenPen(new SolidColorBrush(Accent), 2);
    private static readonly Pen NormalPen = FrozenPen(new SolidColorBrush(Color.FromArgb(204, 255, 255, 255)), 2);
    private static readonly Brush HintFill = Frozen(new SolidColorBrush(Color.FromArgb(242, 0xEB, 0x5C, 0x99)));

    private static Brush Frozen(SolidColorBrush b) { b.Freeze(); return b; }
    private static Pen FrozenPen(Brush b, double w) { var p = new Pen(b, w); p.Freeze(); return p; }

    public BoxesCanvas(AppState state, int screen, bool keywordLayer)
    {
        _state = state;
        _screen = screen;
        _keywordLayer = keywordLayer;
        Focusable = !keywordLayer;
        SnapsToDevicePixels = true;
    }

    // MARK: geometry helpers

    private Rect ToRect(Box b) =>
        new Rect(b.X * ActualWidth, b.Y * ActualHeight, b.W * ActualWidth, b.H * ActualHeight);

    private Rect ToRect(NRect n) =>
        new Rect(n.X * ActualWidth, n.Y * ActualHeight, n.W * ActualWidth, n.H * ActualHeight);

    private Box Normalize(Rect r, Guid id) => new Box
    {
        Id = id,
        X = r.X / ActualWidth,
        Y = r.Y / ActualHeight,
        W = r.Width / ActualWidth,
        H = r.Height / ActualHeight
    };

    private Rect Clamp(Rect r)
    {
        var c = Rect.Intersect(r, new Rect(0, 0, ActualWidth, ActualHeight));
        return c.IsEmpty ? new Rect(0, 0, 0, 0) : c;
    }

    /// <summary>If p is near a corner of r: the OPPOSITE corner (the fixed point while resizing).</summary>
    private static Point? ResizeAnchor(Point p, Rect r)
    {
        var corners = new[] { r.TopLeft, r.TopRight, r.BottomLeft, r.BottomRight };
        var opposite = new[] { r.BottomRight, r.BottomLeft, r.TopRight, r.TopLeft };
        for (int i = 0; i < 4; i++)
            if ((p - corners[i]).Length <= 14) return opposite[i];
        return null;
    }

    private void Replace(Guid id, Rect r)
    {
        var boxes = _state.EditableBoxes(_screen);
        int i = boxes.FindIndex(b => b.Id == id);
        if (i < 0) return;
        boxes[i] = Normalize(r, id);
        _state.SetEditableBoxes(_screen, boxes);
    }

    // MARK: drawing

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        if (_keywordLayer)
        {
            // keyword hits live in their own window that is excluded from screen capture,
            // so the OCR can still read the text underneath
            if (_state.BoxesVisible && !_state.Editing &&
                _state.Detected.TryGetValue(_screen, out var hits))
                foreach (var n in hits)
                    dc.DrawRoundedRectangle(Solid, null, ToRect(n), 3, 3);
            return;
        }

        if (_state.Editing)
        {
            // faint tint: the whole screen is clickable and it is clear that we are in edit mode
            dc.DrawRectangle(EditTint, null, new Rect(0, 0, w, h));

            foreach (var b in _state.EditableBoxes(_screen))
            {
                var r = ToRect(b);
                bool sel = _selected == b.Id;
                dc.DrawRoundedRectangle(EditFill, sel ? SelectedPen : NormalPen, r, 6, 6);
                if (sel)
                    foreach (var c in new[] { r.TopLeft, r.TopRight, r.BottomLeft, r.BottomRight })
                        dc.DrawEllipse(Brushes.White, SelectedPen, c, 6, 6);
            }

            if (_draft is Rect d)
                dc.DrawRoundedRectangle(DraftFill, SelectedPen, d, 6, 6);

            DrawHint(dc, w);
        }
        else if (_state.BoxesVisible)
        {
            foreach (var b in _state.VisibleBoxes(_screen))
                dc.DrawRoundedRectangle(Solid, null, ToRect(b), 4, 4);
        }
    }

    private void DrawHint(DrawingContext dc, double w)
    {
        var text = new FormattedText(
            L.T("edit.hint", _state.Selected?.Name ?? ""),
            CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Semibold"), 14, Brushes.White,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var pill = new Rect(w / 2 - text.Width / 2 - 16, 40, text.Width + 32, text.Height + 14);
        dc.DrawRoundedRectangle(HintFill, null, pill, pill.Height / 2, pill.Height / 2);
        dc.DrawText(text, new Point(pill.X + 16, pill.Y + 7));
    }

    // MARK: mouse (edit mode only)

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!_state.Editing || _keywordLayer) return;
        Focus();
        var p = e.GetPosition(this);
        var boxes = _state.EditableBoxes(_screen);

        if (_selected is Guid sid)
        {
            var sb = boxes.FirstOrDefault(b => b.Id == sid);
            if (sb != null && ResizeAnchor(p, ToRect(sb)) is Point anchor)
            {
                _drag = DragKind.Resize; _dragId = sid; _anchor = anchor;
                CaptureMouse();
                return;
            }
        }

        var hit = boxes.LastOrDefault(b => ToRect(b).Contains(p));
        if (hit != null)
        {
            _selected = hit.Id;
            var r = ToRect(hit);
            _drag = DragKind.Move; _dragId = hit.Id;
            _offset = new Vector(p.X - r.X, p.Y - r.Y);
            CaptureMouse();
            InvalidateVisual();
            return;
        }

        _selected = null;
        _drag = DragKind.Draw;
        _start = p;
        _draft = new Rect(p, new Size(0, 0));
        CaptureMouse();
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!_state.Editing || _keywordLayer || _drag == DragKind.None) return;
        var p = e.GetPosition(this);

        switch (_drag)
        {
            case DragKind.Draw:
                _draft = Clamp(new Rect(
                    Math.Min(_start.X, p.X), Math.Min(_start.Y, p.Y),
                    Math.Abs(p.X - _start.X), Math.Abs(p.Y - _start.Y)));
                InvalidateVisual();
                break;

            case DragKind.Move:
            {
                var b = _state.EditableBoxes(_screen).FirstOrDefault(bx => bx.Id == _dragId);
                if (b == null) break;
                var r = ToRect(b);
                double x = Math.Max(0, Math.Min(ActualWidth - r.Width, p.X - _offset.X));
                double y = Math.Max(0, Math.Min(ActualHeight - r.Height, p.Y - _offset.Y));
                Replace(_dragId, new Rect(x, y, r.Width, r.Height));
                break;
            }

            case DragKind.Resize:
            {
                var r = Clamp(new Rect(
                    Math.Min(_anchor.X, p.X), Math.Min(_anchor.Y, p.Y),
                    Math.Abs(p.X - _anchor.X), Math.Abs(p.Y - _anchor.Y)));
                if (r.Width >= 10 && r.Height >= 10) Replace(_dragId, r);
                break;
            }
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!_state.Editing || _keywordLayer) return;
        if (_drag == DragKind.Draw && _draft is Rect d && d.Width >= 10 && d.Height >= 10)
        {
            var boxes = _state.EditableBoxes(_screen);
            var nb = Normalize(d, Guid.NewGuid());
            boxes.Add(nb);
            _selected = nb.Id;
            _state.SetEditableBoxes(_screen, boxes);
        }
        _draft = null;
        _drag = DragKind.None;
        ReleaseMouseCapture();
        InvalidateVisual();
        _state.Persist();
    }

    public void DeleteSelected()
    {
        if (_selected is not Guid id) return;
        var boxes = _state.EditableBoxes(_screen);
        boxes.RemoveAll(b => b.Id == id);
        _selected = null;
        _state.SetEditableBoxes(_screen, boxes);
        _state.Persist();
    }

    public void ClearSelection()
    {
        _selected = null;
        _draft = null;
        _drag = DragKind.None;
    }
}

// MARK: - A borderless, topmost window that covers one screen

internal sealed class OverlayWindow : Window
{
    private readonly AppState _state;
    private readonly System.Windows.Forms.Screen _screen;
    private readonly bool _keywordLayer;
    private readonly BoxesCanvas _canvas;

    public IntPtr Hwnd { get; }
    public System.Windows.Forms.Screen Screen => _screen;
    public bool IsKeywordLayer => _keywordLayer;

    public OverlayWindow(AppState state, int index, System.Windows.Forms.Screen screen, bool keywordLayer)
    {
        _state = state;
        _screen = screen;
        _keywordLayer = keywordLayer;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = screen.Bounds.X;
        Top = screen.Bounds.Y;
        Width = 100;
        Height = 100;
        Title = "Black Boxes overlay";

        _canvas = new BoxesCanvas(state, index, keywordLayer);
        Content = _canvas;

        Hwnd = new WindowInteropHelper(this).EnsureHandle();
        if (keywordLayer)
        {
            // invisible to screenshots / OCR, so the scanner can still read the hidden text
            Native.SetWindowDisplayAffinity(Hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        }
        ApplyMode();
        Reposition();

        PreviewKeyDown += OnKey;
        ContentRendered += (_, _) => { ApplyMode(); Reposition(); };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(new Action(Reposition));
    }

    /// <summary>Exact physical-pixel placement (WPF works in DIPs and can be off by a few pixels).</summary>
    public void Reposition()
    {
        var b = _screen.Bounds;
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, Native.SWP_NOACTIVATE);
    }

    /// <summary>Locked = click-through and never takes focus. Editing = a normal interactive window.</summary>
    public void ApplyMode()
    {
        int ex = Native.GetWindowLong(Hwnd, Native.GWL_EXSTYLE);
        ex |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_LAYERED;
        bool interactive = _state.Editing && !_keywordLayer;
        if (interactive)
            ex &= ~(Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE);
        else
            ex |= Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE;
        Native.SetWindowLong(Hwnd, Native.GWL_EXSTYLE, ex);
    }

    public void RefreshView()
    {
        ApplyMode();
        _canvas.Cursor = (_state.Editing && !_keywordLayer) ? Cursors.Cross : null;
        if (!_state.Editing) _canvas.ClearSelection();
        _canvas.InvalidateVisual();
    }

    public void BeginEdit()
    {
        ApplyMode();
        Activate();
        Focus();
        _canvas.Focus();
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (!_state.Editing || _keywordLayer) return;
        if (e.Key == Key.Escape)
        {
            _state.SetEditing(false);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete || e.Key == Key.Back)
        {
            _canvas.DeleteSelected();
            e.Handled = true;
        }
    }
}

// MARK: - Keeps the overlay windows (2 per screen) in sync with the state

internal sealed class OverlayManager
{
    private readonly AppState _state;
    private readonly List<OverlayWindow> _windows = new();
    private bool _wasEditing;

    public OverlayManager(AppState state)
    {
        _state = state;
        Rebuild();
        _state.Changed += Refresh;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) =>
            Application.Current?.Dispatcher.BeginInvoke(new Action(Rebuild));
    }

    private void Rebuild()
    {
        foreach (var w in _windows) w.Close();
        _windows.Clear();

        var screens = System.Windows.Forms.Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            // layer 1: static boxes (visible to screen sharing, on purpose)
            // layer 2: keyword boxes (excluded from capture so that OCR can read the text)
            _windows.Add(new OverlayWindow(_state, i, screens[i], false));
            _windows.Add(new OverlayWindow(_state, i, screens[i], true));
        }
        foreach (var w in _windows) w.Show();
        foreach (var w in _windows) w.Reposition();
        if (_state.CurrentDesktop != "") MoveToDesktop(_state.CurrentDesktop);
        Refresh();
    }

    private void Refresh()
    {
        foreach (var w in _windows) w.RefreshView();

        if (_state.Editing && !_wasEditing)
        {
            var cursor = System.Windows.Forms.Cursor.Position;
            var target = _windows.FirstOrDefault(w => !w.IsKeywordLayer && w.Screen.Bounds.Contains(cursor))
                         ?? _windows.FirstOrDefault(w => !w.IsKeywordLayer);
            target?.BeginEdit();
        }
        _wasEditing = _state.Editing;
    }

    /// <summary>Windows has no "all desktops" flag, so the overlays follow the user.</summary>
    public void MoveToDesktop(string desktopId)
    {
        foreach (var w in _windows) Desktops.Move(w.Hwnd, desktopId);
    }
}

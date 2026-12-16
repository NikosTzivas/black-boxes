using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlackBoxes;

/// <summary>Design tokens + small reusable controls.</summary>
internal static class Theme
{
    public static readonly Color Pink1 = Color.FromRgb(0xF2, 0x8F, 0xBA);
    public static readonly Color Pink2 = Color.FromRgb(0xEB, 0x5C, 0x99);

    public static readonly Brush Pink2Brush = Solid(Pink2);
    public static readonly Brush AccentText = Solid(Color.FromRgb(0xBF, 0x40, 0x80));
    public static readonly Brush Border = Solid(Color.FromRgb(0xED, 0xCC, 0xD9));
    public static readonly Brush Surface = Solid(Color.FromRgb(0xFF, 0xF9, 0xFB));
    public static readonly Brush Ink = Solid(Color.FromRgb(0x2B, 0x1A, 0x24));
    public static readonly Brush Muted = Solid(Color.FromRgb(0x78, 0x66, 0x70));
    public static readonly Brush Danger = Solid(Color.FromRgb(0xBF, 0x33, 0x33));
    public static readonly Brush Warning = Solid(Color.FromRgb(0xD9, 0x73, 0x06));
    public static readonly Brush RowSelected = Solid(Color.FromRgb(0xFF, 0xE6, 0xF0));
    public static readonly Brush WarnBack = Solid(Color.FromRgb(0xFF, 0xF2, 0xDC));
    public static readonly Brush Green = Solid(Color.FromRgb(0x2E, 0xB8, 0x5C));
    public static readonly Brush Grey = Solid(Color.FromRgb(0xB5, 0xAA, 0xB0));
    public static readonly Brush Orange = Solid(Color.FromRgb(0xF5, 0x9E, 0x0B));

    /// <summary>Segoe MDL2 Assets ships with Windows 10 and 11.</summary>
    public static readonly FontFamily Icons = new FontFamily("Segoe MDL2 Assets");

    public const string GlyphEdit = "";
    public const string GlyphDone = "";
    public const string GlyphHide = "";
    public const string GlyphShow = "";
    public const string GlyphTrash = "";
    public const string GlyphAdd = "";
    public const string GlyphMinus = "";
    public const string GlyphMinimize = "";
    public const string GlyphClose = "";
    public const string GlyphPower = "";
    public const string GlyphSync = "";
    public const string GlyphWarning = "";

    public static Brush Solid(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public static Brush Gradient()
    {
        var b = new LinearGradientBrush(Pink1, Pink2, 45);
        b.Freeze();
        return b;
    }

    private static BitmapImage? _logo;
    public static BitmapImage? Logo
    {
        get
        {
            if (_logo != null) return _logo;
            try
            {
                var img = new BitmapImage(new Uri("pack://application:,,,/Assets/icon.png", UriKind.Absolute));
                img.Freeze();
                _logo = img;
            }
            catch
            {
                _logo = null;
            }
            return _logo;
        }
    }

    public static TextBlock Text(string text, double size = 12, FontWeight? weight = null, Brush? fg = null)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = weight ?? FontWeights.Normal,
            Foreground = fg ?? Ink,
            TextWrapping = TextWrapping.Wrap
        };
    }

    public static TextBlock Icon(string glyph, double size, Brush fg)
    {
        return new TextBlock
        {
            Text = glyph,
            FontFamily = Icons,
            FontSize = size,
            Foreground = fg,
            VerticalAlignment = VerticalAlignment.Center
        };
    }
}

/// <summary>A rounded button made of a Border (no control template needed).</summary>
internal sealed class PillButton : Border
{
    private readonly bool _prominent;
    private readonly bool _danger;
    public event Action? Click;

    public PillButton(string glyph, string text, bool prominent = false, bool danger = false)
    {
        _prominent = prominent;
        _danger = danger;
        CornerRadius = new CornerRadius(12);
        Padding = new Thickness(8, 9, 8, 9);
        Cursor = Cursors.Hand;
        Background = prominent ? Theme.Gradient() : Brushes.White;
        BorderBrush = Theme.Border;
        BorderThickness = new Thickness(1);
        Set(glyph, text);

        MouseEnter += (_, _) => { if (IsEnabled) Opacity = 0.85; };
        MouseLeave += (_, _) => Opacity = IsEnabled ? 1 : 0.4;
        MouseLeftButtonUp += (_, _) => { if (IsEnabled) Click?.Invoke(); };
        IsEnabledChanged += (_, _) => Opacity = IsEnabled ? 1 : 0.4;
    }

    public void Set(string glyph, string text)
    {
        Brush fg = _prominent ? Brushes.White : (_danger ? Theme.Danger : Theme.AccentText);
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        if (glyph != "")
        {
            var icon = Theme.Icon(glyph, 13, fg);
            icon.Margin = new Thickness(0, 0, 7, 0);
            row.Children.Add(icon);
        }
        var label = Theme.Text(text, 13, FontWeights.SemiBold, fg);
        label.TextWrapping = TextWrapping.NoWrap;
        label.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(label);
        Child = row;
    }
}

/// <summary>Small square button with a glyph, used in the header and for deleting.</summary>
internal sealed class GlyphButton : Border
{
    public event Action? Click;

    public GlyphButton(string glyph, Brush fg, Brush? background = null, double size = 28, double glyphSize = 13)
    {
        Width = size;
        Height = size;
        CornerRadius = new CornerRadius(8);
        Background = background ?? Brushes.Transparent;
        Cursor = Cursors.Hand;
        var icon = Theme.Icon(glyph, glyphSize, fg);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        Child = icon;
        MouseEnter += (_, _) => Opacity = 0.75;
        MouseLeave += (_, _) => Opacity = 1;
        MouseLeftButtonUp += (_, e) => { Click?.Invoke(); e.Handled = true; };
        MouseLeftButtonDown += (_, e) => e.Handled = true;   // do not start a window drag
    }
}

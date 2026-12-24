using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using KeyGlide.Core;
using KeyGlide.Windows;

namespace KeyGlide.App;

/// <summary>Draws the pad at a fixed design width. Put it in a Viewbox to size it.</summary>
public sealed class PadView : Canvas
{
    public const double DesignWidth = 640, MinimalHeight = 72;

    private static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    private static readonly FontFamily Words = new("Segoe UI Variable Text, Segoe UI");

    // The colours of a Windows 11 flyout, set on each draw so they follow light or dark mode.
    private Brush _back = null!, _tile = null!, _edge = null!, _text = null!, _accent = null!;

    private static Brush Solid(uint argb) =>
        new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));

    private static string Glyph(ActionKind kind) => kind switch
    {
        ActionKind.PreviousTrack => "\uE892",
        ActionKind.PlayPause => "\uE768",
        ActionKind.NextTrack => "\uE893",
        ActionKind.VolumeUp => "\uE995",
        ActionKind.VolumeDown => "\uE993",
        ActionKind.Mute => "\uE74F",
        ActionKind.Lock => "\uE72E",
        ActionKind.Sleep => "\uE708",
        ActionKind.Screenshot => "\uE722",
        ActionKind.TaskView => "\uE7C4",
        ActionKind.ShowDesktop => "\uE7F4",
        ActionKind.Copy => "\uE8C8",
        ActionKind.Paste => "\uE77F",
        ActionKind.Cut => "\uE8C6",
        ActionKind.Undo => "\uE7A7",
        ActionKind.Redo => "\uE7A6",
        ActionKind.SelectAll => "\uE8B3",
        ActionKind.NewTab => "\uE710",
        ActionKind.CloseTab => "\uE711",
        ActionKind.ReopenTab => "\uE81C",
        ActionKind.NextTab => "\uE72A",
        ActionKind.PreviousTab => "\uE72B",
        ActionKind.Open => "\uE8A7",
        ActionKind.Shortcut => "\uE765",
        _ => "\uE8D2",
    };

    public void Draw(Engine engine, Config config, bool minimal, Layout? preview = null)
    {
        var dark = SystemTheme.IsDark;
        _back = Solid(dark ? 0xFF2C2C2C : 0xFFF3F3F3);
        _tile = Solid(dark ? 0x12FFFFFF : 0xFFFFFFFF);
        _edge = Solid(dark ? 0x18FFFFFFu : 0x17000000u);
        _text = Solid(dark ? 0xFFFFFFFF : 0xFF1A1A1A);
        _accent = new SolidColorBrush(SystemColors.AccentColor);

        Children.Clear();
        Width = DesignWidth;
        var layout = preview ?? engine.Layout;
        var media = config.HasMediaRow(layout);
        Height = minimal ? MinimalHeight * (media ? 2 : 1) : DesignWidth / engine.Aspect;

        Children.Add(new Rectangle { Width = Width, Height = Height, Fill = _back, Stroke = _edge, RadiusX = 12, RadiusY = 12 });

        if (!minimal)
        {
            var (side, bottom) = (Width * SliderTracker.EdgeWidth, Height * SliderTracker.BottomHeight);
            var top = Height * ButtonRow.Height;
            var sideHeight = Height - top - (media ? bottom : 0); // the media row has the corners
            Strip(engine.Role(config.Left), 0, top, side, sideHeight);
            Strip(engine.Role(config.Right), Width - side, top, side, sideHeight);
            if (config.Bottom != SliderRole.Media) Strip(engine.Role(config.Bottom), side, Height - bottom, Width - 2 * side, bottom);
        }

        var width = Width / layout.Buttons.Count;
        var height = minimal ? MinimalHeight : Height * ButtonRow.Height;
        for (var i = 0; i < layout.Buttons.Count; i++)
            if (!layout.Buttons[i].Hidden)
                Tile(Glyph(layout.Buttons[i].Action), layout.Buttons[i].Caption, i * width, 0, width, height);

        if (media)
        {
            var rowHeight = minimal ? MinimalHeight : Height * SliderTracker.BottomHeight;
            for (var i = 0; i < Config.MediaButtons.Count; i++)
                Tile(Glyph(Config.MediaButtons[i].Action), Config.MediaButtons[i].Caption, i * width, Height - rowHeight, width, rowHeight);
        }

        if (minimal) return;

        if (engine.Trail.Count > 1)
            Children.Add(new Polyline
            {
                Stroke = _accent, StrokeThickness = 5, StrokeLineJoin = PenLineJoin.Round,
                Points = [.. engine.Trail.Select(p => new Point(p.X / engine.Aspect * Width, p.Y * Height))],
            });
        if (engine.Recognised.Length > 0)
            Label("", engine.Recognised, 0, Height * 0.4, Width, Height * 0.2, 28);
        foreach (var contact in engine.Contacts)
        {
            var dot = new Ellipse { Width = 36, Height = 36, Stroke = _accent, StrokeThickness = 4 };
            SetLeft(dot, contact.X * Width - 18);
            SetTop(dot, contact.Y * Height - 18);
            Children.Add(dot);
        }
    }

    private void Strip(SliderRole role, double x, double y, double width, double height)
    {
        if (role == SliderRole.Off) return;
        var glyph = role switch
        {
            SliderRole.Brightness => "\uE706",
            SliderRole.Volume => "\uE767",
            SliderRole.Seek => "\uE916",
            SliderRole.Scroll => "\uEC8F",
            _ => "\uE8D6",
        };
        Tile(glyph, role.ToString(), x, y, width, height);
    }

    // Buttons and slider strips share one look: a rounded tile with an icon over its name.
    private void Tile(string glyph, string text, double x, double y, double width, double height)
    {
        var fill = new Rectangle { Width = width - 8, Height = height - 8, Fill = _tile, Stroke = _edge, RadiusX = 8, RadiusY = 8 };
        SetLeft(fill, x + 4);
        SetTop(fill, y + 4);
        Children.Add(fill);
        Label(glyph, text, x + 6, y + 4, width - 12, height - 8, 16);
    }

    private void Label(string glyph, string text, double x, double y, double width, double height, double size)
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (glyph.Length > 0)
            stack.Children.Add(new TextBlock
            {
                Text = glyph, FontFamily = Icons, FontSize = 22, Foreground = _text,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4),
            });
        // One line, cut with an ellipsis: a long link must not push the icon out of its tile.
        stack.Children.Add(new TextBlock
        {
            Text = text, FontFamily = Words, FontSize = size, Foreground = _text,
            TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
        });
        var label = new Border { Width = width, Height = height, Child = stack };
        SetLeft(label, x);
        SetTop(label, y);
        Children.Add(label);
    }
}

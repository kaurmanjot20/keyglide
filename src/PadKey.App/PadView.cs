using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Draws the pad at a fixed design width. Put it in a Viewbox to size it.</summary>
public sealed class PadView : Canvas
{
    public const double DesignWidth = 640, MinimalHeight = 72;

    private static readonly Brush[] FingerColors =
        [Brushes.DeepSkyBlue, Brushes.Orange, Brushes.LimeGreen, Brushes.HotPink, Brushes.Gold];
    private static readonly Brush Back = new SolidColorBrush(Color.FromRgb(30, 34, 40));
    private static readonly Brush Zone = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));

    public void Draw(Engine engine, Config config, bool minimal, Layout? preview = null)
    {
        Children.Clear();
        Background = Back;
        Width = DesignWidth;
        var layout = preview ?? engine.Layout;
        var media = config.HasMediaRow(layout);
        Height = minimal ? MinimalHeight * (media ? 2 : 1) : DesignWidth / engine.Aspect;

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
                Tile(layout.Buttons[i].Caption, i * width, 0, width, height, 18);

        if (media)
        {
            var rowHeight = minimal ? MinimalHeight : Height * SliderTracker.BottomHeight;
            for (var i = 0; i < Config.MediaButtons.Count; i++)
                Tile(Config.MediaButtons[i].Caption, i * width, Height - rowHeight, width, rowHeight, 18);
        }

        if (minimal) return;

        if (engine.Trail.Count > 1)
            Children.Add(new Polyline
            {
                Stroke = Brushes.DeepSkyBlue, StrokeThickness = 5, StrokeLineJoin = PenLineJoin.Round,
                Points = [.. engine.Trail.Select(p => new Point(p.X / engine.Aspect * Width, p.Y * Height))],
            });
        if (engine.Recognised.Length > 0)
            Label(engine.Recognised, 0, Height * 0.4, Width, Height * 0.2, 28);
        foreach (var contact in engine.Contacts)
        {
            var dot = new Ellipse { Width = 36, Height = 36, Stroke = FingerColors[contact.Id % FingerColors.Length], StrokeThickness = 4 };
            SetLeft(dot, contact.X * Width - 18);
            SetTop(dot, contact.Y * Height - 18);
            Children.Add(dot);
        }
    }

    private void Strip(SliderRole role, double x, double y, double width, double height)
    {
        if (role != SliderRole.Off) Tile(role.ToString(), x, y, width, height, 16);
    }

    // Buttons and slider strips share one look: a rounded grey tile with its name.
    private void Tile(string text, double x, double y, double width, double height, double size)
    {
        var fill = new Rectangle { Width = width - 4, Height = height - 4, Fill = Zone, RadiusX = 8, RadiusY = 8 };
        SetLeft(fill, x + 2);
        SetTop(fill, y + 2);
        Children.Add(fill);
        Label(text, x, y, width, height, size);
    }

    private void Label(string text, double x, double y, double width, double height, double size)
    {
        var label = new Border
        {
            Width = width,
            Height = height,
            Child = new TextBlock
            {
                Text = text, FontSize = size, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
        SetLeft(label, x);
        SetTop(label, y);
        Children.Add(label);
    }
}

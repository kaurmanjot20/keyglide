using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using PadKey.Windows;

namespace PadKey.App;

/// <summary>Look of the settings and setup windows. Follows the Windows light or dark app mode,
/// read when PadKey starts.</summary>
public static class Theme
{
    private static readonly bool Dark = SystemTheme.IsDark;

    public static void Load(Application app)
    {
        var theme = (ResourceDictionary)Application.LoadComponent(new Uri("/PadKey;component/Theme.xaml", UriKind.Relative));
        void Colour(string name, string light, string dark) =>
            theme[name + "Brush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Dark ? dark : light));

        Colour("Page", "#F5F5F7", "#1E1E20");
        Colour("Sidebar", "#EBEBEF", "#28282B");
        Colour("Card", "#FFFFFF", "#2C2C2F");
        Colour("Control", "#FFFFFF", "#3A3A3E");
        Colour("Line", "#E0E0E5", "#43434A");
        Colour("Text", "#1D1D1F", "#F5F5F7");
        Colour("Secondary", "#6E6E73", "#A1A1A8");
        Colour("Hover", "#E0E0E5", "#38383C");
        Colour("Track", "#D1D1D6", "#55555B");
        Colour("Accent", "#0A6CFF", "#0A84FF");
        Colour("On", "#34C759", "#30D158");
        app.Resources = theme;
    }

    public static void Apply(Window window)
    {
        window.SetResourceReference(FrameworkElement.StyleProperty, "Window");
        window.Deactivated += (_, _) => Keyboard.ClearFocus();
        // Controls handle their own clicks, so what arrives here is a click on empty space.
        window.MouseDown += (_, _) =>
        {
            FocusManager.SetFocusedElement(window, window);
            Keyboard.Focus(window);
        };
        window.SourceInitialized += (_, _) => SystemTheme.SetTitleBar(new WindowInteropHelper(window).Handle, Dark);
    }

    public static TextBlock Text(string text, string? style = null)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        if (style is not null) block.SetResourceReference(FrameworkElement.StyleProperty, style);
        return block;
    }

    /// <summary>A rounded group of rows with hairlines between them.</summary>
    public static Border Card(params UIElement[] rows)
    {
        var stack = new StackPanel();
        foreach (var row in rows)
        {
            var line = new Border { Child = row, Padding = new Thickness(0, 10, 0, 10) };
            line.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
            if (stack.Children.Count > 0) line.BorderThickness = new Thickness(0, 1, 0, 0);
            stack.Children.Add(line);
        }
        var card = new Border { Child = stack };
        card.SetResourceReference(FrameworkElement.StyleProperty, "Card");
        return card;
    }

    /// <summary>Label (and optional explanation) on the left, control on the right.</summary>
    public static DockPanel Row(string label, UIElement control, string? detail = null)
    {
        var row = new DockPanel();
        DockPanel.SetDock(control, Dock.Right);
        row.Children.Add(control);
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0), Children = { Text(label) } };
        if (detail is not null) text.Children.Add(Text(detail, "Caption"));
        row.Children.Add(text);
        return row;
    }

    public static CheckBox Switch(string name, bool value, Action<bool> changed)
    {
        var box = new CheckBox { IsChecked = value };
        box.SetResourceReference(FrameworkElement.StyleProperty, "Switch");
        System.Windows.Automation.AutomationProperties.SetName(box, name);
        box.Checked += (_, _) => changed(true);
        box.Unchecked += (_, _) => changed(false);
        return box;
    }
}

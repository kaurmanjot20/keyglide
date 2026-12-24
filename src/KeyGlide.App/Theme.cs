using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace KeyGlide.App;

/// <summary>Look of the settings and setup windows: the Windows theme, which follows light or dark
/// mode and the accent colour.</summary>
public static class Theme
{
    public static void Load(Application app)
    {
#pragma warning disable WPF0001 // ThemeMode is marked experimental in .NET 10
        app.ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        app.Resources.MergedDictionaries.Add(
            (ResourceDictionary)Application.LoadComponent(new Uri("/KeyGlide;component/Theme.xaml", UriKind.Relative)));
    }

    public static void Apply(Window window)
    {
        window.SetResourceReference(FrameworkElement.StyleProperty, typeof(Window));
        window.UseLayoutRounding = true;
        window.Deactivated += (_, _) => Keyboard.ClearFocus();
        // Controls handle their own clicks, so what arrives here is a click on empty space.
        window.MouseDown += (_, _) =>
        {
            FocusManager.SetFocusedElement(window, window);
            Keyboard.Focus(window);
        };
    }

    /// <summary>A text box that shows its Tag as a hint while it is empty.</summary>
    public static Grid Hinted(TextBox box)
    {
        var hint = Text("", "Caption");
        hint.FontSize = 14;
        hint.TextWrapping = TextWrapping.NoWrap;
        hint.TextTrimming = TextTrimming.CharacterEllipsis;
        hint.VerticalAlignment = VerticalAlignment.Center;
        hint.Margin = new Thickness(12, 0, 36, 0);
        hint.IsHitTestVisible = false;
        hint.SetBinding(TextBlock.TextProperty, new Binding(nameof(box.Tag)) { Source = box });
        void Show() => hint.Visibility = box.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        box.TextChanged += (_, _) => Show();
        Show();
        return new Grid { Children = { box, hint } };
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
            var line = new Border { Child = row, Padding = new Thickness(0, 12, 0, 12) };
            line.SetResourceReference(Border.BorderBrushProperty, "DividerStrokeColorDefaultBrush");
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

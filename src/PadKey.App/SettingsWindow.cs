using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Buttons, general settings and the touchpad test. Closing it leaves PadKey in the tray.</summary>
public sealed class SettingsWindow : Window
{
    public SettingsWindow(Engine engine, SettingsStore store)
    {
        Title = "PadKey settings";
        Width = 640;
        Height = 760;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var editor = new ButtonEditor(store);
        var test = new TestView(engine, store);
        var problem = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0), Text = store.Problem };

        var general = new StackPanel
        {
            Margin = new Thickness(12),
            Children =
            {
                new KeyPicker(engine, store),
                Ui.Choice("Left slider", store.Config.Left, v => store.Update(store.Config with { Left = v })),
                Ui.Choice("Right slider", store.Config.Right, v => store.Update(store.Config with { Right = v })),
                Ui.Choice("Bottom slider", store.Config.Bottom, v => store.Update(store.Config with { Bottom = v })),
                Ui.Choice("Overlay", store.Config.Overlay, v => store.Update(store.Config with { Overlay = v })),
                Ui.Check("Always use the on-screen mouse pad", store.Config.MouseMode, v => store.Update(store.Config with { MouseMode = v })),
                Ui.Check("Pause during full-screen apps and presentations", store.Config.PauseInFullScreen, v => store.Update(store.Config with { PauseInFullScreen = v })),
                Ui.StartWithWindows(),
                new TextBlock { Text = "Apps running as administrator do not receive PadKey's keys, and the hold key does not work while they are in front.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 16, 0, 0) },
                problem,
            },
        };

        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "Buttons", Content = new ScrollViewer { Content = editor, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        tabs.Items.Add(new TabItem { Header = "General", Content = general });
        tabs.Items.Add(new TabItem { Header = "Touchpad test", Content = test });
        Content = tabs;

        void OnChanged() => problem.Text = store.Problem;
        store.Changed += OnChanged;
        engine.AppChanged += editor.Show;
        test.IsVisibleChanged += (_, _) => { test.Detach(); if (test.IsVisible) test.Attach(); };
        Closed += (_, _) =>
        {
            store.Changed -= OnChanged;
            engine.AppChanged -= editor.Show;
            test.Detach();
        };
        if (engine.App.Length > 0) editor.Show(engine.App);
    }
}

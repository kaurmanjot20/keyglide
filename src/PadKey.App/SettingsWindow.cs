using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Sidebar with the master switch, and one page at a time. Closing it leaves PadKey running.</summary>
public sealed class SettingsWindow : Window
{
    private readonly ContentControl _page = new() { Margin = new Thickness(28, 24, 28, 24), Focusable = false };
    private readonly StackPanel _nav = new() { Margin = new Thickness(0, 16, 0, 0) };

    public SettingsWindow(Engine engine, SettingsStore store)
    {
        Title = "PadKey";
        Width = 820;
        Height = 640;
        MinWidth = 720;
        MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Theme.Apply(this);

        var status = Theme.Text("", "Caption");
        var master = Theme.Switch("PadKey", store.Config.Enabled, on => store.Update(store.Config with { Enabled = on }));
        var head = Theme.Row("PadKey", master);
        ((StackPanel)head.Children[1]).Children.Add(status);

        var editor = new ButtonEditor(store, engine);
        var test = new TestView(engine, store);
        var shapes = new ShapesPage(store, engine);
        var problem = Theme.Text(store.Problem, "Caption");

        var controls = Page("Controls",
            Theme.Card(
                Theme.Row("Hold key", new KeyPicker(engine, store)),
                Theme.Row("Pad on screen", Ui.Choice(store.Config.Overlay, v => store.Update(store.Config with { Overlay = v })))),
            Theme.Card(
                Theme.Row("Left edge", Ui.Choice(store.Config.Left, v => store.Update(store.Config with { Left = v }), SliderRole.Media)),
                Theme.Row("Right edge", Ui.Choice(store.Config.Right, v => store.Update(store.Config with { Right = v }), SliderRole.Media)),
                Theme.Row("Bottom edge", Ui.Choice(store.Config.Bottom, v => store.Update(store.Config with { Bottom = v })),
                    "Media: previous, play or pause and next, wherever the top buttons lack them.")));
        var general = Page("General",
            Theme.Card(
                Theme.Row("Start with Windows (startup app)", Ui.StartWithWindows()),
                Theme.Row("Pause in full screen", Theme.Switch("Pause in full screen", store.Config.PauseInFullScreen,
                    v => store.Update(store.Config with { PauseInFullScreen = v })), "Games, videos and presentations."),
                Theme.Row("Mouse mode", Theme.Switch("Mouse mode", store.Config.MouseMode,
                    v => store.Update(store.Config with { MouseMode = v })), "Use the pad on screen with a mouse, even with a precision touchpad.")),
            Theme.Text("PadKey does not work while an app running as administrator is in front.", "Caption"),
            problem);

        AddPage("Apps", editor, selected: true);
        AddPage("Shapes", shapes);
        AddPage("Controls", controls);
        AddPage("General", general);
        AddPage("Try it", test, scrolls: false);

        var sidebar = new Border
        {
            Width = 200,
            Padding = new Thickness(12, 18, 12, 12),
            Child = new StackPanel { Children = { head, _nav } },
        };
        sidebar.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
        DockPanel.SetDock(sidebar, Dock.Left);
        Content = new DockPanel { Children = { sidebar, _page } };

        void OnChanged()
        {
            problem.Text = store.Problem;
            master.IsChecked = store.Config.Enabled; // the tray menu can change it too
            status.Text = store.Config.Enabled ? "On" : "Off";
        }
        OnChanged();
        store.Changed += OnChanged;
        engine.AppChanged += editor.Show;
        test.IsVisibleChanged += (_, _) => { test.Detach(); if (test.IsVisible) test.Attach(); };
        Closed += (_, _) =>
        {
            store.Changed -= OnChanged;
            engine.AppChanged -= editor.Show;
            test.Detach();
            shapes.Stop();
        };
        if (engine.App.Length > 0) editor.Show(engine.App);
    }

    /// <summary>Selects a sidebar page by its position.</summary>
    public void SelectPage(int index) => ((RadioButton)_nav.Children[index]).IsChecked = true;

    private static StackPanel Page(string title, params UIElement[] content)
    {
        var page = new StackPanel { Children = { Theme.Text(title, "Title") } };
        foreach (var element in content) page.Children.Add(element);
        return page;
    }

    private void AddPage(string name, FrameworkElement content, bool selected = false, bool scrolls = true)
    {
        var page = scrolls
            ? new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }
            : (FrameworkElement)content;
        var item = new RadioButton { Content = name, GroupName = "pages" };
        item.SetResourceReference(StyleProperty, "SidebarItem");
        item.Checked += (_, _) => _page.Content = page;
        _nav.Children.Add(item);
        item.IsChecked = selected;
    }
}

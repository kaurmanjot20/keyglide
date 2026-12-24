using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KeyGlide.Windows;

namespace KeyGlide.App;

/// <summary>A searchable list of the installed apps.</summary>
public sealed class AppPicker : Window
{
    private readonly TextBox _search = new() { Tag = "Search apps", VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ListBox _list = new() { Background = null, BorderThickness = new Thickness(0), DisplayMemberPath = "Name" };
    private readonly List<App> _apps;

    private sealed record App(string Name, string Argument);

    public AppPicker()
    {
        Title = "Select app";
        (Width, Height) = (420, 520);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Theme.Apply(this);
        _apps = [.. InstalledApps.List().Select(a => new App(a.Name, a.Argument))];

        var open = new Button { Content = "Select", IsDefault = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        open.Click += (_, _) => Choose();
        _list.MouseDoubleClick += (_, _) => Choose();
        _search.TextChanged += (_, _) => Filter();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
        Loaded += (_, _) => _search.Focus();

        var panel = new DockPanel { Margin = new Thickness(16) };
        var search = Theme.Hinted(_search);
        search.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(search, Dock.Top);
        DockPanel.SetDock(open, Dock.Bottom);
        panel.Children.Add(search);
        panel.Children.Add(open);
        panel.Children.Add(_list);
        Content = panel;
        Filter();
    }

    /// <summary>Returns the app the user chose, or null.</summary>
    public static (string Name, string Argument)? Select(Window? owner)
    {
        var picker = new AppPicker { Owner = owner };
        return picker.ShowDialog() == true && picker._list.SelectedItem is App app ? (app.Name, app.Argument) : null;
    }

    private void Filter()
    {
        _list.ItemsSource = _apps.Where(a => a.Name.Contains(_search.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        _list.SelectedIndex = 0; // so that Enter takes the first match
    }

    private void Choose()
    {
        if (_list.SelectedItem is not null) DialogResult = true;
    }
}

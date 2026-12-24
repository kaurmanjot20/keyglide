using System.Windows;
using System.Windows.Controls;
using KeyGlide.Core;

namespace KeyGlide.App;

/// <summary>The Apps page: a switch per app group and three buttons, each with its own switch,
/// under a live preview of the pad.</summary>
public sealed class ButtonEditor : StackPanel
{
    private readonly SettingsStore _store;
    private readonly Engine _engine;
    private readonly ComboBox _layout = new() { Width = 240, DisplayMemberPath = nameof(Layout.Name), SelectedValuePath = nameof(Layout.Id) };
    private readonly StackPanel _detail = new();
    private readonly Button _add = new() { HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 8, 0) };
    private readonly PadPreview _preview = new();
    private string? _newApp;

    private Config Config => _store.Config;
    private Layout Selected => Config.Layouts.FirstOrDefault(l => l.Id == (string?)_layout.SelectedValue) ?? Config.LayoutFor(null);

    public ButtonEditor(SettingsStore store, Engine engine)
    {
        (_store, _engine) = (store, engine);

        var restore = new Button { Content = "Restore defaults" };
        restore.Click += (_, _) =>
        {
            if (MessageBox.Show("Reset all buttons and remove the apps you added?", "KeyGlide",
                    MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
            _store.Update(Config with { Layouts = Config.Default.Layouts });
            ShowLayouts(Config.LayoutFor(null).Id);
        };
        _add.Click += (_, _) =>
        {
            _store.Update(Config.AddApp(_newApp!));
            ShowLayouts(Config.LayoutFor(_newApp).Id);
            _add.Visibility = Visibility.Collapsed;
        };

        Children.Add(Theme.Text("Apps", "Title"));
        Children.Add(Theme.Card(Theme.Row("Buttons for", _layout, "KeyGlide picks these by the app in front.")));
        Children.Add(_preview);
        Children.Add(_detail);
        Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { _add, restore } });

        _layout.SelectionChanged += (_, _) => { if (_layout.SelectedValue is not null) ShowSelected(); };
        ShowLayouts(Config.LayoutFor(null).Id);
    }

    /// <summary>Selects the app's buttons, and offers it its own if it has none.</summary>
    public void Show(string app)
    {
        _layout.SelectedValue = Config.LayoutFor(app).Id;
        _newApp = app;
        _add.Content = $"Give {app} its own buttons";
        _add.Visibility = app.Length > 0 && Config.LayoutFor(app) == Config.LayoutFor(null) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowLayouts(string selected)
    {
        _layout.ItemsSource = Config.Layouts;
        _layout.SelectedValue = selected;
    }

    private void Save(Layout layout)
    {
        _store.Update(Config.With(layout));
        _preview.Draw(_engine, Config, layout);
    }

    private void ShowSelected()
    {
        var layout = Selected;
        _detail.Children.Clear();

        var apps = layout.Apps.Count > 0 ? string.Join(", ", layout.Apps) : "Music players, the desktop and any app not in this list";
        _detail.Children.Add(Theme.Card(Theme.Row("KeyGlide in these apps",
            Theme.Switch("KeyGlide in these apps", layout.Enabled, on => Save(Selected with { Enabled = on })), apps)));

        _detail.Children.Add(Theme.Card([.. Enumerable.Range(0, Layout.ButtonCount).Select(ButtonRowFor)]));

        if (layout.IsCustom)
        {
            var remove = new Button { Content = "Remove this app", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
            remove.Click += (_, _) =>
            {
                _store.Update(Config.Remove(layout.Id));
                ShowLayouts(Config.LayoutFor(null).Id);
            };
            _detail.Children.Add(remove);
        }
        _preview.Draw(_engine, Config, layout);
    }

    private UIElement ButtonRowFor(int index)
    {
        var button = Selected.Buttons[index];

        void Change(Func<PadButton, PadButton> edit)
        {
            var buttons = Selected.Buttons.ToArray();
            buttons[index] = edit(buttons[index]);
            Save(Selected with { Buttons = buttons });
        }
        var picker = new ActionPicker(_engine, button, value => Change(b => value with { Hidden = b.Hidden }));
        picker.Choice.Margin = new Thickness(0, 0, 12, 0);

        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { picker.Choice, Theme.Switch($"Button {index + 1}", !button.Hidden, on => Change(b => b with { Hidden = !on })) },
        };
        return new StackPanel { Children = { Theme.Row($"Button {index + 1}", controls), picker.Argument } };
    }
}

/// <summary>Small picture of the pad for the layout being edited.</summary>
public sealed class PadPreview : Viewbox
{
    private readonly PadView _pad = new();

    public PadPreview()
    {
        Child = _pad;
        MaxHeight = 230;
        Margin = new Thickness(0, 0, 0, 18);
    }

    public void Draw(Engine engine, Config config, Layout layout) => _pad.Draw(engine, config, minimal: false, layout);
}

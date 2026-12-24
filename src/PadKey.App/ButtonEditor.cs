using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Edits the three buttons of each app group. Every change is saved.</summary>
public sealed class ButtonEditor : StackPanel
{
    private readonly ComboBox _layout = new() { DisplayMemberPath = nameof(Layout.Name), SelectedValuePath = nameof(Layout.Id) };
    private readonly (ComboBox Action, TextBox Argument)[] _rows = new (ComboBox, TextBox)[Layout.ButtonCount];
    private readonly Button _add = new() { Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
    private readonly SettingsStore _store;
    private string? _newApp;
    private bool _loading;

    private Config Config => _store.Config;
    private Layout Selected => Config.Layouts.First(l => l.Id == (string)_layout.SelectedValue);

    public ButtonEditor(SettingsStore store)
    {
        _store = store;
        Margin = new Thickness(12);

        Children.Add(new TextBlock { Text = "Edit buttons for" });
        Children.Add(_layout);
        for (var i = 0; i < _rows.Length; i++)
        {
            var action = new ComboBox();
            foreach (var value in Enum.GetValues<ActionKind>()) action.Items.Add(value);
            var argument = new TextBox();
            _rows[i] = (action, argument);
            Children.Add(new TextBlock { Text = $"Button {i + 1}", Margin = new Thickness(0, 8, 0, 0) });
            Children.Add(action);
            Children.Add(argument);

            var index = i;
            action.SelectionChanged += (_, _) => Edit(index, new PadButton((ActionKind)action.SelectedItem));
            argument.TextChanged += (_, _) => Edit(index, new PadButton((ActionKind)action.SelectedItem, argument.Text));
        }
        Children.Add(_add);
        var restore = new Button { Content = "Restore default buttons", Margin = new Thickness(0, 16, 0, 0) };
        restore.Click += (_, _) =>
        {
            _store.Update(Config with { Layouts = Config.Default.Layouts });
            ShowLayouts(Config.LayoutFor(null).Id);
        };
        Children.Add(restore);

        _layout.SelectionChanged += (_, _) => { if (_layout.SelectedValue is not null) ShowSelected(); };
        _add.Click += (_, _) =>
        {
            _store.Update(Config.AddApp(_newApp!));
            ShowLayouts(Config.LayoutFor(_newApp).Id);
            _add.Visibility = Visibility.Collapsed;
        };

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

    private void ShowSelected()
    {
        _loading = true;
        for (var i = 0; i < _rows.Length; i++)
        {
            var button = Selected.Buttons[i];
            _rows[i].Action.SelectedItem = button.Action;
            _rows[i].Argument.Text = button.Argument;
            ShowArgument(i, button.Action);
        }
        _loading = false;
    }

    private void ShowArgument(int index, ActionKind action) =>
        _rows[index].Argument.Visibility = action is ActionKind.Open or ActionKind.Shortcut or ActionKind.TypeText
            ? Visibility.Visible : Visibility.Collapsed;

    private void Edit(int index, PadButton button)
    {
        if (_loading) return;
        var buttons = Selected.Buttons.ToArray();
        // Changing the action starts with an empty argument.
        if (buttons[index].Action != button.Action) button = button with { Argument = "" };
        buttons[index] = button;
        _store.Update(Config.With(Selected with { Buttons = buttons }));

        _loading = true;
        _rows[index].Argument.Text = button.Argument;
        _loading = false;
        ShowArgument(index, button.Action);
    }
}

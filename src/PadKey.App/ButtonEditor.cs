using System.IO;
using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>Edits the three buttons of each app's layout and saves every change.</summary>
public sealed class ButtonEditor : StackPanel
{
    private static readonly string ConfigFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PadKey", "config.json");

    private readonly ComboBox _layout = new() { DisplayMemberPath = nameof(Layout.Name), SelectedValuePath = nameof(Layout.Id) };
    private readonly ComboBox _bottom = new();
    private readonly (ComboBox Action, TextBox Argument)[] _rows = new (ComboBox, TextBox)[Layout.ButtonCount];
    private readonly Button _add = new() { Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
    private readonly TextBlock _problem = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private string? _newApp;
    private bool _loading;

    public Config Config { get; private set; }
    public Layout Selected => Config.Layouts.First(l => l.Id == (string)_layout.SelectedValue);
    public event Action? Changed;

    public ButtonEditor()
    {
        Width = 290;
        Margin = new Thickness(16, 0, 0, 0);
        Config = Load();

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
        Children.Add(new TextBlock { Text = "Bottom slider (all apps)", Margin = new Thickness(0, 12, 0, 0) });
        foreach (var value in Enum.GetValues<BottomSlider>()) _bottom.Items.Add(value);
        Children.Add(_bottom);
        Children.Add(_problem);

        _layout.SelectionChanged += (_, _) => { if (_layout.SelectedValue is not null) { ShowSelected(); Changed?.Invoke(); } };
        _bottom.SelectionChanged += (_, _) =>
        {
            if (_loading) return;
            Config = Config with { Bottom = (BottomSlider)_bottom.SelectedItem };
            Save();
            Changed?.Invoke();
        };
        _add.Click += (_, _) =>
        {
            Config = Config.AddApp(_newApp!);
            Save();
            ShowLayouts(Config.LayoutFor(_newApp).Id);
            _add.Visibility = Visibility.Collapsed;
        };

        _loading = true;
        _bottom.SelectedItem = Config.Bottom;
        _loading = false;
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
        Config = Config.With(Selected with { Buttons = buttons });

        _loading = true;
        _rows[index].Argument.Text = button.Argument;
        _loading = false;
        ShowArgument(index, button.Action);
        Save();
        Changed?.Invoke();
    }

    private Config Load()
    {
        try
        {
            return File.Exists(ConfigFile) ? Config.Parse(File.ReadAllText(ConfigFile)) : Config.Default;
        }
        catch (InvalidDataException e)
        {
            // Keep the unreadable file so that nothing the user set up is lost.
            File.Copy(ConfigFile, ConfigFile + ".bad", overwrite: true);
            _problem.Text = $"{e.Message} Using the defaults; the old file is kept as config.json.bad.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _problem.Text = $"Could not read settings: {e.Message}";
        }
        return Config.Default;
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigFile)!);
            File.WriteAllText(ConfigFile + ".tmp", Config.ToJson());
            File.Move(ConfigFile + ".tmp", ConfigFile, overwrite: true);
            _problem.Text = "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _problem.Text = $"Could not save settings: {e.Message}";
        }
    }
}

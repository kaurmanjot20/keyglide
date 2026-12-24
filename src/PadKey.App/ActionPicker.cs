using System.Windows;
using System.Windows.Controls;
using PadKey.Core;

namespace PadKey.App;

/// <summary>A choice of action and, for those that need it, a box for the app, shortcut or text.</summary>
public sealed class ActionPicker
{
    public ComboBox Choice { get; }
    public TextBox Argument { get; }

    public ActionPicker(PadButton initial, Action<PadButton> changed)
    {
        var value = initial;
        Choice = new ComboBox
        {
            Width = 180,
            ItemsSource = Enum.GetValues<ActionKind>().ToDictionary(k => k, PadButton.NameOf),
            SelectedValuePath = "Key", DisplayMemberPath = "Value", SelectedValue = initial.Action,
        };
        Argument = new TextBox { Text = initial.Argument, Margin = new Thickness(0, 8, 0, 0) };
        ShowArgument(initial.Action);

        Choice.SelectionChanged += (_, _) =>
        {
            var kind = (ActionKind)Choice.SelectedValue;
            value = new PadButton(kind) { Hidden = value.Hidden };
            changed(value);
            Argument.Text = "";
            ShowArgument(kind);
        };
        // A typed argument replaces any built-in label, which would no longer describe it.
        Argument.TextChanged += (_, _) =>
        {
            if (Argument.Text == value.Argument) return;
            value = value with { Argument = Argument.Text, Label = "" };
            changed(value);
        };
    }

    private void ShowArgument(ActionKind kind)
    {
        Argument.Visibility = kind is ActionKind.Open or ActionKind.Shortcut or ActionKind.TypeText ? Visibility.Visible : Visibility.Collapsed;
        Argument.ToolTip = kind switch
        {
            ActionKind.Open => "App, file or web address",
            ActionKind.Shortcut => "For example Ctrl+Shift+Esc",
            _ => "Text to type",
        };
    }
}

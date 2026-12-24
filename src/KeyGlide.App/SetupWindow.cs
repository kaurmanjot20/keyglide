using System.Windows;
using System.Windows.Controls;
using KeyGlide.Core;

namespace KeyGlide.App;

/// <summary>First run: pick the hold key, try it, choose the basics.</summary>
public sealed class SetupWindow : Window
{
    private readonly Engine _engine;
    private readonly TextBlock _test = new() { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private bool _opened;

    public SetupWindow(Engine engine, SettingsStore store)
    {
        _engine = engine;
        Title = "Set up KeyGlide";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Theme.Apply(this);
        var finish = new Button { Content = "Finish", Padding = new Thickness(24, 6, 24, 6), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        finish.SetResourceReference(StyleProperty, "AccentButtonStyle");
        finish.Click += (_, _) =>
        {
            store.Update(store.Config with { SetupDone = true });
            Close();
        };

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                Theme.Text("Set up KeyGlide", "Title"),
                Theme.Card(
                    Theme.Row("Hold key", new KeyPicker(engine, store), "Hold it to turn the touchpad into the pad."),
                    Theme.Row("Try it: hold the key", _test)),
                Theme.Card(
                    Theme.Row("Start with Windows (startup app)", Ui.StartWithWindows()),
                    Theme.Row("Pad on screen", Ui.Choice(store.Config.Overlay, value => store.Update(store.Config with { Overlay = value })))),
                Theme.Text("KeyGlide keeps running near the clock.", "Caption"),
                finish,
            },
        };

        _engine.Updated += ShowTest;
        Closed += (_, _) => _engine.Updated -= ShowTest;
        ShowTest();
    }

    private void ShowTest()
    {
        _opened |= _engine.State == HoldState.Open;
        _test.Text = _engine.State == HoldState.Open ? "Pad is open" : _opened ? "It works" : "Waiting for the key...";
        _test.SetResourceReference(TextBlock.ForegroundProperty, _opened ? "SystemFillColorSuccessBrush" : "TextFillColorSecondaryBrush");
    }
}

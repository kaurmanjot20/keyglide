using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PadKey.Core;

namespace PadKey.App;

/// <summary>First run: pick the hold key, try it, choose the basics.</summary>
public sealed class SetupWindow : Window
{
    private readonly Engine _engine;
    private readonly TextBlock _test = new() { FontSize = 16, Margin = new Thickness(0, 4, 0, 0) };
    private bool _opened;

    public SetupWindow(Engine engine, SettingsStore store)
    {
        _engine = engine;
        Title = "Set up PadKey";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var finish = new Button { Content = "Finish", Padding = new Thickness(24, 6, 24, 6), Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        finish.Click += (_, _) =>
        {
            store.Update(store.Config with { SetupDone = true });
            Close();
        };

        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                Heading("1. Choose the key you hold"),
                new KeyPicker(engine, store),
                Heading("2. Try it"),
                new TextBlock { Text = "Hold the key for a moment. The pad should appear.", TextWrapping = TextWrapping.Wrap },
                _test,
                Heading("3. Options"),
                Ui.StartWithWindows(),
                Ui.Choice("Overlay", store.Config.Overlay, value => store.Update(store.Config with { Overlay = value })),
                new TextBlock { Text = "PadKey keeps running in the tray, near the clock.", Margin = new Thickness(0, 14, 0, 0), TextWrapping = TextWrapping.Wrap },
                finish,
            },
        };

        _engine.Updated += ShowTest;
        Closed += (_, _) => _engine.Updated -= ShowTest;
        ShowTest();
    }

    private static TextBlock Heading(string text) => new() { Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 14, 0, 6) };

    private void ShowTest()
    {
        _opened |= _engine.State == HoldState.Open;
        _test.Text = _engine.State == HoldState.Open ? "Pad is open" : _opened ? "It works" : "Waiting for the key...";
        _test.Foreground = _opened ? Brushes.Green : Brushes.Gray;
    }
}

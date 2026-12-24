using System.Windows;
using Forms = System.Windows.Forms;

namespace KeyGlide.App;

/// <summary>Tray icon, and the settings and setup windows.</summary>
public sealed class Shell : IDisposable
{
    private readonly Engine _engine;
    private readonly SettingsStore _store;
    private readonly Forms.NotifyIcon _tray;
    private SettingsWindow? _settings;
    private SetupWindow? _setup;
    private bool _toldNoTouchpad;

    public Shell(Engine engine, SettingsStore store)
    {
        (_engine, _store) = (engine, store);

        var on = new Forms.ToolStripMenuItem("KeyGlide on") { Checked = store.Config.Enabled };
        on.Click += (_, _) => store.Update(store.Config with { Enabled = !store.Config.Enabled });
        store.Changed += () => on.Checked = store.Config.Enabled;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Settings", null, (_, _) => ShowSettings());
        menu.Items.Add("Run setup again", null, (_, _) => ShowSetup());
        menu.Items.Insert(0, on);
        menu.Items.Add("Exit", null, (_, _) => Application.Current.Shutdown());

        _tray = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "KeyGlide",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowSettings();
        _engine.TouchpadChanged += () =>
        {
            if (_engine.HasTouchpad || _toldNoTouchpad) return;
            _toldNoTouchpad = true;
            _tray.ShowBalloonTip(8000, "KeyGlide is in mouse mode",
                "No Windows Precision Touchpad was found. Hold the key and use the pad with your mouse.", Forms.ToolTipIcon.Info);
        };
    }

    public void ShowSettings()
    {
        if (_settings is null)
        {
            _settings = new SettingsWindow(_engine, _store);
            _settings.Closed += (_, _) => _settings = null;
        }
        Bring(_settings);
    }

    public void ShowSetup()
    {
        if (_setup is null)
        {
            _setup = new SetupWindow(_engine, _store);
            _setup.Closed += (_, _) => _setup = null;
        }
        Bring(_setup);
    }

    private static void Bring(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    public void Dispose()
    {
        _tray.Visible = false;
        _tray.Dispose();
    }
}

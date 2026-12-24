using KeyGlide.Windows;
using System.Windows;

namespace KeyGlide.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // A second start asks the running copy to show its settings.
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "KeyGlideShowSettings");
        using var single = new Mutex(true, "KeyGlideSingleInstance", out var first);
        if (!first)
        {
            show.Set();
            return;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (_, _) =>
        {
            Theme.Load(app);
            OldName.CopySettings(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            OldName.MoveStartup();
            var store = new SettingsStore();
            var engine = new Engine(store);
            var shell = new Shell(engine, store);
            var waiting = ThreadPool.RegisterWaitForSingleObject(show,
                (_, _) => app.Dispatcher.BeginInvoke(shell.ShowSettings), null, Timeout.Infinite, false);
            app.Exit += (_, _) =>
            {
                waiting.Unregister(null);
                shell.Dispose();
                engine.Dispose();
            };

            engine.Start();
            if (!store.Config.SetupDone)
            {
                Autostart.Enabled = true; // on by default for a new user; setup and settings can turn it off
                shell.ShowSetup();
            }
            else if (!args.Contains("--tray")) shell.ShowSettings();
        };
        app.Run();
    }
}

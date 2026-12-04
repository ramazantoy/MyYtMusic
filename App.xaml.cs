using System.Windows;
using MyYtMusic.Services;

namespace MyYtMusic;

public partial class App : Application
{
    Mutex? _mutex;
    EventWaitHandle? _showEvent;
    MainWindow? _main;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppPaths.Init(e.Args);
        var mutexName = AppPaths.InstanceKey + ".SingleInstance.Mutex";
        var showEventName = AppPaths.InstanceKey + ".SingleInstance.Show";

        _mutex = new Mutex(true, mutexName, out bool first);
        if (!first)
        {
            // Zaten açık: var olan pencereyi öne getir ve çık
            try { EventWaitHandle.OpenExisting(showEventName).Set(); } catch { }
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, showEventName);
        var listener = new Thread(() =>
        {
            while (_showEvent.WaitOne())
                Dispatcher.BeginInvoke(() => _main?.ShowFromTray());
        }) { IsBackground = true };
        listener.Start();

        var settings = AppSettings.Load();
        _main = new MainWindow(settings);
        if (!e.Args.Contains("--hidden")) _main.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.Dispose();
        base.OnExit(e);
    }
}

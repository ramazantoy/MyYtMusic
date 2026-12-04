using System.Windows;
using MyYtMusic.Services;

namespace MyYtMusic;

public partial class App : Application
{
    const string MutexName = "MyYtMusic.SingleInstance.Mutex";
    const string ShowEventName = "MyYtMusic.SingleInstance.Show";

    Mutex? _mutex;
    EventWaitHandle? _showEvent;
    MainWindow? _main;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out bool first);
        if (!first)
        {
            // Zaten açık: var olan pencereyi öne getir ve çık
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch { }
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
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

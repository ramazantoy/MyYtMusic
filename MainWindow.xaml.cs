using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using MyYtMusic.Services;

namespace MyYtMusic;

public partial class MainWindow : Window
{
    const string HomeUrl = "https://music.youtube.com/";

    // Uygulama içinde açılmasına izin verilen alan adları; diğer bağlantılar varsayılan tarayıcıda açılır
    static readonly string[] AllowedHosts =
    [
        "music.youtube.com", "youtube.com", "www.youtube.com", "m.youtube.com",
        "accounts.youtube.com", "consent.youtube.com", "google.com", "google.com.tr",
    ];
    static readonly string[] AllowedSuffixes = [".google.com", ".google.com.tr", ".youtube.com", ".gstatic.com"];

    // Medya tuşları: Oynat/Duraklat, Sonraki, Önceki
    static readonly (int Id, uint Vk, string Cmd)[] MediaKeyMap =
    [
        (1, 0xB3, "playpause"),
        (2, 0xB0, "next"),
        (3, 0xB1, "previous"),
    ];

    readonly AppSettings _settings;
    readonly DiscordPresence _discord = new();
    readonly TrayIcon _tray = new();
    NowPlaying _current = new();
    SettingsWindow? _settingsWindow;
    IntPtr _hwnd;
    bool _mediaKeysRegistered;
    bool _quitting;
    bool _firstLoadDone;

    public MainWindow(AppSettings settings)
    {
        _settings = settings;
        InitializeComponent();
        ApplySavedBounds(settings);

        Web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(3, 3, 3);

        _tray.ShowRequested += ShowFromTray;
        _tray.CommandRequested += cmd => _ = SendCommand(cmd);
        _tray.SettingsRequested += OpenSettings;
        _tray.QuitRequested += Quit;

        SourceInitialized += OnSourceInitialized;
        Loaded += async (_, _) => await InitWebAsync();
        PreviewKeyDown += OnPreviewKeyDown;

        _discord.Configure(settings.DiscordEnabled, settings.DiscordClientId, settings.DiscordShowPaused);
        LoadSplashIcon();
    }

    // ---------- Pencere ----------

    void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        Native.DarkTitleBar(_hwnd);
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
        ApplyMediaKeys();
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            foreach (var k in MediaKeyMap)
                if (k.Id == id) { _ = SendCommand(k.Cmd); handled = true; }
        }
        return IntPtr.Zero;
    }

    void ApplyMediaKeys()
    {
        if (_hwnd == IntPtr.Zero) return;
        if (_mediaKeysRegistered)
        {
            foreach (var k in MediaKeyMap) Native.UnregisterHotKey(_hwnd, k.Id);
            _mediaKeysRegistered = false;
        }
        if (_settings.MediaKeys)
        {
            foreach (var k in MediaKeyMap) Native.RegisterHotKey(_hwnd, k.Id, Native.MOD_NOREPEAT, k.Vk);
            _mediaKeysRegistered = true;
        }
    }

    void ApplySavedBounds(AppSettings s)
    {
        Width = Math.Max(MinWidth, s.WindowWidth);
        Height = Math.Max(MinHeight, s.WindowHeight);
        if (s.WindowLeft is double l && s.WindowTop is double t &&
            l + 100 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth &&
            t + 50 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight &&
            l + Width > SystemParameters.VirtualScreenLeft + 100 && t >= SystemParameters.VirtualScreenTop - 10)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = l;
            Top = t;
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        if (s.WindowMaximized) WindowState = WindowState.Maximized;
    }

    void SaveBounds()
    {
        if (!IsLoaded) return;
        var b = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        if (b.IsEmpty) return;
        _settings.WindowLeft = b.Left;
        _settings.WindowTop = b.Top;
        _settings.WindowWidth = b.Width;
        _settings.WindowHeight = b.Height;
        _settings.WindowMaximized = WindowState == WindowState.Maximized;
        _settings.Save();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveBounds();
        if (!_quitting && _settings.CloseToTray)
        {
            e.Cancel = true;
            Hide();
            if (!_settings.TrayHintShown)
            {
                _tray.Balloon("YouTube Music arka planda çalışıyor",
                    "Müzik çalmaya devam ediyor. Kapatmak için simgeye sağ tıklayıp Çıkış'ı seç.");
                _settings.TrayHintShown = true;
                _settings.Save();
            }
            return;
        }
        if (!_quitting)
        {
            _quitting = true;
            Cleanup();
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Application.Current.Shutdown();
    }

    public void ShowFromTray()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        if (_hwnd != IntPtr.Zero) Native.SetForegroundWindow(_hwnd);
    }

    void Quit()
    {
        if (_quitting) return;
        _quitting = true;
        Cleanup();
        Close();
    }

    void Cleanup()
    {
        SaveBounds();
        _settingsWindow?.Close();
        _discord.Dispose();
        _tray.Dispose();
    }

    void LoadSplashIcon()
    {
        // .ico'nun en büyük karesini kullan (yoksa WPF 16 piksellik kareyi büyütür)
        try
        {
            var dec = BitmapDecoder.Create(new Uri("pack://application:,,,/Assets/app.ico"),
                BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var big = dec.Frames.OrderByDescending(f => f.PixelWidth).First();
            if (Splash.Children[0] is System.Windows.Controls.Image img) img.Source = big;
            Icon = big;
        }
        catch { }
    }

    // ---------- WebView2 ----------

    async Task InitWebAsync()
    {
        try
        {
            var dataDir = AppPaths.WebDataDir;
            var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
            var env = await CoreWebView2Environment.CreateAsync(null, dataDir, options);
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            SplashText.Text = "WebView2 başlatılamadı. Microsoft Edge WebView2 Runtime kurulu olmalı.\n\n" + ex.Message;
            return;
        }

        var core = Web.CoreWebView2;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
#endif

        await core.AddScriptToExecuteOnDocumentCreatedAsync(LoadResource("bridge.js"));

        core.WebMessageReceived += OnWebMessage;
        core.NavigationStarting += (_, e) =>
        {
            if (!IsAllowed(e.Uri))
            {
                e.Cancel = true;
                OpenExternal(e.Uri);
            }
        };
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (IsAllowed(e.Uri)) core.Navigate(e.Uri);
            else OpenExternal(e.Uri);
        };
        core.NavigationCompleted += (_, _) =>
        {
            if (_firstLoadDone) return;
            _firstLoadDone = true;
            Web.Visibility = Visibility.Visible;
            Splash.Visibility = Visibility.Collapsed;
        };
        core.ProcessFailed += (_, e) =>
        {
            if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.BrowserProcessExited) return;
            Dispatcher.BeginInvoke(() => { try { core.Reload(); } catch { } });
        };
        core.ContextMenuRequested += (_, e) =>
        {
            var item = core.Environment.CreateContextMenuItem("Uygulama ayarları", null, CoreWebView2ContextMenuItemKind.Command);
            item.CustomItemSelected += (_, _) => Dispatcher.BeginInvoke(OpenSettings);
            e.MenuItems.Insert(0, item);
            e.MenuItems.Insert(1, core.Environment.CreateContextMenuItem("", null, CoreWebView2ContextMenuItemKind.Separator));
        };

        core.Navigate(HomeUrl);
    }

    void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        NowPlaying? np;
        try { np = JsonSerializer.Deserialize<NowPlaying>(e.WebMessageAsJson); }
        catch { return; }
        if (np?.Type == "openSettings")
        {
            OpenSettings();
            return;
        }
        if (np is not { Type: "state" }) return;

        _current = np;
        Title = np.HasTrack ? $"{(np.Paused ? "⏸ " : "")}{np.Display} · YouTube Music" : "YouTube Music";
        _tray.Update(np);
        _discord.Update(np);
    }

    async Task SendCommand(string cmd)
    {
        if (Web.CoreWebView2 == null) return;
        try { await Web.CoreWebView2.ExecuteScriptAsync($"window.__myytmCmd && window.__myytmCmd('{cmd}')"); }
        catch { }
    }

    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (ctrl && e.Key == Key.OemComma) { OpenSettings(); e.Handled = true; }
        else if (e.Key == Key.F5 && Web.CoreWebView2 != null) { Web.CoreWebView2.Reload(); e.Handled = true; }
        else if (e.Key == Key.F11)
        {
            WindowStyle = WindowStyle == WindowStyle.None ? WindowStyle.SingleBorderWindow : WindowStyle.None;
            WindowState = WindowStyle == WindowStyle.None ? WindowState.Maximized : WindowState.Normal;
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && WindowStyle == WindowStyle.None)
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Normal;
        }
        else if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) && e.SystemKey == Key.Left && Web.CanGoBack)
        {
            Web.GoBack(); e.Handled = true;
        }
    }

    static bool IsAllowed(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u)) return false;
        if (u.Scheme is "about" or "data" or "blob") return true;
        if (u.Scheme != "https") return false;
        var h = u.Host.ToLowerInvariant();
        return AllowedHosts.Contains(h) || AllowedSuffixes.Any(h.EndsWith);
    }

    static void OpenExternal(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http")) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); } catch { }
    }

    static string LoadResource(string name)
    {
        using var s = typeof(MainWindow).Assembly.GetManifestResourceStream(name)
                      ?? throw new InvalidOperationException($"Kaynak bulunamadı: {name}");
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    // ---------- Ayarlar ----------

    void OpenSettings()
    {
        if (_settingsWindow != null) { _settingsWindow.Activate(); return; }
        _settingsWindow = new SettingsWindow(_settings, () => _discord.IsConnected);
        if (IsVisible) _settingsWindow.Owner = this;
        _settingsWindow.Saved += () =>
        {
            _settings.Save();
            _discord.Configure(_settings.DiscordEnabled, _settings.DiscordClientId, _settings.DiscordShowPaused);
            _discord.Update(_current);
            ApplyMediaKeys();
        };
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }
}

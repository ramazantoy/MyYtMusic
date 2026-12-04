using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using MyYtMusic.Services;

namespace MyYtMusic;

public partial class SettingsWindow : Window
{
    readonly AppSettings _settings;
    readonly Func<bool> _isConnected;
    readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    public event Action? Saved;

    public SettingsWindow(AppSettings settings, Func<bool> isConnected)
    {
        _settings = settings;
        _isConnected = isConnected;
        InitializeComponent();

        DiscordEnabled.IsChecked = settings.DiscordEnabled;
        DiscordShowPaused.IsChecked = settings.DiscordShowPaused;
        ClientId.Text = settings.DiscordClientId;
        CloseToTray.IsChecked = settings.CloseToTray;
        MediaKeys.IsChecked = settings.MediaKeys;

        PortalLink.Click += (_, _) => Process.Start(new ProcessStartInfo("https://discord.com/developers/applications") { UseShellExecute = true });
        DiscordEnabled.Checked += (_, _) => UpdateEnabled();
        DiscordEnabled.Unchecked += (_, _) => UpdateEnabled();
        UpdateEnabled();

        SourceInitialized += (_, _) => Native.DarkTitleBar(new WindowInteropHelper(this).Handle);
        _statusTimer.Tick += (_, _) => UpdateStatus();
        _statusTimer.Start();
        Closed += (_, _) => _statusTimer.Stop();
        UpdateStatus();
    }

    void UpdateEnabled()
    {
        var on = DiscordEnabled.IsChecked == true;
        DiscordShowPaused.IsEnabled = on;
        ClientId.IsEnabled = on;
    }

    void UpdateStatus()
    {
        if (!_settings.DiscordEnabled) { Status.Text = ""; return; }
        if (string.IsNullOrWhiteSpace(_settings.DiscordClientId))
        {
            Status.Text = "● Application ID girilmedi";
            Status.Foreground = Brushes.Goldenrod;
        }
        else if (_isConnected())
        {
            Status.Text = "● Discord'a bağlı";
            Status.Foreground = new SolidColorBrush(Color.FromRgb(0x3B, 0xD6, 0x71));
        }
        else
        {
            Status.Text = "● Discord bekleniyor (Discord masaüstü uygulaması açık mı?)";
            Status.Foreground = Brushes.Gray;
        }
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var id = ClientId.Text.Trim();
        if (DiscordEnabled.IsChecked == true && id.Length > 0 && !ulong.TryParse(id, out _))
        {
            Status.Text = "● Application ID yalnızca rakamlardan oluşmalı";
            Status.Foreground = Brushes.IndianRed;
            return;
        }

        _settings.DiscordEnabled = DiscordEnabled.IsChecked == true;
        _settings.DiscordShowPaused = DiscordShowPaused.IsChecked == true;
        _settings.DiscordClientId = id;
        _settings.CloseToTray = CloseToTray.IsChecked == true;
        _settings.MediaKeys = MediaKeys.IsChecked == true;
        Saved?.Invoke();
        Close();
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

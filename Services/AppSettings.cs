using System.IO;
using System.Text.Json;

namespace MyYtMusic.Services;

public sealed class AppSettings
{
    public bool DiscordEnabled { get; set; } = true;
    public string DiscordClientId { get; set; } = "";
    public bool DiscordShowPaused { get; set; }
    public bool CloseToTray { get; set; } = true;
    public bool MediaKeys { get; set; } = true;
    public bool TrayHintShown { get; set; }

    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double WindowWidth { get; set; } = 1280;
    public double WindowHeight { get; set; } = 800;
    public bool WindowMaximized { get; set; }

    public static string AppDataDir { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MyYtMusic");

    static string FilePath => Path.Combine(AppDataDir, "settings.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { /* bozuk dosya: varsayılanlarla devam */ }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch { /* kaydedilemezse sessizce geç */ }
    }
}

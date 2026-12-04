using System.IO;
using System.Text.RegularExpressions;

namespace MyYtMusic.Services;

/// <summary>
/// Ayar ve oturum klasörleri. <c>--profile ad</c> ile başlatılınca uygulama ayrı bir hesap/oturumla,
/// varsayılan kopyadan bağımsız olarak (yan yana) çalışır.
/// </summary>
public static partial class AppPaths
{
    const string AppName = "MyYtMusic";

    /// <summary>Boşsa varsayılan profil.</summary>
    public static string Profile { get; private set; } = "";

    public static void Init(string[] args)
    {
        var i = Array.IndexOf(args, "--profile");
        if (i >= 0 && i + 1 < args.Length)
            Profile = SafeName().Replace(args[i + 1], "").ToLowerInvariant();
    }

    static string Roaming => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);
    static string Local => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);

    /// <summary>settings.json klasörü.</summary>
    public static string SettingsDir => Profile == "" ? Roaming : Path.Combine(Roaming, "profiles", Profile);

    /// <summary>WebView2 verileri (giriş oturumu, önbellek).</summary>
    public static string WebDataDir => Profile == "" ? Path.Combine(Local, "Profile") : Path.Combine(Local, "Profiles", Profile);

    /// <summary>Tek kopya kilidi için ad; her profil kendi kopyasını açabilir.</summary>
    public static string InstanceKey => Profile == "" ? AppName : $"{AppName}.{Profile}";

    [GeneratedRegex("[^A-Za-z0-9_-]")]
    private static partial Regex SafeName();
}

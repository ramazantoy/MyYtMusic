# MyYtMusic

**English** · [Türkçe](#türkçe)

![MyYtMusic](docs/screenshot.png)

A lightweight Windows desktop client for YouTube Music. It does not bundle Chrome: it uses the WebView2
engine (Edge) that already ships with Windows, which keeps it lighter than Electron apps. In the window and the
taskbar it shows up as **YouTube Music**.

## Download

Get `MyYtMusic.exe` from [Releases](https://github.com/ramazantoy/MyYtMusic/releases) and run it. Nothing else to install.

## Features

- music.youtube.com in its own dark window, signed in with your own account (no ads with Premium)
- Discord **"Listening to"** status: song, artist, cover art, progress bar and a "listen" button
- Tray icon: left click shows the window, middle click plays/pauses, right click opens a menu (next, previous, like…)
- Keeps playing in the background when you close the window
- Keyboard media keys
- Remembers window size and position; only one copy runs at a time
- Separate profiles side by side, each with its own account: `MyYtMusic.exe --profile work`
- Ads never reach the window title or Discord
- External links open in your default browser

Settings: the ⚙️ button next to the cast icon at the top of the page.
Shortcuts: `Ctrl+,` settings · `F5` reload · `F11` full screen · `Alt+←` back.
Right click on the page → **Uygulama ayarları** (app settings).

## Discord setup (once)

1. Go to https://discord.com/developers/applications → **New Application** → name it `YouTube Music`
   (Discord shows this name in "Listening to …").
2. Optionally upload an icon under **Rich Presence → Art Assets** (not required, the cover art comes from the song).
3. Copy the **Application ID** from **General Information**.
4. In the app click ⚙️ (or press `Ctrl+,`) → paste the Application ID → **Kaydet** (Save).

The Discord desktop app must be running, and *User Settings → Activity Privacy → Share your detected
activities with others* must be on.

## Build

Requirements: .NET 10 SDK, WebView2 Runtime (already installed on Windows 10/11).

```powershell
dotnet run
```

Single-file build that runs without installing .NET (`publish\MyYtMusic.exe`):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

To regenerate the icon: `powershell -File tools\make-icon.ps1`

## Layout

| File | Role |
|---|---|
| `MainWindow.xaml.cs` | Window, WebView2, media keys, settings |
| `Assets/bridge.js` | Injected into the page: reads the playing song, runs commands |
| `Services/DiscordPresence.cs` | Discord Rich Presence |
| `Services/TrayIcon.cs` | Tray icon and its menu |
| `Services/AppSettings.cs` | Settings (`%APPDATA%\MyYtMusic\settings.json`) |
| `Services/AppPaths.cs` | Settings and session folders per profile |

Your sign-in session is kept in `%LOCALAPPDATA%\MyYtMusic\Profile`.

## Note

An unofficial client made for personal use; it is not affiliated with YouTube or Google.
It has no features that break the YouTube Terms of Service, such as downloading songs.

## License

[MIT](LICENSE)

---

# Türkçe

[English](#myytmusic) · **Türkçe**

![MyYtMusic](docs/screenshot.png)

YouTube Music için hafif bir Windows masaüstü istemcisi. İçine Chrome gömmez, Windows'un kendi
WebView2 motorunu (Edge) kullanır; bu yüzden Electron uygulamalarından daha hafiftir. Pencerede ve görev çubuğunda
**YouTube Music** adıyla görünür.

## İndirme

[Releases](https://github.com/ramazantoy/MyYtMusic/releases) sayfasından `MyYtMusic.exe`'yi indirip çalıştır. Başka bir şey kurman gerekmez.

## Özellikler

- music.youtube.com kendi koyu penceresinde, kendi hesabınla (Premium varsa reklamsız)
- Discord'da **"YouTube Music dinliyor"**: şarkı adı, sanatçı, kapak, süre çubuğu ve "dinle" düğmesi
- Görev çubuğu simgesi: sol tık pencereyi gösterir, orta tık oynat/duraklat, sağ tık menü (sonraki, önceki, beğen…)
- Pencereyi kapatınca arka planda çalmaya devam eder
- Klavyedeki medya tuşları
- Pencere boyutu ve konumu hatırlanır; aynı anda tek kopya çalışır
- Her biri kendi hesabıyla, yan yana ayrı profiller: `MyYtMusic.exe --profile is`
- Reklamlar pencere başlığına ve Discord'a yansımaz
- Dış bağlantılar varsayılan tarayıcında açılır

Ayarlar: sayfanın üstünde, yayın (cast) simgesinin yanındaki ⚙️ düğmesi.
Kısayollar: `Ctrl+,` ayarlar · `F5` yenile · `F11` tam ekran · `Alt+←` geri.
Sayfada sağ tık → **Uygulama ayarları**.

## Discord kurulumu (bir kerelik)

1. https://discord.com/developers/applications → **New Application** → adını `YouTube Music` koy
   (Discord'da "… dinliyor" kısmında bu ad görünür).
2. İstersen **Rich Presence → Art Assets** kısmından simge yükle (zorunlu değil, kapak resmi şarkıdan gelir).
3. **General Information** sayfasındaki **Application ID**'yi kopyala.
4. Uygulamada ⚙️ düğmesine bas (ya da `Ctrl+,`) → Application ID'yi yapıştır → **Kaydet**.

Discord masaüstü uygulaması açık olmalı. Discord'da *Kullanıcı Ayarları → Etkinlik Gizliliği → Algılanan
etkinlikleri başkalarıyla paylaş* açık olmalı.

## Derleme

Gerekenler: .NET 10 SDK, WebView2 Runtime (Windows 10/11'de zaten kurulu).

```powershell
dotnet run
```

.NET kurmadan çalışan tek dosyalık sürüm (`publish\MyYtMusic.exe`):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

Simgeyi yeniden üretmek için: `powershell -File tools\make-icon.ps1`

## Yapı

| Dosya | Görev |
|---|---|
| `MainWindow.xaml.cs` | Pencere, WebView2, medya tuşları, ayarlar |
| `Assets/bridge.js` | Sayfaya enjekte edilir: çalan şarkıyı okur, komutları uygular |
| `Services/DiscordPresence.cs` | Discord Rich Presence |
| `Services/TrayIcon.cs` | Görev çubuğu simgesi ve menüsü |
| `Services/AppSettings.cs` | Ayarlar (`%APPDATA%\MyYtMusic\settings.json`) |
| `Services/AppPaths.cs` | Profil başına ayar ve oturum klasörleri |

Giriş oturumun `%LOCALAPPDATA%\MyYtMusic\Profile` içinde tutulur.

## Not

Kişisel kullanım için yapılmış, resmi olmayan bir istemcidir; YouTube veya Google ile bağlantısı yoktur.
Şarkı indirme gibi YouTube kullanım koşullarına aykırı özellikler içermez.

## Lisans

[MIT](LICENSE)

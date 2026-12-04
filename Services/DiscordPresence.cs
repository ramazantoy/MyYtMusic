using System.Text;
using DiscordRPC;

namespace MyYtMusic.Services;

/// <summary>Discord'da "Dinliyor" durumunu gösterir. Discord kapalıysa kütüphane arka planda yeniden bağlanmayı dener.</summary>
public sealed class DiscordPresence : IDisposable
{
    DiscordRpcClient? _client;
    string _clientId = "";
    bool _showPaused;

    NowPlaying? _last;
    string _sentKey = "";
    bool _sentPaused;
    DateTime _sentEnd;

    public bool IsConnected => _client is { IsInitialized: true, IsDisposed: false } c && c.CurrentUser != null;

    public void Configure(bool enabled, string clientId, bool showPaused)
    {
        clientId = (clientId ?? "").Trim();
        _showPaused = showPaused;

        if (!enabled || !ulong.TryParse(clientId, out _))
        {
            Stop();
            return;
        }

        if (_client == null || _clientId != clientId)
        {
            Stop();
            _clientId = clientId;
            _client = new DiscordRpcClient(clientId) { SkipIdenticalPresence = true };
            // Olaylar RPC iş parçacığında gelir; durumu yalnızca arayüz iş parçacığında değiştiriyoruz
            _client.OnReady += (_, _) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(Resend);
            _client.Initialize();
        }

        Resend();
    }

    void Resend()
    {
        _sentKey = "";
        if (_last != null) Update(_last);
    }

    public void Update(NowPlaying np)
    {
        _last = np;
        var c = _client;
        if (c == null || c.IsDisposed) return;

        if (!np.HasTrack || (np.Paused && !_showPaused))
        {
            if (_sentKey != "cleared")
            {
                c.ClearPresence();
                _sentKey = "cleared";
            }
            return;
        }

        // Aynı şarkı ve durumda, süre kayması küçükse yeniden göndermeye gerek yok
        var end = DateTime.UtcNow.AddSeconds(Math.Max(0, np.Duration - np.Position));
        if (_sentKey == np.TrackKey && _sentPaused == np.Paused &&
            (np.Paused || Math.Abs((end - _sentEnd).TotalSeconds) < 3))
            return;

        var p = new RichPresence
        {
            Type = ActivityType.Listening,
            StatusDisplay = StatusDisplayType.Details, // üye listesinde "Dinliyor: <şarkı>"
            Details = Fit(np.Title, 128),
            DetailsUrl = Url(np.Url),
            State = Fit(np.Paused ? $"⏸ {np.Artist}" : np.Artist, 128),
            Assets = new Assets
            {
                LargeImageKey = Artwork(np),
                LargeImageText = string.IsNullOrWhiteSpace(np.Album) ? null : Fit(np.Album, 128),
                LargeImageUrl = Url(np.Url),
            },
            Buttons =
            [
                new Button { Label = "YouTube Music'te dinle", Url = np.Url },
            ],
        };

        if (!np.Paused && np.Duration > 0)
        {
            var start = DateTime.UtcNow.AddSeconds(-np.Position);
            p.Timestamps = new Timestamps(start, end);
        }

        try
        {
            c.SetPresence(p);
            _sentKey = np.TrackKey;
            _sentPaused = np.Paused;
            _sentEnd = end;
        }
        catch
        {
            // Geçersiz alan vs. — bir sonraki güncellemede tekrar denenir
            _sentKey = "";
        }
    }

    static string? Url(string u) => Encoding.UTF8.GetByteCount(u) <= 256 ? u : null;

    static string Artwork(NowPlaying np)
    {
        var a = np.Artwork ?? "";
        if (a.StartsWith("https://") && Encoding.UTF8.GetByteCount(a) <= 256) return a;
        return string.IsNullOrEmpty(np.VideoId)
            ? "https://music.youtube.com/img/favicon_144.png"
            : $"https://i.ytimg.com/vi/{np.VideoId}/hqdefault.jpg";
    }

    /// <summary>Discord alanları 2–128 bayt (UTF-8) olmalı; Türkçe karakterler 2 bayt sayılır.</summary>
    static string Fit(string? s, int maxBytes)
    {
        s = (s ?? "").Trim();
        if (s.Length < 2) s = s.PadRight(2, ' ');
        if (Encoding.UTF8.GetByteCount(s) <= maxBytes) return s;
        var sb = new StringBuilder();
        var e = System.Globalization.StringInfo.GetTextElementEnumerator(s);
        while (e.MoveNext())
        {
            var el = (string)e.Current;
            if (Encoding.UTF8.GetByteCount(sb + el + "…") > maxBytes) break;
            sb.Append(el);
        }
        return sb + "…";
    }

    void Stop()
    {
        if (_client != null)
        {
            try { _client.ClearPresence(); } catch { }
            _client.Dispose();
            _client = null;
        }
        _clientId = "";
        _sentKey = "";
    }

    public void Dispose() => Stop();
}

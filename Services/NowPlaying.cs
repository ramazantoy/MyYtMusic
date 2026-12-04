using System.Text.Json.Serialization;

namespace MyYtMusic.Services;

/// <summary>Sayfadaki köprü betiğinin gönderdiği çalan şarkı bilgisi.</summary>
public sealed class NowPlaying
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("hasTrack")] public bool HasTrack { get; set; }
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("artist")] public string Artist { get; set; } = "";
    [JsonPropertyName("album")] public string Album { get; set; } = "";
    [JsonPropertyName("artwork")] public string Artwork { get; set; } = "";
    [JsonPropertyName("videoId")] public string VideoId { get; set; } = "";
    [JsonPropertyName("paused")] public bool Paused { get; set; } = true;
    [JsonPropertyName("position")] public double Position { get; set; }
    [JsonPropertyName("duration")] public double Duration { get; set; }
    [JsonPropertyName("liked")] public bool Liked { get; set; }

    public string TrackKey => $"{VideoId}|{Title}|{Artist}";

    public string Url => string.IsNullOrEmpty(VideoId)
        ? "https://music.youtube.com"
        : $"https://music.youtube.com/watch?v={VideoId}";

    public string Display => string.IsNullOrEmpty(Artist) ? Title : $"{Title} – {Artist}";
}

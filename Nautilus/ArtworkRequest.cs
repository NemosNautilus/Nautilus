using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public sealed class ArtworkRequest
{
    public string Artist { get; set; }
    public string TrackTitle { get; set; }
    public string Album { get; set; }
    public int? ReleaseYear { get; set; }
    public string Country { get; set; } = "US";
    public int TargetSize { get; set; } = 1024;
}

public sealed class ItunesArtworkDownloader
{
    private static readonly HttpClient Http = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    private static readonly int[] CandidateSizes = { 1024, 768, 512 };
    private static readonly Regex SizeSegmentRegex = new Regex(
        @"/(\d+)x(\d+)([a-zA-Z0-9_-]*\.[a-zA-Z0-9]+)$",
        RegexOptions.Compiled);

    public static async Task<bool> DownloadSongArtAsync(ArtworkRequest req, string outputPath)
    {
        if (req == null) throw new ArgumentNullException(nameof(req));
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentNullException(nameof(outputPath));

        int clampedTarget = Math.Max(512, Math.Min(1000, req.TargetSize));
        string country = string.IsNullOrWhiteSpace(req.Country) ? "US" : req.Country.Trim().ToUpperInvariant();

        string term = BuildSearchTerm(req);
        if (string.IsNullOrWhiteSpace(term)) return false;

        string searchUrl =
            $"https://itunes.apple.com/search?term={Uri.EscapeDataString(term)}" +
            $"&country={Uri.EscapeDataString(country)}&media=music&entity=song&limit=15";

        string json = await SendWithRetryAsync(() => Http.GetStringAsync(searchUrl), maxRetries: 2)
            .ConfigureAwait(false);

        var results = JObject.Parse(json)["results"] as JArray;
        if (results == null || results.Count == 0) return false;

        var best = results
            .Select(item => new { Item = item, Score = ScoreResult(item, req) })
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();

        if (best == null || best.Score < 20) return false; // Guard against completely unrelated hits

        string baseArtUrl = best.Item["artworkUrl100"]?.ToString()
                         ?? best.Item["artworkUrl60"]?.ToString();
        if (string.IsNullOrWhiteSpace(baseArtUrl)) return false;

        byte[] imageBytes = await DownloadArtworkInRangeAsync(baseArtUrl, clampedTarget).ConfigureAwait(false);
        if (imageBytes == null || imageBytes.Length == 0) return false;

        string dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await fs.WriteAsync(imageBytes, 0, imageBytes.Length).ConfigureAwait(false);
        }

        return true;
    }

    private static string BuildSearchTerm(ArtworkRequest req)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(req.Artist)) parts.Add(req.Artist.Trim());
        if (!string.IsNullOrWhiteSpace(req.TrackTitle)) parts.Add(req.TrackTitle.Trim());
        if (!string.IsNullOrWhiteSpace(req.Album)) parts.Add(req.Album.Trim());
        return string.Join(" ", parts);
    }

    private static int ScoreResult(JToken item, ArtworkRequest req)
    {
        int score = 0;

        string rArtist = Normalize(item["artistName"]?.ToString());
        string rTrack = Normalize(item["trackName"]?.ToString());
        string rAlbum = Normalize(item["collectionName"]?.ToString());

        string qArtist = Normalize(req.Artist);
        string qTrack = Normalize(req.TrackTitle);
        string qAlbum = Normalize(req.Album);

        if (!string.IsNullOrEmpty(qArtist))
        {
            if (rArtist == qArtist) score += 35;
            else if (rArtist.Contains(qArtist) || qArtist.Contains(rArtist)) score += 20;
        }

        if (!string.IsNullOrEmpty(qTrack))
        {
            if (rTrack == qTrack) score += 35;
            else if (rTrack.Contains(qTrack) || qTrack.Contains(rTrack)) score += 20;
        }

        if (!string.IsNullOrEmpty(qAlbum))
        {
            if (rAlbum == qAlbum) score += 25;
            else if (rAlbum.Contains(qAlbum) || qAlbum.Contains(rAlbum)) score += 12;
        }

        if (req.ReleaseYear.HasValue &&
            DateTime.TryParse(item["releaseDate"]?.ToString(), out DateTime releaseDate))
        {
            int diff = Math.Abs(releaseDate.Year - req.ReleaseYear.Value);
            if (diff == 0) score += 15;
            else if (diff == 1) score += 8;
            else if (diff <= 3) score += 3;
            else score -= 5;
        }

        return score;
    }

    private static async Task<byte[]> DownloadArtworkInRangeAsync(string baseUrl, int targetSize)
    {
        var urlsToTry = new List<string>();

        urlsToTry.Add(RewriteSize(baseUrl, targetSize));
        foreach (int size in CandidateSizes)
        {
            if (size == targetSize) continue;
            urlsToTry.Add(RewriteSize(baseUrl, size));
        }

        urlsToTry.Add(baseUrl);

        foreach (string url in urlsToTry.Distinct())
        {
            try
            {
                return await SendWithRetryAsync(() => Http.GetByteArrayAsync(url), maxRetries: 2)
                    .ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (IsNotFound(ex))
            { }
        }

        return null;
    }

    private static string RewriteSize(string url, int size)
    {
        if (SizeSegmentRegex.IsMatch(url))
        {
            return SizeSegmentRegex.Replace(url, $"/{size}x{size}$3");
        }

        return url.Replace("100x100", $"{size}x{size}").Replace("60x60", $"{size}x{size}");
    }

    private static async Task<T> SendWithRetryAsync<T>(Func<Task<T>> action, int maxRetries)
    {
        int attempt = 0;
        while (true)
        {
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (attempt < maxRetries && IsRetryable(ex))
            {
                attempt++;
                TimeSpan delay = GetRetryDelay(ex, attempt);
                await Task.Delay(delay).ConfigureAwait(false);
            }
            catch (TaskCanceledException) when (attempt < maxRetries)
            {
                attempt++;
                await Task.Delay(TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt - 1))).ConfigureAwait(false);
            }
        }
    }

    private static bool IsRetryable(HttpRequestException ex)
    {
        if (IsNotFound(ex)) return false;

        string msg = ex.Message ?? string.Empty;
        return msg.Contains("429") ||
               msg.Contains("500") ||
               msg.Contains("502") ||
               msg.Contains("503") ||
               msg.Contains("504") ||
               ex.InnerException is WebException;
    }

    private static bool IsNotFound(HttpRequestException ex)
    {
        return (ex.Message ?? string.Empty).Contains("404");
    }

    private static TimeSpan GetRetryDelay(HttpRequestException ex, int attempt)
    {
        return TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt - 1));
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        string lower = value.ToLowerInvariant();
        lower = Regex.Replace(lower, @"\b(remaster(ed)?| deluxe( edition)?|explicit|clean|album version)\b", " ");
        lower = Regex.Replace(lower, @"[^a-z0-9]+", " ");
        return Regex.Replace(lower, @"\s+", " ").Trim();
    }
}
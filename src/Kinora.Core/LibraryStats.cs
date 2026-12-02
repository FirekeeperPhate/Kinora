using System.Globalization;
using Kinora.Core.Data;
using Kinora.Core.Models;

namespace Kinora.Core;

/// <summary>A line of a list of the Statistics page: "1080p", 412 titles.</summary>
public sealed record StatCount(string Label, int Count);

/// <summary>A folder of the library: its titles (shows for a folder of shows), episodes and size.</summary>
public sealed record FolderStat(string Name, LibraryKind Kind, int Titles, int Episodes, long Bytes);

/// <summary>Hours watched in a month, oldest first.</summary>
public sealed record MonthStat(DateTime Month, int Titles, double Hours);

/// <summary>"Heat (1995)", 8.3.</summary>
public sealed record RatedTitle(string Label, double Rating);

public sealed record StatsResult
{
    // ---- library ----
    public int Movies { get; init; }
    public long MovieBytes { get; init; }
    public long MovieMinutes { get; init; }
    public int MoviesWatched { get; init; }
    public int Shows { get; init; }
    public int ShowsFinished { get; init; }
    public int Episodes { get; init; }
    public long EpisodeBytes { get; init; }
    public long EpisodeMinutes { get; init; }
    public int EpisodesWatched { get; init; }

    /// <summary>The movies and episodes not watched yet: how long they last.</summary>
    public long MinutesLeft { get; init; }

    /// <summary>Movies and episodes whose length nobody says: not in the hours.</summary>
    public int NoRuntime { get; init; }

    public List<FolderStat> Folders { get; init; } = [];

    // ---- quality ----
    public List<StatCount> MovieResolutions { get; init; } = [];
    public List<StatCount> EpisodeResolutions { get; init; } = [];
    public int MoviesHdr { get; init; }
    public List<StatCount> MovieCodecs { get; init; } = [];
    public List<StatCount> EpisodeCodecs { get; init; } = [];
    public List<StatCount> MovieAudio { get; init; } = [];
    public List<StatCount> EpisodeAudio { get; init; } = [];

    // ---- what is in it ----
    public List<StatCount> MovieDecades { get; init; } = [];
    public List<StatCount> ShowDecades { get; init; } = [];
    public List<StatCount> Genres { get; init; } = [];
    public List<StatCount> Directors { get; init; } = [];
    public List<StatCount> Actors { get; init; } = [];
    public List<StatCount> Countries { get; init; } = [];
    public double? MovieRating { get; init; }
    public double? ShowRating { get; init; }
    public List<RatedTitle> TopRated { get; init; } = [];

    // ---- watching ----
    public WatchSummary MoviesSeen { get; init; } = new(0, 0, 0, 0);
    public WatchSummary EpisodesSeen { get; init; } = new(0, 0, 0, 0);
    public List<MonthStat> Months { get; init; } = [];
    public List<StatCount> ShowsFollowed { get; init; } = [];
    public List<StatCount> Rewatched { get; init; } = [];

    /// <summary>The first viewing in the history: the hours start from here.</summary>
    public DateTime? HistorySince { get; init; }
}

/// <summary>
/// The numbers of the Statistics page, all from what the library already knows: no file is
/// read and nothing is asked online.
/// </summary>
public static class LibraryStats
{
    public const int TopCount = 10;
    public const int MonthCount = 12;

    public static StatsResult Compute(
        IReadOnlyList<Movie> movies,
        IReadOnlyList<Series> shows,
        IReadOnlyList<Episode> episodes,
        IReadOnlyList<LibraryRoot> roots,
        IReadOnlyList<(string Name, int Movies, int Shows)> actors,
        IReadOnlyList<HistoryEntry> history,
        RatingSource ratingSource,
        DateTime now)
    {
        var showIds = shows.Select(s => s.Id).ToHashSet();
        episodes = episodes.Where(e => showIds.Contains(e.SeriesId)).ToList();
        var bySeries = episodes.ToLookup(e => e.SeriesId);

        // An episode without a runtime lasts as its show's others, when they say it
        var usual = bySeries.ToDictionary(g => g.Key, g => g.Where(e => e.Runtime > 0).Select(e => (double)e.Runtime!.Value).DefaultIfEmpty(0).Average());
        int EpisodeMinutes(Episode e) => e.Runtime is > 0 ? e.Runtime.Value : (int)Math.Round(usual.GetValueOrDefault(e.SeriesId));

        var unknown = movies.Count(m => m.Runtime is not > 0) + episodes.Count(e => EpisodeMinutes(e) == 0);
        var left = movies.Where(m => !m.Watched).Sum(m => (long)(m.Runtime ?? 0)) + episodes.Where(e => !e.Watched).Sum(e => (long)EpisodeMinutes(e));

        var folders = roots.Select(r => r.Kind == LibraryKind.Movies
                ? new FolderStat(r.Name, r.Kind, movies.Count(m => m.RootId == r.Id), 0, movies.Where(m => m.RootId == r.Id).Sum(m => m.VideoSize))
                : new FolderStat(r.Name, r.Kind, shows.Count(s => s.RootId == r.Id),
                                 shows.Where(s => s.RootId == r.Id).Sum(s => bySeries[s.Id].Count()),
                                 shows.Where(s => s.RootId == r.Id).Sum(s => bySeries[s.Id].Sum(e => e.VideoSize))))
            .ToList();

        var genres = movies.SelectMany(m => m.GenreList).Concat(shows.SelectMany(s => s.GenreList));
        var titles = movies.Select(m => (m.Title, m.Year, Rating: m.By(ratingSource))).Concat(shows.Select(s => (s.Title, s.Year, Rating: s.By(ratingSource))));

        var showNames = shows.ToDictionary(s => s.Id, s => s.Title);
        var seen = history.Where(h => h.Kind == PlaybackKind.Movie).ToList();
        var since = history.Count == 0 ? (DateTime?)null : Local(history.Min(h => h.WatchedAt)).Date;

        return new StatsResult
        {
            Movies = movies.Count,
            MovieBytes = movies.Sum(m => m.VideoSize),
            MovieMinutes = movies.Sum(m => (long)(m.Runtime ?? 0)),
            MoviesWatched = movies.Count(m => m.Watched),
            Shows = shows.Count,
            ShowsFinished = shows.Count(s => bySeries[s.Id].Any() && bySeries[s.Id].All(e => e.Watched)),
            Episodes = episodes.Count,
            EpisodeBytes = episodes.Sum(e => e.VideoSize),
            EpisodeMinutes = episodes.Sum(e => (long)EpisodeMinutes(e)),
            EpisodesWatched = episodes.Count(e => e.Watched),
            MinutesLeft = left,
            NoRuntime = unknown,
            Folders = folders,

            MovieResolutions = Ordered(movies.Select(m => Resolution(m.Resolution)), ResolutionOrder),
            EpisodeResolutions = Ordered(episodes.Select(e => Resolution(e.Resolution)), ResolutionOrder),
            MoviesHdr = movies.Count(m => m.IsHdr),
            MovieCodecs = Ranked(movies.Select(m => Codec(m.VideoCodec)), last: Unknown),
            EpisodeCodecs = Ranked(episodes.Select(e => Codec(e.VideoCodec)), last: Unknown),
            MovieAudio = Ordered(movies.Select(m => Channels(m.AudioChannels)), ChannelOrder),
            EpisodeAudio = Ordered(episodes.Select(e => Channels(e.AudioChannels)), ChannelOrder),

            MovieDecades = Decades(movies.Select(m => m.Year)),
            ShowDecades = Decades(shows.Select(s => s.Year)),
            Genres = Top(genres),
            Directors = Top(movies.SelectMany(m => m.DirectorList)),
            Actors = actors.Select(a => new StatCount(a.Name, a.Movies + a.Shows))
                           .Where(a => a.Count > 1)
                           .OrderByDescending(a => a.Count).ThenBy(a => a.Label, StringComparer.CurrentCultureIgnoreCase)
                           .Take(TopCount).ToList(),
            Countries = Top(movies.SelectMany(m => m.CountryList)),
            MovieRating = Average(movies.Select(m => m.By(ratingSource))),
            ShowRating = Average(shows.Select(s => s.By(ratingSource))),
            TopRated = titles.Where(t => t.Rating > 0)
                             .OrderByDescending(t => t.Rating).ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
                             .Take(TopCount)
                             .Select(t => new RatedTitle(t.Year is { } y ? $"{t.Title} ({y})" : t.Title, t.Rating!.Value))
                             .ToList(),

            MoviesSeen = WatchHistory.Summarize(history, PlaybackKind.Movie, now),
            EpisodesSeen = WatchHistory.Summarize(history, PlaybackKind.Episode, now),
            Months = Months(history, now),
            ShowsFollowed = history.Where(h => h.Kind == PlaybackKind.Episode && h.SeriesId is { } id && showNames.ContainsKey(id))
                                   .GroupBy(h => h.SeriesId!.Value)
                                   .Select(g => new StatCount(showNames[g.Key], g.Count()))
                                   .OrderByDescending(s => s.Count).ThenBy(s => s.Label, StringComparer.CurrentCultureIgnoreCase)
                                   .Take(TopCount).ToList(),
            Rewatched = seen.GroupBy(h => h.ItemId is { } id ? $"#{id}" : h.Title)
                            .Where(g => g.Count() > 1)
                            .Select(g => new StatCount(g.First().Title, g.Count()))
                            .OrderByDescending(s => s.Count).ThenBy(s => s.Label, StringComparer.CurrentCultureIgnoreCase)
                            .Take(TopCount).ToList(),
            HistorySince = since,
        };
    }

    public const string Unknown = "Unknown";

    private static readonly string[] ResolutionOrder = ["4K", "1080p", "720p", "576p", "SD", Unknown];
    private static readonly string[] ChannelOrder = ["7.1 or more", "5.1", "Stereo", "Mono", "Other", Unknown];

    /// <summary>As the scanner writes it ("4K", "1080p"…); an nfo's "1080" or "2160" too.</summary>
    public static string Resolution(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" => Unknown,
        "4k" or "2160" or "2160p" or "uhd" => "4K",
        "1080" or "1080p" or "1080i" => "1080p",
        "720" or "720p" => "720p",
        "576" or "576p" or "576i" => "576p",
        "sd" or "480" or "480p" or "480i" => "SD",
        _ => Unknown,
    };

    /// <summary>The codec by its common name, whatever the nfo calls it ("hevc", "h265", "x265").</summary>
    public static string Codec(string? value)
    {
        var v = value?.Trim().ToLowerInvariant().Replace(".", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        return v switch
        {
            null or "" => Unknown,
            "hevc" or "h265" or "x265" or "hvc1" or "hev1" => "HEVC",
            "h264" or "avc" or "avc1" or "x264" => "H.264",
            "av1" or "av01" => "AV1",
            "vp9" or "vp09" => "VP9",
            "mpeg2" or "mpeg2video" => "MPEG-2",
            "mpeg4" or "xvid" or "divx" or "dx50" or "mp4v" => "MPEG-4 (Xvid, DivX)",
            "vc1" or "wvc1" => "VC-1",
            _ => value!.Trim().ToUpperInvariant(),
        };
    }

    public static string Channels(int? channels) => channels switch
    {
        null or <= 0 => Unknown,
        >= 7 => "7.1 or more",
        6 => "5.1",
        2 => "Stereo",
        1 => "Mono",
        _ => "Other",
    };

    /// <summary>In a fixed order, leaving out what has none.</summary>
    private static List<StatCount> Ordered(IEnumerable<string> values, string[] order)
    {
        var counts = values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
        return order.Where(counts.ContainsKey).Select(k => new StatCount(k, counts[k])).ToList();
    }

    /// <summary>Most first; <paramref name="last"/> at the bottom whatever its count.</summary>
    private static List<StatCount> Ranked(IEnumerable<string> values, string last) =>
        values.GroupBy(v => v)
              .Select(g => new StatCount(g.Key, g.Count()))
              .OrderBy(c => c.Label == last).ThenByDescending(c => c.Count).ThenBy(c => c.Label, StringComparer.Ordinal)
              .ToList();

    /// <summary>The ten most frequent, the same name in any case counted once.</summary>
    private static List<StatCount> Top(IEnumerable<string> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v))
              .GroupBy(v => v.Trim(), StringComparer.CurrentCultureIgnoreCase)
              .Select(g => new StatCount(g.Key, g.Count()))
              .OrderByDescending(c => c.Count).ThenBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)
              .Take(TopCount).ToList();

    /// <summary>"1990s", oldest first, with the decades in between that have nothing.</summary>
    private static List<StatCount> Decades(IEnumerable<int?> years)
    {
        var decades = years.Where(y => y is > 1800 and < 2200).Select(y => y!.Value / 10 * 10).ToList();
        if (decades.Count == 0)
            return [];
        var counts = decades.GroupBy(d => d).ToDictionary(g => g.Key, g => g.Count());
        var list = new List<StatCount>();
        for (var d = decades.Min(); d <= decades.Max(); d += 10)
            list.Add(new StatCount(d.ToString(CultureInfo.InvariantCulture) + "s", counts.GetValueOrDefault(d)));
        return list;
    }

    private static double? Average(IEnumerable<double?> ratings)
    {
        var list = ratings.Where(r => r > 0).Select(r => r!.Value).ToList();
        return list.Count == 0 ? null : list.Average();
    }

    /// <summary>The last twelve months, this one included, also the empty ones.</summary>
    private static List<MonthStat> Months(IReadOnlyList<HistoryEntry> history, DateTime now)
    {
        var first = new DateTime(now.Year, now.Month, 1).AddMonths(-(MonthCount - 1));
        var byMonth = history.Select(h => (When: Local(h.WatchedAt), h.LengthMs))
                             .Where(h => h.When >= first)
                             .GroupBy(h => new DateTime(h.When.Year, h.When.Month, 1))
                             .ToDictionary(g => g.Key, g => (Titles: g.Count(), Hours: g.Sum(h => h.LengthMs) / 3_600_000.0));
        return Enumerable.Range(0, MonthCount)
                         .Select(i => first.AddMonths(i))
                         .Select(m => byMonth.TryGetValue(m, out var v) ? new MonthStat(m, v.Titles, v.Hours) : new MonthStat(m, 0, 0))
                         .ToList();
    }

    private static DateTime Local(long unixSeconds) => DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime().DateTime;
}

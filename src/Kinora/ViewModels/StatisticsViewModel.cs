using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinora.Core;
using Kinora.Services;

namespace Kinora.ViewModels;

/// <summary>A big number of the page: "610" movies, "1.20 TB · 1,034 hours".</summary>
public sealed record StatTile(string Value, string Label, string Detail);

/// <summary>A line of a list: its name, its number, a bar as long as its share of the longest.</summary>
public sealed record StatLine(string Label, string Value, double BarWidth);

/// <summary>A card of lines: "Resolution", "Genres"…; a wide one for long names (folders, titles).</summary>
public sealed record StatList(string Title, List<StatLine> Lines, string? Note = null, bool Wide = false)
{
    /// <summary>Two cards and the gap between them, for a wide one.</summary>
    public double CardWidth => Wide ? 2 * 460 + 14 : 460;

    /// <summary>The room of the bars: longer in a wide card, so they don't sit far from the names.</summary>
    public double BarColumn => Wide ? StatisticsViewModel.WideBarMost : StatisticsViewModel.BarMost;


    public bool HasNote => Note is not null;

    /// <summary>The same list in a wide card, its bars as long in the longer room.</summary>
    public StatList Widened() => this with
    {
        Wide = true,
        Lines = Lines.Select(l => l with { BarWidth = l.BarWidth * StatisticsViewModel.WideBarMost / StatisticsViewModel.BarMost }).ToList(),
    };
}

/// <summary>A column of the months' chart.</summary>
public sealed record MonthBar(string Label, string Value, double BarHeight, string Tip);

/// <summary>
/// What the library holds, of what quality, what is in it and how much of it was watched. All
/// counted from the database when the page opens, away from the window's thread.
/// </summary>
public partial class StatisticsViewModel : ViewModelBase, IDisposable
{
    /// <summary>The longest bar of a list, and the tallest of the months.</summary>
    public const double BarMost = 150;
    public const double WideBarMost = 400;
    public const double MonthMost = 120;

    private readonly MainWindowViewModel _owner;
    private readonly AppServices _s;
    private readonly CancellationTokenSource _load = new();

    public StatisticsViewModel(MainWindowViewModel owner, AppServices services)
    {
        _owner = owner;
        _s = services;
        _ = LoadAsync();
    }

    [ObservableProperty]
    public partial bool IsLoading { get; private set; } = true;

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial List<StatTile> LibraryTiles { get; private set; } = [];

    [ObservableProperty]
    public partial List<StatList> LibraryLists { get; private set; } = [];

    [ObservableProperty]
    public partial List<StatList> QualityLists { get; private set; } = [];

    [ObservableProperty]
    public partial bool HasQuality { get; private set; }

    [ObservableProperty]
    public partial List<StatTile> ContentTiles { get; private set; } = [];

    [ObservableProperty]
    public partial List<StatList> ContentLists { get; private set; } = [];

    [ObservableProperty]
    public partial List<StatTile> WatchTiles { get; private set; } = [];

    [ObservableProperty]
    public partial List<MonthBar> Months { get; private set; } = [];

    [ObservableProperty]
    public partial List<StatList> WatchLists { get; private set; } = [];

    /// <summary>Since when the history counts, or that nothing was watched yet.</summary>
    [ObservableProperty]
    public partial string WatchNote { get; private set; } = "";

    [ObservableProperty]
    public partial bool HasLibrary { get; private set; }

    [ObservableProperty]
    public partial bool HasHistory { get; private set; }

    private async Task LoadAsync()
    {
        var ct = _load.Token;
        try
        {
            var db = _s.Database;
            var source = _s.Settings.MainRating;
            var stats = await Task.Run(() => LibraryStats.Compute(
                db.GetMovies(), db.GetSeries(), db.GetAllEpisodes(), db.GetRoots(), db.GetActorCounts(), db.GetHistory(), source, DateTime.Now), ct);
            if (!ct.IsCancellationRequested)
                Show(stats);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (!ct.IsCancellationRequested)
                IsLoading = false;
        }
    }

    private void Show(StatsResult s)
    {
        var inv = CultureInfo.InvariantCulture;
        HasLibrary = s.Movies + s.Shows > 0;
        var parts = new List<string>();
        if (s.Movies > 0) parts.Add(Format.Count(s.Movies, "movie", "movies"));
        if (s.Shows > 0) parts.Add(Format.Count(s.Shows, "show", "shows"));
        if (s.Episodes > 0) parts.Add(Format.Count(s.Episodes, "episode", "episodes"));
        parts.Add(Format.Size(s.MovieBytes + s.EpisodeBytes));
        Summary = HasLibrary ? string.Join(" · ", parts) : "The library is empty: add a folder in Settings and scan it.";

        // ---- library ----
        var tiles = new List<StatTile>();
        if (s.Movies > 0)
            tiles.Add(new StatTile(s.Movies.ToString("N0", inv), s.Movies == 1 ? "movie" : "movies",
                                   Join(Format.Size(s.MovieBytes), s.MovieMinutes > 0 ? FromMinutes(s.MovieMinutes) : null)));
        if (s.Shows > 0)
            tiles.Add(new StatTile(s.Shows.ToString("N0", inv), s.Shows == 1 ? "show" : "shows",
                                   Join(Format.Count(s.Episodes, "episode", "episodes"), Format.Size(s.EpisodeBytes), s.EpisodeMinutes > 0 ? FromMinutes(s.EpisodeMinutes) : null)));
        var watched = new List<string>();
        if (s.Movies > 0) watched.Add($"{Format.Count(s.MoviesWatched, "movie", "movies")} ({Percent(s.MoviesWatched, s.Movies)})");
        if (s.Episodes > 0) watched.Add($"{Format.Count(s.EpisodesWatched, "episode", "episodes")} ({Percent(s.EpisodesWatched, s.Episodes)})");
        if (s.Shows > 0) watched.Add($"{Format.Count(s.ShowsFinished, "show", "shows")} to the end");
        if (HasLibrary)
        {
            var all = s.Movies + s.Episodes;
            tiles.Add(new StatTile(Percent(s.MoviesWatched + s.EpisodesWatched, all), "watched", string.Join(" · ", watched)));
            var days = s.MinutesLeft / 1440.0;
            tiles.Add(new StatTile(FromMinutes(s.MinutesLeft), "left to watch",
                                   (days >= 1 ? $"{days.ToString("0.#", inv)} days without a break" : "less than a day without a break")
                                   + (s.NoRuntime > 0 ? $" · {s.NoRuntime:N0} with no length, not counted" : "")));
        }
        LibraryTiles = tiles;
        var folders = s.Folders.Where(f => f.Titles > 0).OrderByDescending(f => f.Bytes).ToList();
        LibraryLists = folders.Count < 2 ? [] :
        [
            new StatList("Folders, by size", Lines(folders, f => f.Name, f => f.Bytes,
                         f => (f.Kind == Core.Models.LibraryKind.Movies ? Format.Count(f.Titles, "movie", "movies") : Format.Count(f.Episodes, "episode", "episodes"))
                              + " · " + Format.Size(f.Bytes))).Widened(),
        ];

        // ---- quality ----
        var quality = new List<StatList>();
        if (s.Movies > 0)
        {
            quality.Add(Shares("Movies: resolution", s.MovieResolutions, s.Movies, s.MoviesHdr > 0 ? $"{Format.Count(s.MoviesHdr, "movie", "movies")} in HDR" : null));
            quality.Add(Shares("Movies: video", s.MovieCodecs, s.Movies));
            quality.Add(Shares("Movies: sound", s.MovieAudio, s.Movies));
        }
        if (s.Episodes > 0)
        {
            quality.Add(Shares("Episodes: resolution", s.EpisodeResolutions, s.Episodes));
            quality.Add(Shares("Episodes: video", s.EpisodeCodecs, s.Episodes));
            quality.Add(Shares("Episodes: sound", s.EpisodeAudio, s.Episodes));
        }
        // A list that only says "Unknown" (no nfo says it) tells nothing
        QualityLists = quality.Where(l => l.Lines.Any(x => x.Label != LibraryStats.Unknown)).ToList();
        HasQuality = QualityLists.Count > 0;

        // ---- what is in it ----
        var ratingName = _s.Settings.MainRating switch
        {
            Core.Models.RatingSource.Imdb => "IMDb rating",
            Core.Models.RatingSource.Tmdb => "TMDB rating",
            _ => "rating",   // "Best rated, by rating"
        };
        var content = new List<StatTile>();
        if (s.MovieRating is { } mr)
            content.Add(new StatTile(mr.ToString("0.0", inv), "movies' average", $"by {ratingName}"));
        if (s.ShowRating is { } sr)
            content.Add(new StatTile(sr.ToString("0.0", inv), "shows' average", $"by {ratingName}"));
        ContentTiles = content;
        var lists = new List<StatList>();
        if (s.MovieDecades.Count > 0) lists.Add(Counts("Movies by decade", s.MovieDecades, "movie", "movies"));
        if (s.ShowDecades.Count > 0) lists.Add(Counts("Shows by the decade they began", s.ShowDecades, "show", "shows"));
        if (s.Genres.Count > 0) lists.Add(Counts("Genres", s.Genres, "title", "titles"));
        if (s.Directors.Count > 0) lists.Add(Counts("Directors", s.Directors, "movie", "movies"));
        if (s.Actors.Count > 0) lists.Add(Counts("Actors", s.Actors, "title", "titles"));
        if (s.Countries.Count > 0) lists.Add(Counts("Countries", s.Countries, "movie", "movies"));
        if (s.TopRated.Count > 0)
            lists.Add(new StatList($"Best rated, by {ratingName}",
                                   Lines(s.TopRated, t => t.Label, t => t.Rating, t => t.Rating.ToString("0.0", inv))).Widened());
        ContentLists = lists;

        // ---- watching ----
        HasHistory = s.HistorySince is not null;
        WatchNote = s.HistorySince is { } since
            ? $"From what Kinora remembers: the player, the titles marked as watched, the media server's dates. The first is from {since.ToString("d MMMM yyyy", inv)}."
            : "Nothing watched yet: play something, or mark a title as watched.";
        var year = DateTime.Now.Year;
        WatchTiles = HasHistory
            ?
            [
                new StatTile(Hours(s.MoviesSeen.HoursThisYear + s.EpisodesSeen.HoursThisYear), $"watched in {year}",
                             $"{Format.Count(s.MoviesSeen.ThisYear, "movie", "movies")} · {Format.Count(s.EpisodesSeen.ThisYear, "episode", "episodes")}"),
                new StatTile(Hours(s.MoviesSeen.HoursAllTime + s.EpisodesSeen.HoursAllTime), "watched in all",
                             $"{Format.Count(s.MoviesSeen.AllTime, "movie", "movies")} · {Format.Count(s.EpisodesSeen.AllTime, "episode", "episodes")}"),
            ]
            : [];
        var most = s.Months.Select(m => m.Hours).DefaultIfEmpty(0).Max();
        Months = HasHistory
            ? s.Months.Select(m => new MonthBar(
                    m.Month.ToString(m.Month.Month == 1 || m == s.Months[0] ? "MMM yy" : "MMM", inv),
                    m.Hours >= 1 ? m.Hours.ToString("0", inv) + "h" : m.Hours > 0 ? "<1h" : "",
                    most > 0 ? Math.Max(m.Hours > 0 ? 3 : 0, m.Hours / most * MonthMost) : 0,
                    $"{m.Month.ToString("MMMM yyyy", inv)}: {Format.Count(m.Titles, "title", "titles")}, {Hours(m.Hours)}"))
                .ToList()
            : [];
        var watching = new List<StatList>();
        if (s.ShowsFollowed.Count > 0) watching.Add(Counts("Shows watched most", s.ShowsFollowed, "episode", "episodes"));
        if (s.Rewatched.Count > 0) watching.Add(Counts("Movies watched again", s.Rewatched, "time", "times").Widened());
        WatchLists = watching;
    }

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => p is not null));

    private static string FromMinutes(long minutes) => Hours(minutes / 60.0);

    private static string Hours(double hours) =>
        hours >= 10 ? $"{Math.Round(hours):N0} hours"
        : hours >= 1 ? hours.ToString("0.#", CultureInfo.InvariantCulture) + (hours == 1 ? " hour" : " hours")
        : $"{Math.Round(hours * 60):0} minutes";

    private static string Percent(int part, int all) => all == 0 ? "0%" : $"{Math.Round(100.0 * part / all):0}%";

    private static List<StatLine> Lines<T>(IReadOnlyList<T> items, Func<T, string> label, Func<T, double> amount, Func<T, string> value)
    {
        var most = items.Select(amount).DefaultIfEmpty(0).Max();
        return items.Select(i => new StatLine(label(i), value(i), most > 0 ? Math.Max(amount(i) > 0 ? 2 : 0, amount(i) / most * BarMost) : 0)).ToList();
    }

    /// <summary>"412 · 68%": a part of the movies or of the episodes.</summary>
    private static StatList Shares(string title, List<StatCount> counts, int all, string? note = null) =>
        new(title, Lines(counts, c => c.Label, c => c.Count, c => $"{c.Count:N0} · {Percent(c.Count, all)}"), note);

    private static StatList Counts(string title, List<StatCount> counts, string one, string many) =>
        new(title, Lines(counts, c => c.Label, c => c.Count, c => Format.Count(c.Count, one, many)));

    [RelayCommand]
    private void Back() => _owner.GoBack();

    public void Dispose() => _load.Cancel();
}

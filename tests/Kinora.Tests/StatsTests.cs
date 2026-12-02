using Kinora.Core;
using Kinora.Core.Data;
using Kinora.Core.Models;

namespace Kinora.Tests;

/// <summary>The numbers of the Statistics page (issue 13).</summary>
public sealed class StatsTests : IDisposable
{
    private const long Hour = 3_600_000;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kinora-stats-" + Guid.NewGuid().ToString("N"));
    private static readonly DateTime Now = new(2026, 12, 2, 18, 0, 0);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static long At(int year, int month, int day) => new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

    private static StatsResult Compute(List<Movie> movies, List<Series>? shows = null, List<Episode>? episodes = null,
                                       List<LibraryRoot>? roots = null, List<HistoryEntry>? history = null) =>
        LibraryStats.Compute(movies, shows ?? [], episodes ?? [], roots ?? [], [], history ?? [], RatingSource.Default, Now);

    [Fact]
    public void The_library_counts_size_hours_and_what_is_left()
    {
        var roots = new List<LibraryRoot>
        {
            new() { Id = 1, Kind = LibraryKind.Movies, Name = "Films" },
            new() { Id = 2, Kind = LibraryKind.Series, Name = "TV" },
        };
        var movies = new List<Movie>
        {
            new() { Id = 1, RootId = 1, Title = "Heat", Runtime = 170, VideoSize = 10, Watched = true },
            new() { Id = 2, RootId = 1, Title = "Ronin", Runtime = 120, VideoSize = 5 },
            new() { Id = 3, RootId = 1, Title = "No length", VideoSize = 1 },
        };
        var shows = new List<Series> { new() { Id = 7, RootId = 2, Title = "Lost" }, new() { Id = 8, RootId = 2, Title = "Done" } };
        var episodes = new List<Episode>
        {
            new() { Id = 1, SeriesId = 7, Runtime = 40, VideoSize = 2, Watched = true },
            new() { Id = 2, SeriesId = 7, Runtime = 50, VideoSize = 2 },
            new() { Id = 3, SeriesId = 7, VideoSize = 2 },            // lasts as the others: 45
            new() { Id = 4, SeriesId = 8, Runtime = 30, VideoSize = 1, Watched = true },
            new() { Id = 5, SeriesId = 99, Runtime = 30, VideoSize = 100 },   // of a show not in the library
        };

        var s = Compute(movies, shows, episodes, roots);

        Assert.Equal((3, 16L, 290L, 1), (s.Movies, s.MovieBytes, s.MovieMinutes, s.MoviesWatched));
        Assert.Equal((2, 1, 4, 7L, 165L, 2), (s.Shows, s.ShowsFinished, s.Episodes, s.EpisodeBytes, s.EpisodeMinutes, s.EpisodesWatched));
        Assert.Equal(120 + 50 + 45, s.MinutesLeft);
        Assert.Equal(1, s.NoRuntime);
        Assert.Equal([new FolderStat("Films", LibraryKind.Movies, 3, 0, 16), new FolderStat("TV", LibraryKind.Series, 2, 4, 7)], s.Folders);
    }

    [Fact]
    public void Quality_reads_each_nfos_way_of_saying_it()
    {
        var movies = new List<Movie>
        {
            new() { Title = "a", Resolution = "4K", VideoCodec = "hevc", AudioChannels = 8, Hdr = "hdr10" },
            new() { Title = "b", Resolution = "1080p", VideoCodec = "x265", AudioChannels = 6 },
            new() { Title = "c", Resolution = "1080p", VideoCodec = "h264", AudioChannels = 6 },
            new() { Title = "d", Resolution = "SD", VideoCodec = "xvid", AudioChannels = 2 },
            new() { Title = "e" },
        };

        var s = Compute(movies);

        Assert.Equal([new("4K", 1), new("1080p", 2), new("SD", 1), new(LibraryStats.Unknown, 1)], s.MovieResolutions);
        Assert.Equal([new("HEVC", 2), new("H.264", 1), new("MPEG-4 (Xvid, DivX)", 1), new(LibraryStats.Unknown, 1)], s.MovieCodecs);
        Assert.Equal([new("7.1 or more", 1), new("5.1", 2), new("Stereo", 1), new(LibraryStats.Unknown, 1)], s.MovieAudio);
        Assert.Equal(1, s.MoviesHdr);
    }

    [Fact]
    public void Content_counts_decades_genres_people_and_ratings()
    {
        var movies = new List<Movie>
        {
            new() { Title = "Heat", Year = 1995, Genres = "Crime|Drama", Directors = "Michael Mann", Countries = "USA", Rating = 8.3 },
            new() { Title = "Collateral", Year = 2004, Genres = "Crime", Directors = "Michael Mann", Countries = "USA", Rating = 7.5 },
            new() { Title = "Old", Year = 1975, Genres = "drama", Rating = 0 },
        };
        var shows = new List<Series> { new() { Id = 1, Title = "Lost", Year = 2004, Genres = "Drama", Rating = 8 } };
        var actors = new List<(string, int, int)> { ("Al Pacino", 1, 0), ("Tom Cruise", 1, 1), ("Jamie Foxx", 3, 0) };

        var s = LibraryStats.Compute(movies, shows, [], [], actors, [], RatingSource.Default, Now);

        Assert.Equal([new("1970s", 1), new("1980s", 0), new("1990s", 1), new("2000s", 1)], s.MovieDecades);
        Assert.Equal([new("Drama", 3), new("Crime", 2)], s.Genres);
        Assert.Equal([new("Michael Mann", 2)], s.Directors);
        Assert.Equal([new("Jamie Foxx", 3), new("Tom Cruise", 2)], s.Actors);   // one title alone is not worth a line
        Assert.Equal(7.9, s.MovieRating!.Value, 3);
        Assert.Equal(["Heat (1995)", "Lost (2004)", "Collateral (2004)"], s.TopRated.Select(t => t.Label));
    }

    [Fact]
    public void Watching_by_month_by_show_and_the_movies_seen_again()
    {
        var shows = new List<Series> { new() { Id = 7, Title = "Lost" } };
        var history = new List<HistoryEntry>
        {
            new(1, PlaybackKind.Movie, 1, null, "Heat", At(2026, 11, 3), 2 * Hour),
            new(2, PlaybackKind.Movie, 1, null, "Heat", At(2026, 12, 1), 2 * Hour),
            new(3, PlaybackKind.Episode, 10, 7, "S01E01 · Pilot", At(2026, 12, 1), Hour),
            new(4, PlaybackKind.Episode, 11, 7, "S01E02", At(2026, 12, 2), Hour),
            new(5, PlaybackKind.Episode, null, null, "S01E01 · Gone", At(2025, 1, 5), Hour),   // a show since removed
        };

        var s = Compute([], shows, history: history);

        Assert.Equal(LibraryStats.MonthCount, s.Months.Count);
        Assert.Equal(new DateTime(2026, 1, 1), s.Months[0].Month);
        Assert.Equal(new MonthStat(new DateTime(2026, 12, 1), 3, 4), s.Months[^1]);
        Assert.Equal(new MonthStat(new DateTime(2026, 11, 1), 1, 2), s.Months[^2]);
        Assert.Equal([new StatCount("Lost", 2)], s.ShowsFollowed);
        Assert.Equal([new StatCount("Heat", 2)], s.Rewatched);
        Assert.Equal(new DateTime(2025, 1, 5), s.HistorySince);
        Assert.Equal(3, s.EpisodesSeen.AllTime);
    }

    [Fact]
    public void The_database_gives_every_episode_and_each_actors_titles()
    {
        Directory.CreateDirectory(_dir);
        var db = new LibraryDatabase(Path.Combine(_dir, "t.db"));
        var movieRoot = db.AddRoot(LibraryKind.Movies, "Movies", "M:/Movies");
        var showRoot = db.AddRoot(LibraryKind.Series, "Shows", "M:/Shows");
        db.SaveMovies([
            (new Movie { RootId = movieRoot.Id, VideoFile = "a.mkv", Title = "A" }, [new CastMember { Name = "Tom Cruise" }, new CastMember { Name = "Jamie Foxx" }]),
            (new Movie { RootId = movieRoot.Id, VideoFile = "b.mkv", Title = "B" }, [new CastMember { Name = "Tom Cruise" }]),
        ]);
        var show = new Series { RootId = showRoot.Id, Folder = "Lost", Title = "Lost" };
        db.SaveSeries(show, [new CastMember { Name = "Tom Cruise" }], [],
                      [new Episode { Season = 1, Number = 1, Title = "Pilot", VideoFile = "s1e1.mkv", Runtime = 42, VideoSize = 99, Resolution = "720p", Watched = true }]);

        var episode = Assert.Single(db.GetAllEpisodes());
        Assert.Equal((show.Id, 42, 99L, "720p", true), (episode.SeriesId, episode.Runtime!.Value, episode.VideoSize, episode.Resolution, episode.Watched));
        var actors = db.GetActorCounts().ToDictionary(a => a.Name);
        Assert.Equal(("Tom Cruise", 2, 1), actors["Tom Cruise"]);
        Assert.Equal(("Jamie Foxx", 1, 0), actors["Jamie Foxx"]);
    }
}

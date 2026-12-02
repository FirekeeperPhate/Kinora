using Kinora.Core.Data;
using Kinora.Core.Imaging;
using Kinora.Core.Models;
using Kinora.Core.Online;
using Kinora.Core.Scanning;
using SkiaSharp;

namespace Kinora.Tests;

/// <summary>Every picture of the pages into the cache at once (issue 12).</summary>
[Collection("TmdbImages")]
public sealed class PictureWarmerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kinora-warm-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        TmdbImages.Override = null;
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static byte[] Jpeg(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.SteelBlue);
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 80);
        return data.ToArray();
    }

    [Fact]
    public async Task The_folders_pictures_go_to_the_cache_and_a_second_run_finds_them_there()
    {
        var ct = TestContext.Current.CancellationToken;
        var movies = Path.Combine(_dir, "Movies");
        var heat = Path.Combine(movies, "Heat (1995)");
        Directory.CreateDirectory(Path.Combine(heat, ".actors"));
        File.WriteAllBytes(Path.Combine(heat, "Heat (1995).mkv"), new byte[1024]);
        File.WriteAllBytes(Path.Combine(heat, "fanart.jpg"), Jpeg(640, 360));
        File.WriteAllBytes(Path.Combine(heat, "clearlogo.png"), [9, 9, 9]);
        File.WriteAllBytes(Path.Combine(heat, ".actors", "Al_Pacino.jpg"), [7]);
        File.WriteAllText(Path.Combine(heat, "movie.nfo"),
            "<movie><title>Heat</title><year>1995</year><actor><name>Al Pacino</name><role>Hanna</role></actor>"
            + "<actor><name>Robert De Niro</name><role>McCauley</role></actor></movie>");
        // A movie whose folder has no fanart: TMDB's, downloaded
        var up = Path.Combine(movies, "Up (2009)");
        Directory.CreateDirectory(up);
        File.WriteAllBytes(Path.Combine(up, "Up (2009).mkv"), new byte[1024]);
        var downloads = new List<string>();
        TmdbImages.Override = (url, _) => { downloads.Add(url); return Task.FromResult<byte[]?>(Jpeg(300, 170)); };

        var db = new LibraryDatabase(Path.Combine(_dir, "t.db"));
        var posters = new ImageCache(Path.Combine(_dir, "cache", "posters"), 320);
        var root = db.AddRoot(LibraryKind.Movies, "Movies", movies);
        await new MovieScanner(db, posters).ScanAsync(root, true, null, ct);
        var upMovie = db.GetMovies().Single(m => m.Title == "Up");
        upMovie.OnlineFanart = "/up.jpg";
        db.SaveMovies([(upMovie, [])]);

        var backdrops = new ImageCache(Path.Combine(_dir, "cache", "backdrops"), 1920);
        var logos = new FileCache(Path.Combine(_dir, "cache", "logos"), ".png");
        var stills = new ImageCache(Path.Combine(_dir, "cache", "stills"), 400);
        var people = new FileCache(Path.Combine(_dir, "cache", "people"), ".jpg");
        var warmer = new PictureWarmer(db, new PagePictures(backdrops, logos, stills), new CastPhotos(db, people));

        var steps = new List<WarmProgress>();
        var first = await warmer.WarmAsync([root], null, new SyncProgress<WarmProgress>(steps.Add), ct);
        Assert.Equal(2, first.Titles);
        Assert.Equal(4, first.Pictures);   // Heat: backdrop, logo, Pacino's photo; Up: TMDB's backdrop
        Assert.False(first.Cancelled);
        Assert.Equal(2, Directory.GetFiles(Path.Combine(_dir, "cache", "backdrops")).Length);
        Assert.Equal([9, 9, 9], File.ReadAllBytes(Directory.GetFiles(Path.Combine(_dir, "cache", "logos")).Single()));
        Assert.Equal([7], File.ReadAllBytes(Directory.GetFiles(Path.Combine(_dir, "cache", "people")).Single()));
        Assert.Equal((2, 2), (steps[^1].Done, steps[^1].Total));
        Assert.Single(downloads);

        // Again: all from the cache, nothing downloaded twice
        var second = await warmer.WarmAsync([root], null, null, ct);
        Assert.Equal(4, second.Pictures);
        Assert.Single(downloads);

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        Assert.True((await warmer.WarmAsync([root], null, null, cancelled.Token)).Cancelled);
    }

    /// <summary>Progress that reports at once, on the same thread: Progress&lt;T&gt; posts later.</summary>
    private sealed class SyncProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}

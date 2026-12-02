using Kinora.Core;
using Kinora.Core.Data;
using Kinora.Core.Imaging;
using Kinora.Core.MediaServers;
using Kinora.Core.Online;
using Kinora.Core.Scanning;
using Kinora.Core.Settings;

namespace Kinora.Services;

/// <summary>Everything the view models share, built once at startup.</summary>
public sealed class AppServices
{
    public const int PosterWidth = 320;
    public const int BackdropWidth = 1920;

    public AppSettings Settings { get; } = AppSettings.Load(AppPaths.Settings);
    public LibraryDatabase Database { get; } = new(AppPaths.Database);
    public ImageCache Posters { get; } = new(AppPaths.PosterCache, PosterWidth);
    public ImageCache Backdrops { get; } = new(AppPaths.BackdropCache, BackdropWidth, quality: 85);
    public FileCache Logos { get; } = new(AppPaths.LogoCache, ".png");

    /// <summary>Episode pictures and season posters, made when a show page asks for them.</summary>
    public ImageCache Stills { get; } = new(AppPaths.StillCache, 400);

    /// <summary>Photos for the person pages, as TMDB gives them.</summary>
    public FileCache People { get; } = new(AppPaths.PeopleCache, ".jpg");
    public PosterLoader PosterLoader { get; }
    public MovieScanner Scanner { get; }
    public MetadataFetcher Fetcher { get; }
    public SeriesScanner SeriesScanner { get; }
    public SeriesFetcher SeriesFetcher { get; }
    public Kinora.Core.Moving.LibraryMover Mover { get; }
    public Kinora.Core.Moving.LibraryDeleter Deleter { get; }

    /// <summary>The built-in player's engine, started when first needed.</summary>
    public VideoEngine Video { get; } = new();

    /// <summary>The actors' photos on the movie and show pages.</summary>
    public CastPhotos CastPhotos { get; }

    /// <summary>IMDb's ratings for the library, from IMDb's own file.</summary>
    public ImdbRatings Imdb { get; }

    /// <summary>Radarr and Sonarr, told when Kinora deletes a title.</summary>
    public Kinora.Core.Arr.ArrLink Arr { get; }

    /// <summary>The pages' backdrops, logos and episode pictures, from the cache.</summary>
    public PagePictures Pictures { get; }

    /// <summary>All the pages' pictures into the cache at once (the Scan menu).</summary>
    public PictureWarmer Warmer { get; }

    public AppServices()
    {
        // All the cache folders from the start, also those filled only when a page asks (people):
        // a folder that appears later looks missing
        foreach (var dir in new[] { AppPaths.PosterCache, AppPaths.BackdropCache, AppPaths.LogoCache, AppPaths.StillCache, AppPaths.PeopleCache })
        {
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // made again when something is saved there
            }
        }
        PosterLoader = new PosterLoader(Posters);
        Scanner = new MovieScanner(Database, Posters);
        Fetcher = new MetadataFetcher(Database, Scanner, Posters);
        SeriesScanner = new SeriesScanner(Database, Posters);
        SeriesFetcher = new SeriesFetcher(Database, SeriesScanner, Posters);
        Mover = new Kinora.Core.Moving.LibraryMover(Database, Scanner, SeriesScanner);
        Deleter = new Kinora.Core.Moving.LibraryDeleter(Database, Scanner, SeriesScanner);
        CastPhotos = new CastPhotos(Database, People);
        Imdb = new ImdbRatings(Database, AppPaths.ImdbRatings);
        Arr = new Kinora.Core.Arr.ArrLink(Settings);
        Pictures = new PagePictures(Backdrops, Logos, Stills);
        Warmer = new PictureWarmer(Database, Pictures, CastPhotos);
    }

    /// <summary>Null without a key: Kinora then works with the folders alone.</summary>
    public TmdbClient? CreateTmdbClient() =>
        Settings.HasTmdbKey ? new TmdbClient(Settings.TmdbKey, Settings.MetadataLanguage) : null;

    public MediaServerClient? CreateMediaServerClient() =>
        Settings.HasMediaServer ? new MediaServerClient(Settings.MediaServerUrl!, Settings.MediaServerKey) : null;

    public void SaveSettings()
    {
        try
        {
            Settings.Save(AppPaths.Settings);
        }
        catch (IOException)
        {
        }
    }
}

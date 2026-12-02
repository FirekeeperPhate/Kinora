using Kinora.Core.Online;

namespace Kinora.Core.Imaging;

/// <summary>
/// The pictures of a movie or show page, from the cache: the backdrop, the logo and the episode
/// pictures, the folder's own (resized or copied the first time) or TMDB's (downloaded the first
/// time). A page asks for them as it opens; <see cref="PictureWarmer"/> asks for all of them at
/// once, so that a page of a library on a slow disk opens from the local disk only.
/// </summary>
public sealed class PagePictures(ImageCache backdrops, FileCache logos, ImageCache stills)
{
    public ImageCache Backdrops => backdrops;
    public FileCache Logos => logos;
    public ImageCache Stills => stills;

    /// <summary>The cached copy of the folder's fanart, made now if it isn't there; null when there is none.</summary>
    public string? LocalBackdrop(string full) => Local(backdrops, full);

    /// <summary>TMDB's backdrop, downloaded the first time.</summary>
    public async Task<string?> OnlineBackdropAsync(string path, CancellationToken ct)
    {
        var key = ImageCache.KeyForOnline(path);
        if (!backdrops.Has(key) && await TmdbImages.DownloadAsync(path, "w1280", ct) is { } bytes)
            await Task.Run(() => backdrops.EnsureFromBytes(key, bytes), ct);
        return backdrops.Has(key) ? backdrops.PathFor(key) : null;
    }

    /// <summary>
    /// The cached copy of the folder's logo (a PNG with transparency: copied as it is). Until
    /// 0.1.26 the page read it from the folder every time.
    /// </summary>
    public string? LocalLogo(string full)
    {
        try
        {
            var info = new FileInfo(full);
            if (!info.Exists)
                return null;
            var key = ImageCache.KeyFor(info.FullName, info.Length, info.LastWriteTimeUtc);
            if (!logos.Has(key))
                logos.Save(key, File.ReadAllBytes(info.FullName));
            return logos.PathFor(key);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>TMDB's logo, downloaded the first time.</summary>
    public async Task<string?> OnlineLogoAsync(string path, CancellationToken ct)
    {
        var key = ImageCache.KeyForOnline(path);
        if (!logos.Has(key) && await TmdbImages.DownloadAsync(path, "w500", ct) is { } bytes)
            logos.Save(key, bytes);
        return logos.Has(key) ? logos.PathFor(key) : null;
    }

    /// <summary>The cached copy of an episode's picture from its folder.</summary>
    public string? LocalStill(string full) => Local(stills, full);

    /// <summary>TMDB's picture of an episode, downloaded the first time.</summary>
    public async Task<string?> OnlineStillAsync(string path, CancellationToken ct)
    {
        var key = ImageCache.KeyForOnline(path);
        if (!stills.Has(key) && await TmdbImages.DownloadAsync(path, "w300", ct) is { } bytes)
            stills.EnsureFromBytes(key, bytes);
        return stills.Has(key) ? stills.PathFor(key) : null;
    }

    private static string? Local(ImageCache cache, string full)
    {
        try
        {
            var info = new FileInfo(full);
            if (!info.Exists)
                return null;
            var key = ImageCache.KeyFor(info.FullName, info.Length, info.LastWriteTimeUtc);
            return cache.Ensure(key, info.FullName) ? cache.PathFor(key) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }
}

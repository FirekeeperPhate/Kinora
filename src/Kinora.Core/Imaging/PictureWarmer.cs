using Kinora.Core.Data;
using Kinora.Core.Models;
using Kinora.Core.Online;

namespace Kinora.Core.Imaging;

public sealed record WarmProgress(int Done, int Total, string Title);

public sealed class WarmResult
{
    public int Titles { get; set; }
    public int Pictures { get; set; }
    public bool Cancelled { get; set; }
}

/// <summary>
/// Puts in the cache every picture the movie and show pages show: backdrops, logos, the actors'
/// photos and the episodes' pictures, from the folders or (with a TMDB key) from TMDB. A scan
/// keeps only the posters; with this, a page opens without reading the library's disk for its
/// pictures. What is already in the cache is only looked at.
/// </summary>
public sealed class PictureWarmer(LibraryDatabase db, PagePictures pictures, CastPhotos cast)
{
    /// <param name="roots">The library folders that can be reached now.</param>
    public async Task<WarmResult> WarmAsync(IReadOnlyList<LibraryRoot> roots, TmdbClient? tmdb, IProgress<WarmProgress>? progress, CancellationToken ct)
    {
        var work = new List<(LibraryRoot Root, Movie? Movie, Series? Show)>();
        foreach (var root in roots)
        {
            if (root.Kind == LibraryKind.Movies)
                work.AddRange(db.GetMovies(root.Id).Select(m => (root, (Movie?)m, (Series?)null)));
            else
                work.AddRange(db.GetSeries(root.Id).Select(s => (root, (Movie?)null, (Series?)s)));
        }

        var result = new WarmResult();
        var done = 0;
        try
        {
            foreach (var (root, movie, show) in work)
            {
                ct.ThrowIfCancellationRequested();
                progress?.Report(new WarmProgress(done, work.Count, movie?.Title ?? show!.Title));
                result.Pictures += movie is not null
                    ? await WarmMovieAsync(root, movie, tmdb, ct)
                    : await WarmShowAsync(root, show!, tmdb, ct);
                result.Titles++;
                done++;
            }
            progress?.Report(new WarmProgress(done, work.Count, ""));
        }
        catch (OperationCanceledException)
        {
            result.Cancelled = true;
        }
        return result;
    }

    private async Task<int> WarmMovieAsync(LibraryRoot root, Movie movie, TmdbClient? tmdb, CancellationToken ct)
    {
        var count = await WarmArtAsync(root, movie.FanartFile, movie.OnlineFanart, movie.LogoFile, movie.OnlineLogo, ct);
        var folder = RelPath.ToFull(root.Path, movie.Folder);
        return count + await WarmCastAsync(db.GetCast(movie.Id), tmdb, series: false, movie.TmdbId, folder, ct);
    }

    private async Task<int> WarmShowAsync(LibraryRoot root, Series show, TmdbClient? tmdb, CancellationToken ct)
    {
        var count = await WarmArtAsync(root, show.FanartFile, show.OnlineFanart, show.LogoFile, show.OnlineLogo, ct);
        var folder = RelPath.ToFull(root.Path, show.Folder);
        count += await WarmCastAsync(db.GetSeriesCast(show.Id), tmdb, series: true, show.TmdbId, folder, ct);
        foreach (var episode in db.GetEpisodes(show.Id))
        {
            ct.ThrowIfCancellationRequested();
            string? got = null;
            if (episode.ThumbFile is { } local)
                got = await Task.Run(() => pictures.LocalStill(RelPath.ToIo(root.Path, local)), ct);
            if (got is null && episode.OnlineStill is { } online)
                got = await pictures.OnlineStillAsync(online, ct);
            if (got is not null)
                count++;
        }
        return count;
    }

    /// <summary>As the page does: the folder's picture, else TMDB's.</summary>
    private async Task<int> WarmArtAsync(LibraryRoot root, string? fanart, string? onlineFanart, string? logo, string? onlineLogo, CancellationToken ct)
    {
        var count = 0;
        string? backdrop = null;
        if (fanart is not null)
            backdrop = await Task.Run(() => pictures.LocalBackdrop(RelPath.ToIo(root.Path, fanart)), ct);
        if (backdrop is null && onlineFanart is not null)
            backdrop = await pictures.OnlineBackdropAsync(onlineFanart, ct);
        if (backdrop is not null)
            count++;

        string? logoFile = null;
        if (logo is not null)
            logoFile = await Task.Run(() => pictures.LocalLogo(RelPath.ToIo(root.Path, logo)), ct);
        if (logoFile is null && onlineLogo is not null)
            logoFile = await pictures.OnlineLogoAsync(onlineLogo, ct);
        if (logoFile is not null)
            count++;
        return count;
    }

    private async Task<int> WarmCastAsync(List<CastMember> members, TmdbClient? tmdb, bool series, string? tmdbId, string folder, CancellationToken ct)
    {
        if (members.Count == 0)
            return 0;
        var credits = await cast.CreditsAsync(tmdb, series, tmdbId, ct);
        var count = 0;
        foreach (var member in members)
        {
            ct.ThrowIfCancellationRequested();
            if (await cast.PhotoAsync(member, CastPhotos.Match(member, credits), folder, ct) is not null)
                count++;
        }
        return count;
    }
}

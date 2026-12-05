using Kinora.Core.Models;

namespace Kinora.Core;

/// <summary>
/// What is worth fixing in a title's folder: no poster, no plot, files the scanner couldn't place.
/// A title not identified has its own view and isn't repeated here.
/// </summary>
public static class LibraryHealth
{
    public static List<string> Problems(Movie movie)
    {
        var problems = new List<string>();
        if (movie.NeedsMatch)
            return problems;
        if (movie.ThumbKey is null)
            problems.Add("no poster");
        if (string.IsNullOrWhiteSpace(movie.Plot))
            problems.Add("no plot");
        if (movie.Folder.Length == 0)
            problems.Add("not in a folder of its own");
        else if (FolderUnlike(movie.Folder, movie.Title, movie.OriginalTitle) is { } folder)
            problems.Add(folder);
        return problems;
    }

    public static List<string> Problems(Series show, IReadOnlyCollection<(int? Season, int? Number, int? NumberEnd)> episodes)
    {
        var problems = new List<string>();
        if (show.NeedsMatch)
            return problems;
        if (episodes.Count == 0)
            problems.Add("no episodes in the folder");
        if (show.ThumbKey is null)
            problems.Add("no poster");
        if (string.IsNullOrWhiteSpace(show.Plot))
            problems.Add("no plot");
        var unplaced = episodes.Count(e => e.Season is null || e.Number is null);
        if (unplaced > 0)
            problems.Add(unplaced == 1 ? "1 file without season and episode number" : $"{unplaced} files without season and episode number");
        var twice = episodes.Where(e => e.Season is not null && e.Number is not null)
                            .SelectMany(e => Enumerable.Range(e.Number!.Value, Math.Max(1, (e.NumberEnd ?? e.Number!.Value) - e.Number!.Value + 1))
                                                       .Select(n => (Season: e.Season!.Value, Number: n)))
                            .GroupBy(k => k)
                            .Where(g => g.Count() > 1)
                            .Select(g => $"S{g.Key.Season:00}E{g.Key.Number:00}")
                            .ToList();
        if (twice.Count > 0)
            problems.Add(twice.Count <= 2 ? $"{string.Join(" and ", twice)} twice" : $"{twice.Count} episodes twice");
        if (FolderUnlike(show.Folder, show.Title, show.OriginalTitle) is { } folder)
            problems.Add(folder);
        return problems;
    }

    /// <summary>
    /// A folder whose name has no word of the title: the title may be another one, matched by an
    /// nfo that belongs elsewhere or by a search that went wrong ("VHS" that became "Adele").
    /// Only the words that say something count: not the year, numbers, articles, or the tags
    /// of a release ("1080p" is a number and a letter, "BluRay" is simply never in a title,
    /// but one shared word is enough to leave the folder alone).
    /// </summary>
    internal static string? FolderUnlike(string folder, string title, string? originalTitle)
    {
        var name = folder.Replace('\\', '/').TrimEnd('/');
        name = name[(name.LastIndexOf('/') + 1)..];
        var folderText = SearchText.Normalize(name);
        var words = Meaningful(folderText).ToList();
        // "The Evil Dead Collection" holds "Army of Darkness" too, and rightly
        if (words.Count == 0 || string.IsNullOrWhiteSpace(title) || words.Any(Collections.Contains))
            return null;
        string[] titles = [SearchText.Normalize(title), SearchText.Normalize(originalTitle)];
        if (titles.Any(t => t.Length > 0 && (words.Any(w => SearchText.Matches(t, w))
                                             || Meaningful(t).Any(w => SearchText.Matches(folderText, w)))))
            return null;
        return $"the folder \"{name}\" doesn't look like the title";
    }

    private static IEnumerable<string> Meaningful(string normalized) =>
        normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                  .Where(w => w.Length > 1 && !w.Any(char.IsDigit) && !StopWords.Contains(w));

    private static readonly HashSet<string> Collections =
        ["collection", "collections", "saga", "trilogy", "trilogia", "collezione", "boxset", "anthology", "antologia", "quadrilogy", "series"];

    private static readonly HashSet<string> StopWords =
    [
        "the", "an", "of", "and", "in", "on", "at", "to", "for", "with", "from", "by",
        "il", "lo", "la", "gli", "le", "un", "uno", "una", "di", "da", "del", "della", "dei", "delle", "ed", "con", "per",
        "der", "die", "das", "und", "les", "des", "et", "el", "los", "las", "y",
    ];

    /// <summary>"No poster, no plot".</summary>
    public static string Describe(IReadOnlyList<string> problems) =>
        problems.Count == 0 ? "" : char.ToUpperInvariant(problems[0][0]) + string.Join(", ", problems)[1..];
}

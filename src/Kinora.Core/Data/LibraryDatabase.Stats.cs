using Dapper;

namespace Kinora.Core.Data;

/// <summary>What the Statistics page reads in one go.</summary>
public sealed partial class LibraryDatabase
{
    /// <summary>Every episode of every show: only the columns the statistics count.</summary>
    public List<Models.Episode> GetAllEpisodes()
    {
        using var c = Open();
        return c.Query<Models.Episode>(
                    "SELECT id, series_id, season, number, runtime, video_size, resolution, video_codec, audio_codec, audio_channels, watched, date_added FROM episodes")
                .ToList();
    }

    /// <summary>Each actor's titles: in how many movies, in how many shows (by name, as the nfo spells it).</summary>
    public List<(string Name, int Movies, int Shows)> GetActorCounts()
    {
        using var c = Open();
        return c.Query<(string Name, int Movies, int Shows)>("""
                    SELECT name, sum(movies), sum(shows) FROM (
                        SELECT name, count(DISTINCT movie_id) AS movies, 0 AS shows FROM cast_members GROUP BY name
                        UNION ALL
                        SELECT name, 0, count(DISTINCT series_id) FROM series_cast GROUP BY name)
                    GROUP BY name
                    """)
                .ToList();
    }
}

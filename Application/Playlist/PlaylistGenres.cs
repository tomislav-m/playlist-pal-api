namespace Application.Playlist;

public record PlaylistGenre(string Name, IReadOnlyList<string> Styles);

public static class PlaylistGenres
{
    public static IReadOnlyList<PlaylistGenre> All { get; } = Array.AsReadOnly([
        Genre("alternative", "alternative rock", "indie rock", "grunge", "shoegaze"),
        Genre("ambient", "dark ambient", "drone", "downtempo"),
        Genre("blues", "delta blues", "electric blues", "blues rock"),
        Genre("classical", "baroque", "romantic", "contemporary classical"),
        Genre("country", "classic country", "country rock", "americana", "bluegrass"),
        Genre("electronic", "house", "techno", "trance", "drum and bass", "dubstep", "edm"),
        Genre("folk", "indie folk", "contemporary folk", "singer-songwriter"),
        Genre("funk", "p funk", "funk rock", "funk metal"),
        Genre("gospel", "contemporary gospel", "southern gospel"),
        Genre("hip hop", "rap", "trap", "boom bap", "conscious hip hop"),
        Genre("jazz", "bebop", "smooth jazz", "jazz fusion", "cool jazz"),
        Genre("lo-fi", "lo-fi hip hop", "lo-fi indie"),
        Genre("metal", "heavy metal", "death metal", "black metal", "progressive metal"),
        Genre("pop", "dance pop", "synthpop", "indie pop", "pop rock"),
        Genre("punk", "punk rock", "pop punk", "hardcore punk"),
        Genre("r&b", "contemporary r&b", "neo soul", "alternative r&b"),
        Genre("rock", "classic rock", "hard rock", "progressive rock", "soft rock",
            "alternative rock", "indie rock", "blues rock", "country rock", "pop rock", "punk rock"),
        Genre("soul", "classic soul", "northern soul", "psychedelic soul"),
        Genre("soundtrack", "film score", "video game soundtrack", "musical soundtrack")
    ]);

    public static HashSet<string> Expand(IEnumerable<string> genres, IEnumerable<string> styles)
    {
        var matches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in genres)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var normalized = name.Trim();
            matches.Add(normalized);
            var genre = All.FirstOrDefault(item =>
                string.Equals(item.Name, normalized, StringComparison.OrdinalIgnoreCase));
            if (genre is not null)
            {
                matches.UnionWith(genre.Styles);
            }
        }

        foreach (var style in styles)
        {
            if (!string.IsNullOrWhiteSpace(style))
            {
                matches.Add(style.Trim());
            }
        }

        return matches;
    }

    private static PlaylistGenre Genre(string name, params string[] styles) =>
        new(name, Array.AsReadOnly(styles));
}

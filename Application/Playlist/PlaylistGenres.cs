namespace Application.Playlist;

public record PlaylistGenre(string Name, IReadOnlyList<string> Styles);

public static class PlaylistGenres
{
    public static IReadOnlyList<PlaylistGenre> All { get; } = Array.AsReadOnly([
        Genre("alternative",
            "alternative dance", "alternative rock", "indie rock", "grunge",
            "shoegaze", "alternative country", "alternative folk", "alternative metal",
            "alternative pop", "britpop", "art rock", "slowcore",
            "post-grunge", "space rock", "psychedelic rock", "neo-psychedelia",
            "heavy psych", "psychedelic", "jam band", "roots rock",
            "surf rock", "garage rock", "jangle pop", "noise rock",
            "symphonic rock"),
        Genre("ambient",
            "dark ambient", "drone", "downtempo", "ambient pop",
            "ambient techno", "chillout", "chillwave", "lo-fi",
            "new age", "lounge", "easy listening", "darksynth"),
        Genre("blues",
            "delta blues", "electric blues", "blues rock", "roots rock"),
        Genre("classical",
            "baroque", "contemporary classical", "romantic classical",
            "modern classical", "baroque pop", "classical crossover", "opera", "musical",
            "orchestral", "string quartet", "symphonic prog"),
        Genre("country",
            "classic country", "country rock", "americana", "bluegrass",
            "contemporary country", "country pop", "alternative country", "rockabilly"),
        Genre("electronic",
            "progressive", "alternative dance", "chiptune", "house",
            "techno", "trance", "drum and bass", "dubstep",
            "edm", "electronica", "electro", "electro house",
            "electro-industrial", "electroclash", "acid techno", "afro house",
            "amapiano", "bass house", "bassline", "breakbeat",
            "breakcore", "breaks", "club", "dark electro",
            "deep house", "deep tech", "drumstep", "dub techno",
            "ebm", "electronic rock", "experimental electronic", "folktronica",
            "funky house", "future bass", "glitch", "hard techno",
            "hardcore techno", "hardstyle", "idm", "indietronica",
            "jungle", "liquid funk", "lo-fi house", "melodic house",
            "melodic techno", "minimal techno", "nu disco", "organic house",
            "peak time techno", "progressive electronic", "progressive house", "progressive trance",
            "psytrance", "rave", "synthwave", "tech house",
            "trap edm", "uk garage", "vaporwave", "witch house",
            "euro house", "eurodance", "dance-pop", "dance",
            "disco", "electropop", "hyperpop"),
        Genre("folk",
            "indie folk", "contemporary folk", "singer-songwriter", "alternative folk",
            "celtic", "folk metal", "folk pop", "folk punk",
            "folk rock", "neofolk", "psychedelic folk", "americana"),
        Genre("funk",
            "p-funk", "funk rock", "funk metal",
            "jazz-funk", "liquid funk", "funky house"),
        Genre("gospel",
            "contemporary gospel", "southern gospel", "contemporary christian", "christian rock"),
        Genre("hip hop",
            "rapcore", "trap", "boom bap",
            "conscious hip hop", "abstract hip hop", "alternative hip hop", "cloud rap",
            "drill", "east coast hip hop", "emo rap", "experimental hip hop",
            "gangsta rap", "grime", "hardcore hip hop", "hip hop soul",
            "horrorcore", "instrumental hip hop", "jazz rap", "lo-fi hip hop",
            "phonk", "political hip hop", "pop rap", "southern hip hop",
            "underground hip hop", "west coast hip hop", "trip hop", "trap latino"),
        Genre("jazz",
            "bebop", "smooth jazz", "jazz fusion", "cool jazz",
            "acid jazz", "avant-garde jazz", "big band", "contemporary jazz",
            "free jazz", "hard bop", "jazz pop", "jazz rock",
            "jazz-funk", "latin jazz", "nu jazz", "post-bop",
            "soul jazz", "swing", "vocal jazz"),
        Genre("lo-fi",
            "lo-fi hip hop", "lo-fi house", "bedroom pop"),
        Genre("metal",
            "heavy metal", "death metal", "black metal", "progressive metal",
            "alternative metal", "atmospheric black metal", "avant-garde metal", "blackened death metal",
            "brutal death metal", "death-doom metal", "deathcore", "deathgrind",
            "desert rock", "djent", "doom metal", "folk metal",
            "glam metal", "gothic metal", "groove metal", "grindcore",
            "industrial metal", "mathcore", "melodic black metal", "melodic death metal",
            "melodic metalcore", "metalcore", "nu metal", "post-metal",
            "power metal", "sludge metal", "speed metal", "stoner metal",
            "symphonic black metal", "symphonic metal", "technical death metal", "thrash metal"),
        Genre("pop",
            "ballad", "indie pop",
            "pop rock", "dance-pop", "synth-pop", "alternative pop",
            "art pop", "baroque pop", "bedroom pop", "bubblegum pop",
            "chamber pop", "dream pop", "electropop", "emo pop",
            "europop", "folk pop", "jangle pop", "noise pop",
            "power pop", "psychedelic pop", "teen pop", "traditional pop",
            "vaporwave", "c-pop", "cantopop", "j-pop",
            "k-pop", "mandopop", "persian pop", "schlager",
            "opm"),
        Genre("punk",
            "punk rock", "pop punk", "hardcore punk", "art punk",
            "beatdown hardcore", "folk punk", "garage punk", "horror punk",
            "melodic hardcore", "post-hardcore", "screamo", "skate punk",
            "ska punk", "emo", "midwest emo"),
        Genre("r&b",
            "contemporary r&b", "neo soul", "alternative r&b", "quiet storm",
            "blue-eyed soul", "doo-wop", "pop soul"),
        Genre("rock",
            "progressive", "rapcore", "classic rock", "hard rock",
            "progressive rock", "soft rock", "alternative rock", "indie rock",
            "blues rock", "country rock", "pop rock", "punk rock",
            "acoustic rock", "aor", "art rock", "britpop",
            "desert rock", "electronic rock", "experimental rock", "garage rock",
            "glam rock", "gothic rock", "heavy psych", "industrial rock",
            "instrumental rock", "j-rock", "jazz rock", "krautrock",
            "latin rock", "math rock", "noise rock", "post-rock",
            "psychedelic rock", "rap rock", "rock and roll", "roots rock",
            "southern rock", "space rock", "stoner rock", "surf rock",
            "symphonic rock", "post-grunge", "new wave"),
        Genre("soul",
            "northern soul", "psychedelic soul", "blue-eyed soul",
            "neo soul", "pop soul", "soul jazz", "quiet storm"),
        Genre("reggae",
            "dub", "roots reggae", "dancehall", "ska",
            "ska punk"),
        Genre("latin",
            "latin pop", "latin jazz", "latin rock", "bachata",
            "bossa nova", "cumbia", "filmi", "merengue",
            "mpb", "norteño", "ranchera", "reggaeton",
            "regional mexicano", "salsa", "sierreño", "vallenato",
            "banda sinaloense"),
        Genre("world",
            "world fusion", "afrobeat", "afrobeats", "afro house",
            "amapiano", "chanson française", "celtic", "dansband",
            "visual kei", "j-pop", "k-pop", "mandopop",
            "cantopop", "opm", "persian pop", "regional mexicano"),
        Genre("experimental",
            "avant-garde", "experimental electronic", "experimental hip hop", "experimental rock",
            "free improvisation", "free jazz", "noise", "industrial",
            "post-industrial", "industrial rock", "industrial metal", "gothic",
            "gothic rock", "gothic metal", "dark wave", "coldwave",
            "electro-industrial", "post-punk", "visual kei"),
        Genre("instrumental",
            "instrumental hip hop", "instrumental rock", "orchestral", "string quartet",
            "production music"),
        Genre("spoken word",
            "comedy"),
        Genre("children's music")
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

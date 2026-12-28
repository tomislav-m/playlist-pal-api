using System.Text.Json;
using Application.Genres;

namespace Infrastructure.Genres;

public sealed class JsonGenreDiscoveryRepository : IGenreDiscoveryRepository
{
    private readonly string directory;
    private readonly Dictionary<string, string> filesByGenre;

    public JsonGenreDiscoveryRepository(string directory)
    {
        this.directory = Path.GetFullPath(directory);
        using var stream = File.OpenRead(Path.Combine(this.directory, "index.json"));
        var index = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidDataException("Genre index must be a JSON object.");
        filesByGenre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (genre, file) in index)
        {
            if (string.IsNullOrWhiteSpace(genre) || string.IsNullOrWhiteSpace(file)
                || file.Contains('/') || file.Contains('\\') || file != Path.GetFileName(file)
                || !file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Each genre must have a name and a JSON filename.");
            }
            if (!filesByGenre.TryAdd(genre.Trim(), file))
            {
                throw new InvalidDataException($"Duplicate genre in index: {genre}");
            }
        }
    }

    public IReadOnlyList<string> GetGenres() =>
        filesByGenre.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray();

    public IReadOnlyList<string> GetRandomArtistIds(IReadOnlyCollection<string> genres, GenreMatch match, int limit)
    {
        var files = ResolveFiles(genres, match, limit);
        HashSet<string>? candidates = null;
        foreach (var file in files)
        {
            using var stream = File.OpenRead(Path.Combine(directory, file));
            var artists = JsonSerializer.Deserialize<string[]>(stream)
                ?? throw new InvalidDataException($"Invalid genre file: {file}");
            candidates = Combine(candidates, artists, match);
            if (match == GenreMatch.All && candidates.Count == 0)
            {
                return [];
            }
        }
        return Sample(candidates, limit);
    }

    public async Task<IReadOnlyList<string>> GetRandomArtistIdsAsync(
        IReadOnlyCollection<string> genres, GenreMatch match, int limit, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var files = ResolveFiles(genres, match, limit);
        HashSet<string>? candidates = null;
        foreach (var file in files)
        {
            await using var stream = new FileStream(Path.Combine(directory, file), FileMode.Open,
                FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var artists = await JsonSerializer.DeserializeAsync<string[]>(stream, cancellationToken: cancellationToken)
                ?? throw new InvalidDataException($"Invalid genre file: {file}");
            candidates = Combine(candidates, artists, match);
            if (match == GenreMatch.All && candidates.Count == 0)
            {
                return [];
            }
        }
        return Sample(candidates, limit);
    }

    private IReadOnlyList<string> ResolveFiles(IReadOnlyCollection<string> genres, GenreMatch match, int limit)
    {
        ArgumentNullException.ThrowIfNull(genres);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        if (!Enum.IsDefined(match))
        {
            throw new ArgumentOutOfRangeException(nameof(match));
        }

        var files = new List<string>();
        foreach (var name in genres.Where(name => !string.IsNullOrWhiteSpace(name))
                     .Select(name => name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (filesByGenre.TryGetValue(name, out var file))
            {
                files.Add(file);
            }
            else if (match == GenreMatch.All)
            {
                return [];
            }
        }
        return files;
    }

    private static HashSet<string> Combine(HashSet<string>? candidates, string[] artists, GenreMatch match)
    {
        var valid = artists.Where(id => !string.IsNullOrWhiteSpace(id));
        if (candidates is null)
        {
            return new HashSet<string>(valid, StringComparer.Ordinal);
        }
        if (match == GenreMatch.Any)
        {
            candidates.UnionWith(valid);
        }
        else
        {
            candidates.IntersectWith(valid);
        }
        return candidates;
    }

    private static IReadOnlyList<string> Sample(HashSet<string>? candidates, int limit)
    {
        if (candidates is null || candidates.Count == 0)
        {
            return [];
        }
        if (limit < candidates.Count / 2)
        {
            var positions = new HashSet<int>();
            while (positions.Count < limit)
            {
                positions.Add(Random.Shared.Next(candidates.Count));
            }
            var selected = new List<string>(limit);
            var index = 0;
            foreach (var artist in candidates)
            {
                if (positions.Contains(index++))
                {
                    selected.Add(artist);
                }
            }
            var sample = selected.ToArray();
            Random.Shared.Shuffle(sample);
            return sample;
        }
        var result = candidates.ToArray();
        Random.Shared.Shuffle(result);
        return result.Length <= limit ? result : result[..limit];
    }
}

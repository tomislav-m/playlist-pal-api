using System.Text.Json;
using Application.Genres;

namespace Infrastructure.Genres;

public sealed class JsonGenreDiscoveryRepository : IGenreDiscoveryRepository
{
    // SB19 has unusually high community vote counts. Limit its discovery weight
    // while leaving the source data intact.
    private static readonly IReadOnlyDictionary<string, int> VoteCaps = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["3g7vYcdDXnqnDKYFwqXBJP"] = 40
    };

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
                throw new InvalidDataException("Each genre must have a name and a JSON filename.");
            if (!filesByGenre.TryAdd(genre.Trim(), file))
                throw new InvalidDataException($"Duplicate genre in index: {genre}");
        }
    }

    public IReadOnlyList<string> GetGenres() =>
        filesByGenre.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray();

    public IReadOnlyList<string> GetRandomArtistIds(IReadOnlyCollection<string> genres, GenreMatch match, int limit)
    {
        var files = ResolveFiles(genres, match, limit);
        Dictionary<string, int>? candidates = null;
        foreach (var file in files)
        {
            using var stream = File.OpenRead(Path.Combine(directory, file));
            using var document = JsonDocument.Parse(stream);
            candidates = Combine(candidates, ReadArtists(document.RootElement, file), match);
            if (match == GenreMatch.All && candidates.Count == 0) return [];
        }
        return Sample(candidates, limit);
    }

    public async Task<IReadOnlyList<string>> GetRandomArtistIdsAsync(
        IReadOnlyCollection<string> genres, GenreMatch match, int limit, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var files = ResolveFiles(genres, match, limit);
        Dictionary<string, int>? candidates = null;
        foreach (var file in files)
        {
            await using var stream = new FileStream(Path.Combine(directory, file), FileMode.Open,
                FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            candidates = Combine(candidates, ReadArtists(document.RootElement, file), match);
            if (match == GenreMatch.All && candidates.Count == 0) return [];
        }
        cancellationToken.ThrowIfCancellationRequested();
        return Sample(candidates, limit);
    }

    private IReadOnlyList<string> ResolveFiles(IReadOnlyCollection<string> genres, GenreMatch match, int limit)
    {
        ArgumentNullException.ThrowIfNull(genres);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        if (!Enum.IsDefined(match)) throw new ArgumentOutOfRangeException(nameof(match));
        var files = new List<string>();
        foreach (var name in genres.Where(name => !string.IsNullOrWhiteSpace(name))
                     .Select(name => name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (filesByGenre.TryGetValue(name, out var file)) files.Add(file);
            else if (match == GenreMatch.All) return [];
        }
        return files;
    }

    private static Dictionary<string, int> ReadArtists(JsonElement root, string file)
    {
        if (root.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Invalid genre file: {file}");
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in root.EnumerateArray())
        {
            string? id;
            var votes = 0;
            if (item.ValueKind == JsonValueKind.String) id = item.GetString();
            else if (item.ValueKind == JsonValueKind.Object)
            {
                id = item.TryGetProperty("id", out var value) && value.ValueKind == JsonValueKind.String
                    ? value.GetString() : null;
                if (item.TryGetProperty("votes", out var count) && count.ValueKind == JsonValueKind.Number
                    && count.TryGetInt32(out var number)) votes = Math.Max(0, number);
            }
            else throw new InvalidDataException($"Invalid artist entry in {file}");
            if (!string.IsNullOrWhiteSpace(id))
                result[id] = Math.Max(result.GetValueOrDefault(id), votes);
        }
        return result;
    }

    private static Dictionary<string, int> Combine(Dictionary<string, int>? candidates,
        Dictionary<string, int> artists, GenreMatch match)
    {
        if (candidates is null) return artists;
        if (match == GenreMatch.Any)
        {
            foreach (var (id, votes) in artists)
                candidates[id] = Math.Max(candidates.GetValueOrDefault(id), votes);
        }
        else
        {
            foreach (var id in candidates.Keys.ToArray())
            {
                if (!artists.TryGetValue(id, out var votes)) candidates.Remove(id);
                else candidates[id] = Math.Max(candidates[id], votes);
            }
        }
        return candidates;
    }

    private static IReadOnlyList<string> Sample(Dictionary<string, int>? candidates, int limit)
    {
        if (candidates is null || candidates.Count == 0) return [];
        // Exponential sampling without replacement. Square-root weights soften large vote differences.
        return candidates.Select(pair => (pair.Key, Rank: -Math.Log(1 - Random.Shared.NextDouble())
                / Math.Sqrt(1.0 + Math.Min(pair.Value, VoteCaps.GetValueOrDefault(pair.Key, int.MaxValue)))))
            .OrderBy(item => item.Rank).Take(limit).Select(item => item.Key).ToArray();
    }
}

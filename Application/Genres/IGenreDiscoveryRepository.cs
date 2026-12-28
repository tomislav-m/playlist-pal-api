namespace Application.Genres;

public enum GenreMatch
{
    Any,
    All
}

public interface IGenreDiscoveryRepository
{
    IReadOnlyList<string> GetGenres();
    IReadOnlyList<string> GetRandomArtistIds(IReadOnlyCollection<string> genres, GenreMatch match, int limit);
    Task<IReadOnlyList<string>> GetRandomArtistIdsAsync(IReadOnlyCollection<string> genres, GenreMatch match, int limit, CancellationToken cancellationToken = default);
}

using Application.Genres;
using Infrastructure.Genres;
using Xunit;

namespace GenreDiscovery.Tests;

public sealed class GenreDiscoveryTests
{
    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
    private static IGenreDiscoveryRepository CreateRepository() => new JsonGenreDiscoveryRepository(Fixture("valid"));

    [Fact]
    public void ListsGenresAndMatchesWithoutCaseSensitivity()
    {
        var repository = CreateRepository();
        Assert.Equal(new[] { "empty", "jazz", "rock" }, repository.GetGenres());
        var result = repository.GetRandomArtistIds([" JAZZ ", "rock"], GenreMatch.Any, 10);
        Assert.Equal(new[] { "a", "b", "c" }, result.Order());
        Assert.Equal("b", Assert.Single(repository.GetRandomArtistIds(["jazz", "rock"], GenreMatch.All, 10)));
    }

    [Fact]
    public void HandlesUnknownGenresAndEmptyResults()
    {
        var repository = CreateRepository();
        Assert.Empty(repository.GetRandomArtistIds(["jazz", "unknown"], GenreMatch.All, 10));
        Assert.Equal(2, repository.GetRandomArtistIds(["jazz", "unknown"], GenreMatch.Any, 10).Count);
        Assert.Empty(repository.GetRandomArtistIds([], GenreMatch.Any, 10));
        Assert.Empty(repository.GetRandomArtistIds(["empty"], GenreMatch.Any, 10));
    }

    [Fact]
    public void LimitsUniqueResultsAndValidatesArguments()
    {
        var repository = CreateRepository();
        Assert.Single(repository.GetRandomArtistIds(["jazz", "rock"], GenreMatch.Any, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => repository.GetRandomArtistIds(["jazz"], GenreMatch.Any, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => repository.GetRandomArtistIds(["jazz"], (GenreMatch)99, 1));
    }

    [Fact]
    public void RejectsInvalidIndex()
    {
        Assert.Throws<InvalidDataException>(() => new JsonGenreDiscoveryRepository(Fixture("invalid")));
    }

    [Fact]
    public async Task AsyncQueriesMatchAndSupportCancellation()
    {
        var repository = CreateRepository();
        var result = await repository.GetRandomArtistIdsAsync(["jazz", "rock"], GenreMatch.All, 10);
        Assert.Equal("b", Assert.Single(result));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            repository.GetRandomArtistIdsAsync(["jazz"], GenreMatch.Any, 1, new CancellationToken(true)));
    }

    [Fact]
    public void FavorsArtistsWithMoreGenreVotes()
    {
        var repository = new JsonGenreDiscoveryRepository(Fixture("weighted"));
        var popular = Enumerable.Range(0, 200).Count(_ =>
            repository.GetRandomArtistIds(["rock"], GenreMatch.Any, 1)[0] == "popular");
        Assert.True(popular > 175);
    }
}

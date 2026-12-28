using Application.DTOs;
using Application.Genres;
using Application.Interfaces;
using Application.Playlist.Commands;
using System.Runtime.CompilerServices;
using Xunit;

namespace GenreDiscovery.Tests;

public sealed class PlaylistDiscoveryTests
{
    [Fact]
    public async Task DiscoveryUsesLocalIdsAndFetchesArtistById()
    {
        var artists = new FakeArtists();
        var genres = new FakeGenres(["artist-1"]);
        var handler = new GeneratePlaylist.Handler(new FakePlaylists(), new FakeUser(), artists, genres);

        var result = await handler.Handle(new GeneratePlaylist.Command
        {
            PlaylistName = "Test",
            Size = 1,
            Filter = new GeneratePlaylistFilter { Genres = ["jazz"], DiscoveryMode = PlaylistDiscoveryMode.Discovery }
        }, CancellationToken.None);

        Assert.Contains("jazz", genres.Requested);
        Assert.Equal("artist-1", artists.RequestedId);
        Assert.True(result.IncludesDiscoveredArtists);
        Assert.Single(result.Tracks);
    }

    [Fact]
    public async Task NoLocalMatchesSkipsArtistLookup()
    {
        var artists = new FakeArtists();
        var handler = new GeneratePlaylist.Handler(new FakePlaylists(), new FakeUser(), artists, new FakeGenres([]));
        var result = await handler.Handle(new GeneratePlaylist.Command
        {
            PlaylistName = "Test",
            Size = 1,
            Filter = new GeneratePlaylistFilter { Genres = ["jazz"], DiscoveryMode = PlaylistDiscoveryMode.Discovery }
        }, CancellationToken.None);

        Assert.Null(artists.RequestedId);
        Assert.Empty(result.Tracks);
    }

    private sealed class FakeGenres(string[] ids) : IGenreDiscoveryRepository
    {
        public IReadOnlyCollection<string> Requested { get; private set; } = [];
        public IReadOnlyList<string> GetGenres() => ["jazz"];
        public IReadOnlyList<string> GetRandomArtistIds(IReadOnlyCollection<string> genres, GenreMatch match, int limit) => ids;
        public Task<IReadOnlyList<string>> GetRandomArtistIdsAsync(IReadOnlyCollection<string> genres, GenreMatch match,
            int limit, CancellationToken cancellationToken = default)
        {
            Requested = genres;
            return Task.FromResult<IReadOnlyList<string>>(ids);
        }
    }

    private sealed class FakeArtists : ISpotifyArtistService
    {
        public string? RequestedId { get; private set; }
        public async IAsyncEnumerable<ArtistSimpleDto> GetArtistsByIds(
            IEnumerable<string> ids, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            foreach (var id in ids)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RequestedId = id;
                yield return new ArtistSimpleDto { SpotifyId = id, Name = "Artist", ImageUrl = "" };
            }
        }
        public Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(ArtistSimpleDto artist, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<TrackSimpleDto>>([new TrackSimpleDto
            {
                Id = "track", Title = "Track", ArtistName = artist.Name, Uri = "spotify:track:track",
                AlbumTitle = "Album", AlbumCover = "", DurationMs = 1000
            }]);
        public Task<IEnumerable<TrackSimpleDto>> GetRandomAlbumTracks(ArtistSimpleDto artist, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
        public Task<IEnumerable<ArtistSimpleDto>> GetArtistsByName(string name, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeUser : ISpotifyUserService
    {
        public Task<IEnumerable<ArtistSimpleDto>> GetUserArtistsHistory(string? timeRange, int limit = 50,
            CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<ArtistSimpleDto>>([]);
        public Task<IEnumerable<TrackDto>> GetUserTracksHistory(string? timeRange, int limit = 50,
            CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakePlaylists : ISpotifyPlaylistService
    {
        public Task<PlaylistDto> CreatePlaylist(CreatePlaylistRequestDto request, CancellationToken cancellationToken) =>
            Task.FromResult(new PlaylistDto { Id = "playlist", Name = request.PlaylistName, Tracks = request.Tracks });
        public Task AddToPlaylist(string playlistId, IEnumerable<string> trackUri, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }
}

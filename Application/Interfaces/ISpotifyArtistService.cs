using Application.DTOs;

namespace Application.Interfaces;

public interface ISpotifyArtistService
{
    Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(ArtistSimpleDto artist, CancellationToken cancellationToken);
    Task<IEnumerable<TrackSimpleDto>> GetRandomAlbumTracks(ArtistSimpleDto artist, CancellationToken cancellationToken);
    Task<IEnumerable<ArtistSimpleDto>> GetArtistsByName(string name, CancellationToken cancellationToken);
    IAsyncEnumerable<ArtistSimpleDto> SearchArtistsByGenres(
        IEnumerable<string> genres, CancellationToken cancellationToken);
}

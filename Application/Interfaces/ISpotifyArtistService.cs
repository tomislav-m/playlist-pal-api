using Application.DTOs;

namespace Application.Interfaces;

public interface ISpotifyArtistService
{
    Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(string artistId, CancellationToken cancellationToken);
    Task<IEnumerable<ArtistSimpleDto>> GetArtistsByName(string name, CancellationToken cancellationToken);
}

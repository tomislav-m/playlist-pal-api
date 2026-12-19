using Application.DTOs;
using Application.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using SpotifyAPI.Web;

namespace Infrastructure.Spotify;

public class SpotifyArtistService(IHttpContextAccessor contextAccessor, IMapper mapper)
    : SpotifyBaseService(contextAccessor, mapper), ISpotifyArtistService
{
    public async Task<IEnumerable<ArtistSimpleDto>> GetArtistsByName(string name, CancellationToken cancellationToken)
    {
        var response = await SpotifyClient.Search.Item(
            new SearchRequest(SearchRequest.Types.Artist, name) { Market = MarketUS, Limit = 10 }, cancellationToken);
        return response.Artists?.Items is not null
            ? Mapper.ProjectTo<ArtistSimpleDto>(response.Artists.Items.AsQueryable())
            : Array.Empty<ArtistSimpleDto>();
    }

    public async Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(string artistId, CancellationToken cancellationToken)
    {
        var artist = await SpotifyClient.Artists.Get(artistId, cancellationToken);
        var response = await SpotifyClient.Search.Item(
            new SearchRequest(SearchRequest.Types.Track, "artist:" + (char)34 + artist.Name + (char)34)
            {
                Market = MarketUS,
                Limit = 10
            }, cancellationToken);

        // Search can return similarly named artists.
        var tracks = response.Tracks?.Items?.Where(track => track.Artists.Any(a => a.Id == artistId))
            ?? Enumerable.Empty<FullTrack>();
        return Mapper.ProjectTo<TrackSimpleDto>(tracks.AsQueryable());
    }
}

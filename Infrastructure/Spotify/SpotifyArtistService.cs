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

    public async Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(ArtistSimpleDto artist, CancellationToken cancellationToken)
    {
        var response = await SpotifyClient.Search.Item(
            new SearchRequest(SearchRequest.Types.Track, "artist:" + (char)34 + artist.Name + (char)34)
            {
                Market = MarketUS,
                Limit = 10
            }, cancellationToken);

        // Search can return similarly named artists.
        var tracks = response.Tracks?.Items?.Where(track => track.Artists.Any(a => a.Id == artist.SpotifyId))
            ?? [];
        return Mapper.ProjectTo<TrackSimpleDto>(tracks.AsQueryable());
    }

    public async Task<IEnumerable<TrackSimpleDto>> GetRandomAlbumTracks(
        ArtistSimpleDto artist, CancellationToken cancellationToken)
    {
        var albums = await SpotifyClient.Artists.GetAlbums(artist.SpotifyId, new ArtistsAlbumsRequest
        {
            IncludeGroupsParam = ArtistsAlbumsRequest.IncludeGroups.Album,
            Market = MarketUS,
            Limit = 10
        }, cancellationToken);

        var total = albums.Total.GetValueOrDefault();
        if (albums.Items is null || albums.Items.Count == 0 || total <= 0)
            return [];

        var offset = Random.Shared.Next(total);
        SimpleAlbum? album;
        if (offset < albums.Items.Count)
        {
            album = albums.Items[offset];
        }
        else
        {
            var page = await SpotifyClient.Artists.GetAlbums(artist.SpotifyId, new ArtistsAlbumsRequest
            {
                IncludeGroupsParam = ArtistsAlbumsRequest.IncludeGroups.Album,
                Market = MarketUS,
                Limit = 1,
                Offset = offset
            }, cancellationToken);
            album = page.Items?.FirstOrDefault();
        }

        if (album is null || string.IsNullOrEmpty(album.Id))
            return [];

        var tracks = new List<TrackSimpleDto>();
        var trackOffset = 0;
        while (true)
        {
            var page = await SpotifyClient.Albums.GetTracks(album.Id, new AlbumTracksRequest
            {
                Market = MarketUS,
                Limit = 50,
                Offset = trackOffset
            }, cancellationToken);

            if (page.Items is null || page.Items.Count == 0)
                break;

            foreach (var track in page.Items.Where(track => track.Artists.Any(a => a.Id == artist.SpotifyId)))
            {
                tracks.Add(new TrackSimpleDto
                {
                    Id = track.Id,
                    Title = track.Name,
                    ArtistName = track.Artists.FirstOrDefault()?.Name ?? string.Empty,
                    Uri = track.Uri,
                    DurationMs = track.DurationMs,
                    AlbumTitle = album.Name,
                    AlbumCover = album.Images?.FirstOrDefault()?.Url ?? string.Empty
                });
            }

            if (string.IsNullOrEmpty(page.Next))
                break;

            trackOffset += page.Items.Count;
        }

        return tracks;
    }
}

using Application.DTOs;
using Application.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using SpotifyAPI.Web;
using System.Runtime.CompilerServices;

namespace Infrastructure.Spotify;

public class SpotifyArtistService(IHttpContextAccessor contextAccessor, IMapper mapper)
    : SpotifyBaseService(contextAccessor, mapper), ISpotifyArtistService
{
    public async Task<IEnumerable<ArtistSimpleDto>> GetArtistsByName(string name, CancellationToken cancellationToken)
    {
        var response = await SpotifyClient.Search.Item(
            new SearchRequest(SearchRequest.Types.Artist, name) { Limit = 10 }, cancellationToken);
        return response.Artists?.Items is not null
            ? Mapper.ProjectTo<ArtistSimpleDto>(response.Artists.Items.AsQueryable())
            : Array.Empty<ArtistSimpleDto>();
    }

    public async IAsyncEnumerable<ArtistSimpleDto> GetArtistsByIds(
        IEnumerable<string> ids, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        const int batchSize = 50;
        var batches = ids.Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal).Chunk(batchSize);
        foreach (var batch in batches)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await SpotifyClient.Artists.GetSeveral(new ArtistsRequest(batch.ToList()), cancellationToken);
            foreach (var artist in response.Artists ?? [])
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (artist is not null && !string.IsNullOrWhiteSpace(artist.Id))
                {
                    yield return Mapper.Map<ArtistSimpleDto>(artist);
                }
            }
        }
    }

    public async Task<IEnumerable<TrackSimpleDto>> GetArtistTracks(ArtistSimpleDto artist, CancellationToken cancellationToken)
    {
        var response = await SpotifyClient.Search.Item(
            new SearchRequest(SearchRequest.Types.Track, "artist:" + (char)34 + artist.Name + (char)34)
            {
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
            Limit = 10
        }, cancellationToken);

        var total = albums.Total.GetValueOrDefault();
        if (albums.Items is null || albums.Items.Count == 0 || total <= 0)
        {
            return [];
        }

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
                Limit = 1,
                Offset = offset
            }, cancellationToken);
            album = page.Items?.FirstOrDefault();
        }

        if (album is null || string.IsNullOrEmpty(album.Id))
        {
            return [];
        }

        var tracks = new List<TrackSimpleDto>();
        var trackOffset = 0;
        while (true)
        {
            var page = await SpotifyClient.Albums.GetTracks(album.Id, new AlbumTracksRequest
            {
                Limit = 50,
                Offset = trackOffset
            }, cancellationToken);

            if (page.Items is null || page.Items.Count == 0)
            {
                break;
            }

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
            {
                break;
            }

            trackOffset += page.Items.Count;
        }

        return tracks;
    }
}

using Application.DTOs;
using Application.Interfaces;
using MediatR;

namespace Application.Playlist.Commands;

public class GeneratePlaylist
{
    public record Command : IRequest<PlaylistDto>
    {
        public required string PlaylistName { get; init; }
        public bool IsPrivate { get; init; }
        public int Size { get; init; } = 20;
        public required GeneratePlaylistFilter Filter { get; init; }
    }

    public class Handler(
        ISpotifyPlaylistService spotifyPlaylistService,
        ISpotifyUserService spotifyUserService,
        ISpotifyArtistService spotifyArtistService)
        : IRequestHandler<Command, PlaylistDto>
    {
        public async Task<PlaylistDto> Handle(Command request, CancellationToken cancellationToken)
        {
            var tracks = await GetTracks(request.Filter, request.Size, cancellationToken);

            return await spotifyPlaylistService.CreatePlaylist(new CreatePlaylistRequestDto
            {
                PlaylistName = request.PlaylistName,
                IsPublic = !request.IsPrivate,
                Tracks = tracks.ToList()
            }, cancellationToken);
        }

        private async Task<IEnumerable<TrackSimpleDto>> GetTracks(
            GeneratePlaylistFilter? filter, int playlistSize, CancellationToken cancellationToken)
        {
            if (playlistSize <= 0)
                return [];

            var artists = (await spotifyUserService.GetUserArtistsHistory(filter?.TimeRange, 50, cancellationToken))
                .Shuffle().ToList();
            var candidates = new List<TrackSimpleDto>();
            var seen = new HashSet<string>();

            foreach (var artist in artists)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var tracks = await spotifyArtistService.GetArtistTracks(artist.SpotifyId, cancellationToken);
                foreach (var track in tracks.Shuffle())
                {
                    if (seen.Add(track.Id))
                        candidates.Add(track);
                    if (candidates.Count >= playlistSize)
                        return candidates.Shuffle().ToList();
                }
            }

            return candidates.Shuffle().ToList();
        }
    }
}

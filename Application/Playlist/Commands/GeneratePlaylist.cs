using Application.DTOs;
using Application.Interfaces;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Application.Playlist.Commands;

public class GeneratePlaylist
{
    public record Command : IRequest<PlaylistDto>
    {
        public required string PlaylistName { get; init; }
        public bool IsPrivate { get; init; }
        [Range(1, int.MaxValue)]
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
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Size);
            if (request.Filter is not null && !Enum.IsDefined(request.Filter.Popularity))
                throw new ArgumentOutOfRangeException(nameof(request.Filter.Popularity));
            var tracks = await GetTracks(request.Filter, request.Size, cancellationToken);

            return await spotifyPlaylistService.CreatePlaylist(new CreatePlaylistRequestDto
            {
                PlaylistName = request.PlaylistName,
                IsPublic = !request.IsPrivate,
                Tracks = [.. tracks]
            }, cancellationToken);
        }

        private async Task<IEnumerable<TrackSimpleDto>> GetTracks(
            GeneratePlaylistFilter? filter, int playlistSize, CancellationToken cancellationToken)
        {
            var artists = (await spotifyUserService.GetUserArtistsHistory(filter?.TimeRange, 50, cancellationToken))
                .Shuffle().ToList();
            var selectedGenres = PlaylistGenres.Expand(filter?.Genres ?? [], filter?.Styles ?? []);
            if (selectedGenres.Count > 0)
                artists = artists.Where(artist => artist.Genres.Any(genre =>
                    !string.IsNullOrWhiteSpace(genre) && selectedGenres.Contains(genre.Trim()))).ToList();
            var candidates = new List<TrackSimpleDto>();
            var seenIds = new HashSet<string>();
            var seenSongs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var artistCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var balancedCapacity = 0;

            for (var index = 0; index < artists.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var artist = artists[index];
                var useAlbum = filter?.Popularity switch
                {
                    PlaylistPopularity.Obscure => true,
                    PlaylistPopularity.Balanced => index % 2 == 1,
                    _ => false
                };
                var tracks = useAlbum
                    ? await spotifyArtistService.GetRandomAlbumTracks(artist, cancellationToken)
                    : await spotifyArtistService.GetArtistTracks(artist, cancellationToken);
                foreach (var track in tracks.Shuffle())
                {
                    if (string.IsNullOrWhiteSpace(track.Id) || !seenIds.Add(track.Id))
                        continue;

                    var songKey = Normalize(track.ArtistName) + "\0" + NormalizeTitle(track.Title);
                    if (!seenSongs.Add(songKey))
                        continue;

                    candidates.Add(track);
                    var artistKey = Normalize(track.ArtistName);
                    var count = artistCounts.GetValueOrDefault(artistKey);
                    artistCounts[artistKey] = count + 1;
                    if (count < 2)
                        balancedCapacity++;
                }

                if (balancedCapacity >= playlistSize)
                    break;
            }

            return SelectBalanced(candidates, playlistSize);
        }

        private static string Normalize(string value) =>
            Regex.Replace(value.Trim(), @"\s+", " ");

        private static string NormalizeTitle(string title) =>
            Normalize(Regex.Replace(title,
                @"\s*(?:\((?:\d{4}\s+)?remaster(?:ed)?(?:\s+\d{4})?\)|\[(?:\d{4}\s+)?remaster(?:ed)?(?:\s+\d{4})?\]|\s+-\s+(?:\d{4}\s+)?remaster(?:ed)?(?:\s+\d{4})?)$",
                "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

        private static List<TrackSimpleDto> SelectBalanced(List<TrackSimpleDto> candidates, int size)
        {
            var groups = candidates.GroupBy(track => Normalize(track.ArtistName), StringComparer.OrdinalIgnoreCase)
                .Select(group => new Queue<TrackSimpleDto>(group.Shuffle())).ToList();
            var selected = new List<TrackSimpleDto>();
            Queue<TrackSimpleDto>? lastGroup = null;

            // Take up to two per artist first, then use remaining tracks if needed.
            while (selected.Count < size && groups.Any(group => group.Count > 0))
            {
                var order = groups.Where(group => group.Count > 0).Shuffle().ToList();
                if (order.Count > 1 && order[0] == lastGroup)
                    (order[0], order[1]) = (order[1], order[0]);

                foreach (var group in order)
                {
                    if (selected.Count >= size)
                        break;
                    selected.Add(group.Dequeue());
                    lastGroup = group;
                }
            }

            return selected;
        }
    }
}

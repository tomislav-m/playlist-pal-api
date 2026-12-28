using Application.DTOs;
using Application.Genres;
using Application.Interfaces;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Application.Playlist.Commands;

public class GeneratePlaylist
{
    public record Command : IRequest<PlaylistDto>
    {
        public const int MaxSize = 100;

        public required string PlaylistName { get; init; }
        public bool IsPrivate { get; init; }
        [Range(1, MaxSize)]
        public int Size { get; init; } = 20;
        public required GeneratePlaylistFilter Filter { get; init; }
    }

    public class Handler(
        ISpotifyPlaylistService spotifyPlaylistService,
        ISpotifyUserService spotifyUserService,
        ISpotifyArtistService spotifyArtistService,
        IGenreDiscoveryRepository genreDiscoveryRepository)
        : IRequestHandler<Command, PlaylistDto>
    {
        public async Task<PlaylistDto> Handle(Command request, CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Size);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(request.Size, Command.MaxSize);
            if (request.Filter is not null && !Enum.IsDefined(request.Filter.Popularity))
            {
                throw new ArgumentOutOfRangeException(nameof(request.Filter.Popularity));
            }

            if (request.Filter is not null && !Enum.IsDefined(request.Filter.DiscoveryMode))
            {
                throw new ArgumentOutOfRangeException(nameof(request.Filter.DiscoveryMode));
            }

            var (tracks, includesDiscoveredArtists) = await GetTracks(request.Filter, request.Size, cancellationToken);

            var playlist = await spotifyPlaylistService.CreatePlaylist(new CreatePlaylistRequestDto
            {
                PlaylistName = request.PlaylistName,
                IsPublic = !request.IsPrivate,
                Tracks = [.. tracks]
            }, cancellationToken);

            return playlist with { IncludesDiscoveredArtists = includesDiscoveredArtists };
        }

        private async Task<(List<TrackSimpleDto> Tracks, bool IncludesDiscoveredArtists)> GetTracks(
            GeneratePlaylistFilter? filter, int playlistSize, CancellationToken cancellationToken)
        {
            var artists = (await spotifyUserService.GetUserArtistsHistory(filter?.TimeRange, 50, cancellationToken))
                .Shuffle().ToList();
            var consideredArtistIds = artists.Select(artist => artist.SpotifyId).ToHashSet();
            var selectedGenres = PlaylistGenres.Expand(filter?.Genres ?? [], filter?.Styles ?? []);
            var discoveryGenres = selectedGenres.Count > 0
                ? selectedGenres
                : artists.SelectMany(artist => artist.Genres)
                    .Where(genre => !string.IsNullOrWhiteSpace(genre))
                    .Distinct(StringComparer.OrdinalIgnoreCase).Shuffle().Take(5)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (discoveryGenres.Count == 0)
            {
                discoveryGenres = PlaylistGenres.All.Select(genre => genre.Name)
                    .Shuffle().Take(5).ToHashSet(StringComparer.OrdinalIgnoreCase);
            }

            var mode = filter?.DiscoveryMode ?? PlaylistDiscoveryMode.Familiar;
            if (selectedGenres.Count > 0)
            {
                artists =
                [
                    .. artists.Where(artist => MatchesGenres(artist, selectedGenres))
                ];
            }

            var candidates = new List<TrackSimpleDto>();
            var seenIds = new HashSet<string>();
            var discoveredTrackIds = new HashSet<string>();
            var seenSongs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var artistIndex = 0;
            async Task AddArtistTracks(ArtistSimpleDto artist, bool discovered = false)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var useAlbum = filter?.Popularity switch
                {
                    PlaylistPopularity.Obscure => true,
                    PlaylistPopularity.Balanced => artistIndex % 2 == 1,
                    _ => false
                };
                artistIndex++;
                var tracks = useAlbum
                    ? await spotifyArtistService.GetRandomAlbumTracks(artist, cancellationToken)
                    : await spotifyArtistService.GetArtistTracks(artist, cancellationToken);
                foreach (var track in tracks.Shuffle())
                {
                    // Spotify does not provide a reliable live-recording flag.
                    if ((filter?.ExcludeLiveTracks ?? true) &&
                        (IsLiveTitle(track.Title) || IsLiveTitle(track.AlbumTitle)))
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(track.Id) || !seenIds.Add(track.Id))
                    {
                        continue;
                    }

                    var songKey = Normalize(track.ArtistName) + "\0" + NormalizeTitle(track.Title);
                    if (!seenSongs.Add(songKey))
                    {
                        continue;
                    }

                    candidates.Add(track);
                    if (discovered)
                    {
                        discoveredTrackIds.Add(track.Id);
                    }
                }
            }

            int Capacity(bool discovered) => candidates
                .Where(track => discoveredTrackIds.Contains(track.Id) == discovered)
                .GroupBy(track => Normalize(track.ArtistName), StringComparer.OrdinalIgnoreCase)
                .Sum(group => Math.Min(2, group.Count()));

            var familiarTarget = mode switch
            {
                PlaylistDiscoveryMode.Mixed => playlistSize / 2,
                PlaylistDiscoveryMode.Discovery => 0,
                _ => playlistSize
            };
            var familiarIndex = 0;
            while (familiarIndex < artists.Count && Capacity(false) < familiarTarget)
            {
                await AddArtistTracks(artists[familiarIndex++]);
            }

            var shouldDiscover = mode != PlaylistDiscoveryMode.Familiar ||
                (selectedGenres.Count > 0 && candidates.Count < playlistSize);
            if (shouldDiscover)
            {
                var discoveryTarget = mode == PlaylistDiscoveryMode.Discovery
                    ? playlistSize
                    : playlistSize - Math.Min(familiarTarget, Capacity(false));
                var artistIds = await genreDiscoveryRepository.GetRandomArtistIdsAsync(
                    discoveryGenres, GenreMatch.Any, Math.Max(100, playlistSize * 10), cancellationToken);
                var newArtistIds = artistIds.Where(id => !consideredArtistIds.Contains(id));
                await foreach (var artist in spotifyArtistService.GetArtistsByIds(newArtistIds, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!consideredArtistIds.Add(artist.SpotifyId))
                    {
                        continue;
                    }

                    await AddArtistTracks(artist, discovered: true);
                    if (Capacity(true) >= discoveryTarget)
                    {
                        break;
                    }
                }
            }

            List<TrackSimpleDto> selected;
            if (mode == PlaylistDiscoveryMode.Mixed)
            {
                // Fill any discovery shortfall from the remaining familiar artists.
                while (familiarIndex < artists.Count && Capacity(false) + Capacity(true) < playlistSize)
                {
                    await AddArtistTracks(artists[familiarIndex++]);
                }

                var familiar = candidates.Where(track => !discoveredTrackIds.Contains(track.Id)).ToList();
                var discovered = candidates.Where(track => discoveredTrackIds.Contains(track.Id)).ToList();
                selected = SelectBalanced(familiar, familiarTarget);
                selected.AddRange(SelectBalanced(discovered, playlistSize - selected.Count));
                var selectedIds = selected.Select(track => track.Id).ToHashSet();
                if (selected.Count < playlistSize)
                {
                    selected.AddRange(SelectBalanced(candidates.Where(track => !selectedIds.Contains(track.Id)).ToList(),
                        playlistSize - selected.Count));
                }

                selected = SelectBalanced(selected, playlistSize);
            }
            else
            {
                selected = SelectBalanced(candidates, playlistSize);
            }
            return (selected, selected.Any(track => discoveredTrackIds.Contains(track.Id)));
        }

        private static bool MatchesGenres(ArtistSimpleDto artist, HashSet<string> genres) =>
            artist.Genres.Any(genre => !string.IsNullOrWhiteSpace(genre) && genres.Contains(genre.Trim()));

        private static string Normalize(string value) =>
            Regex.Replace(value.Trim(), @"\s+", " ");

        private static bool IsLiveTitle(string? title) =>
            !string.IsNullOrWhiteSpace(title) &&
            Regex.IsMatch(title,
                @"\blive\s+(?:at|in|from|on)\b|\(\s*live\s*\)|\[\s*live\s*\]|\s[-–—]\s*live(?:\s+version|\s+recording)?\s*$|\(\s*live\s+(?:version|recording)\s*\)|\[\s*live\s+(?:version|recording)\s*\]",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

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
                {
                    (order[0], order[1]) = (order[1], order[0]);
                }

                foreach (var group in order)
                {
                    if (selected.Count >= size)
                    {
                        break;
                    }

                    selected.Add(group.Dequeue());
                    lastGroup = group;
                }
            }

            return selected;
        }
    }
}

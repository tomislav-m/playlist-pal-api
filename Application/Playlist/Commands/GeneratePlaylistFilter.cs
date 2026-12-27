namespace Application.Playlist.Commands;

public record GeneratePlaylistFilter
{
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(PlaylistPopularity))]
    public PlaylistPopularity Popularity { get; init; } = PlaylistPopularity.Popular;
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(PlaylistDiscoveryMode))]
    public PlaylistDiscoveryMode DiscoveryMode { get; init; } = PlaylistDiscoveryMode.Familiar;
    public bool ExcludeLiveTracks { get; init; } = true;
    public string? TimeRange { get; set; }
    public IEnumerable<string> Genres { get; init; } = [];
    public IEnumerable<string> Styles { get; init; } = [];
    public IEnumerable<string> Artists { get; init; } = [];
}

namespace Application.Playlist.Commands;

public record GeneratePlaylistFilter
{
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(PlaylistPopularity))]
    public PlaylistPopularity Popularity { get; init; } = PlaylistPopularity.Popular;
    public string? TimeRange { get; set; }
    public IEnumerable<string> Genres { get; init; } = [];
    public IEnumerable<string> Styles { get; init; } = [];
    public IEnumerable<string> Artists { get; init; } = [];
}

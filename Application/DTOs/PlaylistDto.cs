namespace Application.DTOs;

public record PlaylistDto
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public string Description { get; set; } = string.Empty;
    public IEnumerable<TrackSimpleDto> Tracks { get; set; } = default!;
    public bool IncludesDiscoveredArtists { get; init; }
}

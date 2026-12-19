using System.Text.Json.Serialization;

namespace Application.Playlist.Commands;

[JsonConverter(typeof(JsonStringEnumConverter<PlaylistDiscoveryMode>))]
public enum PlaylistDiscoveryMode
{
    Familiar,
    Mixed,
    Discovery
}

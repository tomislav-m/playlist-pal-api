using System.Text.Json.Serialization;

namespace Application.Playlist.Commands;

[JsonConverter(typeof(JsonStringEnumConverter<PlaylistPopularity>))]
public enum PlaylistPopularity
{
    Popular,
    Balanced,
    Obscure
}

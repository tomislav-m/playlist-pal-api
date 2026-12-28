using Application.Playlist;
using Xunit;

namespace GenreDiscovery.Tests;

public sealed class PlaylistGenresTests
{
    [Fact]
    public void UsesIndexedSpellingsInStyleLists()
    {
        Assert.Contains("dance-pop", PlaylistGenres.Expand(["pop"], []));
        Assert.Contains("synth-pop", PlaylistGenres.Expand(["pop"], []));
        Assert.Contains("p-funk", PlaylistGenres.Expand(["funk"], []));
    }

    [Fact]
    public void KeepsMusicalAndProductionMusicAfterRemovingSoundtrackCategory()
    {
        Assert.DoesNotContain(PlaylistGenres.All, genre => genre.Name == "soundtrack");
        Assert.Contains("musical", PlaylistGenres.Expand(["classical"], []));
        Assert.Contains("production music", PlaylistGenres.Expand(["instrumental"], []));
    }
}

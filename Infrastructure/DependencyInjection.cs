using Application.Interfaces;
using Application.Genres;
using Infrastructure.Genres;
using Infrastructure.Spotify;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAutoMapper(_ => {}, typeof(DependencyInjection));
        services.AddHttpContextAccessor();

        services.Configure<SpotifyOptions>(configuration.GetSection("Spotify"));
        services.AddSingleton<IGenreDiscoveryRepository>(_ =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "data", "genres");
            return new JsonGenreDiscoveryRepository(path);
        });
        
        services.AddScoped<ISpotifyUserService, SpotifyUserService>();
        services.AddScoped<ISpotifyPlaylistService, SpotifyPlaylistService>();
        services.AddScoped<ISpotifyArtistService, SpotifyArtistService>();
        
        return services;
    }
}

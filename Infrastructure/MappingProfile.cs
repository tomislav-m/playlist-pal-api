using Application.DTOs;
using AutoMapper;
using SpotifyAPI.Web;

namespace Infrastructure;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<FullArtist, ArtistSimpleDto>()
            .ForMember(d => d.Genres, o => o.MapFrom(s => s.Genres ?? new List<string>()))
            .ForMember(d => d.SpotifyId, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.ImageUrl, o => o.MapFrom(s => s.Images != null && s.Images.Count > 0
                ? s.Images.MinBy(x => x.Height)!.Url : string.Empty));

        CreateMap<FullTrack, TrackSimpleDto>()
            .ForMember(d => d.ArtistName, o => o.MapFrom(s => s.Artists.Count > 0 ? s.Artists[0].Name : string.Empty))
            .ForMember(d => d.AlbumTitle, o => o.MapFrom(s => s.Album.Name))
            .ForMember(d => d.AlbumCover, o => o.MapFrom(s => s.Album.Images != null && s.Album.Images.Count > 0
                ? s.Album.Images[0].Url : string.Empty))
            .ForMember(d => d.Title, o => o.MapFrom(s => s.Name));

        CreateMap<FullTrack, TrackDto>()
            .ForMember(d => d.Title, o => o.MapFrom(s => s.Name))
            .ForMember(d => d.SpotifyId, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.AlbumId, o => o.MapFrom(s => s.Album.Id));

        CreateMap<SimpleArtist, ArtistSimpleDto>()
            .ForMember(d => d.Genres, o => o.Ignore())
            .ForMember(d => d.SpotifyId, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.ImageUrl, o => o.MapFrom(_ => string.Empty));

        CreateMap<SimpleTrack, TrackSimpleDto>()
            .ForMember(d => d.ArtistName, o => o.MapFrom(s => s.Artists.Count > 0 ? s.Artists[0].Name : string.Empty))
            .ForMember(d => d.Title, o => o.MapFrom(s => s.Name));
    }
}

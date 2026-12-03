using AutoMapper;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;
using VictoryCenter.BLL.DTOs.Public.MediaCoverageItems;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.BLL.Mapping.MediaCoverageItems;

public class MediaCoverageItemsProfile : Profile
{
    public MediaCoverageItemsProfile()
    {
        CreateMap<MediaCoverageItem, MediaCoverageItemDto>();
        CreateMap<MediaCoverageItem, PublishedMediaCoverageItemDto>();

        CreateMap<CreateMediaCoverageItemDto, MediaCoverageItem>()
            .ForMember(dest => dest.ExternalUrl, opt => opt.MapFrom(src => src.ExternalUrl.Trim()))
            .ForMember(dest => dest.AltText, opt => opt.MapFrom(src => src.AltText.Trim()))
            .ForMember(dest => dest.Image, opt => opt.Ignore());

        CreateMap<UpdateMediaCoverageItemDto, MediaCoverageItem>()
            .IncludeBase<CreateMediaCoverageItemDto, MediaCoverageItem>();
    }
}

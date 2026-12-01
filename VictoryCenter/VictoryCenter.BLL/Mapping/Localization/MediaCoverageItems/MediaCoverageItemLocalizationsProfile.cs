using AutoMapper;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.BLL.Mapping.Localization.MediaCoverageItems;

public class MediaCoverageItemLocalizationsProfile : Profile
{
    public MediaCoverageItemLocalizationsProfile()
    {
        CreateMap<MediaCoverageItemLocalization, MediaCoverageItemLocalizationDto>()
            .ForMember(
                destination => destination.Language,
                options => options.MapFrom(source => source.Language));
    }
}

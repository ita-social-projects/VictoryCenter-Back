using AutoMapper;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.BLL.Mapping.Localization.ScientificPublications;

public class ScientificPublicationLocalizationsProfile : Profile
{
    public ScientificPublicationLocalizationsProfile()
    {
        CreateMap<ScientificPublicationLocalization, ScientificPublicationLocalizationDto>()
            .ForMember(
                destination => destination.Language,
                options => options.MapFrom(source => source.Language));
    }
}

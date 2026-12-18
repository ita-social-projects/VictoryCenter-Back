using AutoMapper;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;
using VictoryCenter.BLL.DTOs.Public.ScientificPublications;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.BLL.Mapping.ScientificPublications;

public class ScientificPublicationsProfile : Profile
{
    public ScientificPublicationsProfile()
    {
        CreateMap<ScientificPublication, ScientificPublicationDto>()
            .ForMember(dest => dest.HasPdf, opt => opt.MapFrom(src => src.PdfBlobName != null))
            .ForMember(dest => dest.PdfUrl, opt => opt.MapFrom(src => PdfUrl(src, ScientificPublicationConstants.AdminPdfFileRouteTemplate)));

        CreateMap<ScientificPublication, PublishedScientificPublicationDto>()
            .ForMember(dest => dest.HasPdf, opt => opt.MapFrom(src => src.PdfBlobName != null))
            .ForMember(dest => dest.PdfUrl, opt => opt.MapFrom(src => PdfUrl(src, ScientificPublicationConstants.PdfFileRouteTemplate)));

        CreateMap<CreateScientificPublicationDto, ScientificPublication>()
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description.Trim()))
            .ForMember(dest => dest.ExternalUrl, opt => opt.MapFrom(src =>
                string.IsNullOrWhiteSpace(src.ExternalUrl) ? null : src.ExternalUrl.Trim()))
            .ForMember(dest => dest.PdfBlobName, opt => opt.Ignore())
            .ForMember(dest => dest.PdfFileName, opt => opt.Ignore())
            .ForMember(dest => dest.PdfFileSizeBytes, opt => opt.Ignore())
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.Priority, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.Localizations, opt => opt.Ignore());

        CreateMap<UpdateScientificPublicationDto, ScientificPublication>()
            .IncludeBase<CreateScientificPublicationDto, ScientificPublication>();
    }

    private static string? PdfUrl(ScientificPublication publication, string routeTemplate) => publication.PdfBlobName == null
        ? null
        : string.Format(System.Globalization.CultureInfo.InvariantCulture, routeTemplate, publication.Id);
}

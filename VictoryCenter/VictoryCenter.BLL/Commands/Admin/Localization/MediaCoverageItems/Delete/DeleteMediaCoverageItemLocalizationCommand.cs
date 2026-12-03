using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.MediaCoverageItems;

namespace VictoryCenter.BLL.Commands.Admin.Localization.MediaCoverageItems.Delete;

public record DeleteMediaCoverageItemLocalizationCommand(long EntityId, long LanguageId)
    : IRequest<Result<DeleteMediaCoverageItemLocalizationDto>>;

using FluentResults;
using MediatR;
using VictoryCenter.BLL.DTOs.Admin.Localization.ScientificPublications;

namespace VictoryCenter.BLL.Commands.Admin.Localization.ScientificPublications.Delete;

public record DeleteScientificPublicationLocalizationCommand(long EntityId, long LanguageId)
    : IRequest<Result<DeleteScientificPublicationLocalizationDto>>;

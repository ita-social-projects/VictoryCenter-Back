using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Update;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public class UpdateScientificPublicationValidator : AbstractValidator<UpdateScientificPublicationCommand>
{
    public UpdateScientificPublicationValidator(BaseScientificPublicationValidator baseValidator)
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.UpdateScientificPublicationDto).SetValidator(baseValidator);

        RuleFor(x => x.UpdateScientificPublicationDto)
            .Must(dto => !(dto.RemovePdf && dto.File is not null))
            .WithName(nameof(UpdateScientificPublicationCommand.UpdateScientificPublicationDto))
            .WithMessage(ScientificPublicationConstants.CannotRemovePdfAndUploadFile);

        RuleFor(x => x.UpdateScientificPublicationDto)
            .Must(dto => !dto.RemovePdf || !string.IsNullOrWhiteSpace(dto.ExternalUrl))
            .WithName(nameof(UpdateScientificPublicationCommand.UpdateScientificPublicationDto))
            .WithMessage(ScientificPublicationConstants.ResourceRequired);
    }
}

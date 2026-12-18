using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Create;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public class CreateScientificPublicationValidator : AbstractValidator<CreateScientificPublicationCommand>
{
    public CreateScientificPublicationValidator(BaseScientificPublicationValidator baseValidator)
    {
        RuleFor(x => x.CreateScientificPublicationDto).SetValidator(baseValidator);

        RuleFor(x => x.CreateScientificPublicationDto)
            .Must(dto => dto.File is not null || !string.IsNullOrWhiteSpace(dto.ExternalUrl))
            .WithName(nameof(CreateScientificPublicationCommand.CreateScientificPublicationDto))
            .WithMessage(ScientificPublicationConstants.ResourceRequired);
    }
}

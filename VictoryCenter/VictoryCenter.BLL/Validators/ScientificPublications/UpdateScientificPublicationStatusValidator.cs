using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.UpdateStatus;
using VictoryCenter.BLL.Constants;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public class UpdateScientificPublicationStatusValidator : AbstractValidator<UpdateScientificPublicationStatusCommand>
{
    public UpdateScientificPublicationStatusValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Status.Status)
            .IsInEnum()
            .WithMessage(ErrorMessagesConstants.UnknownStatusValue);
    }
}

using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.SectionVisibility.Update;

namespace VictoryCenter.BLL.Validators.SectionVisibility;

public class UpdateSectionVisibilityCommandValidator : AbstractValidator<UpdateSectionVisibilityCommand>
{
    public UpdateSectionVisibilityCommandValidator()
    {
        RuleFor(x => x.Section).IsInEnum();
        RuleFor(x => x.Dto).NotNull();
        RuleFor(x => x.Dto.IsHidden).NotNull().When(x => x.Dto is not null);
    }
}

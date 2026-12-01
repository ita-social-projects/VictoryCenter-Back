using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Create;

namespace VictoryCenter.BLL.Validators.MediaCoverageItems;

public class CreateMediaCoverageItemValidator : AbstractValidator<CreateMediaCoverageItemCommand>
{
    public CreateMediaCoverageItemValidator(BaseMediaCoverageItemValidator baseValidator)
    {
        RuleFor(x => x.CreateMediaCoverageItemDto).SetValidator(baseValidator);
    }
}

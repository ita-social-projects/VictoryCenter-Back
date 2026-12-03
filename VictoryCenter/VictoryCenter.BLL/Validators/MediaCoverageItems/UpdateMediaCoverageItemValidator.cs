using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Update;

namespace VictoryCenter.BLL.Validators.MediaCoverageItems;

public class UpdateMediaCoverageItemValidator : AbstractValidator<UpdateMediaCoverageItemCommand>
{
    public UpdateMediaCoverageItemValidator(BaseMediaCoverageItemValidator baseValidator)
    {
        RuleFor(x => x.UpdateMediaCoverageItemDto).SetValidator(baseValidator);
    }
}

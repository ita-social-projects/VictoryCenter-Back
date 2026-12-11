using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.ScientificPublications.Reorder;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.ScientificPublications;

namespace VictoryCenter.BLL.Validators.ScientificPublications;

public class ReorderScientificPublicationsValidator : AbstractValidator<ReorderScientificPublicationsCommand>
{
    public ReorderScientificPublicationsValidator()
    {
        RuleFor(x => x.ReorderScientificPublicationsDto.OrderedIds)
            .NotNull()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(
                nameof(ReorderScientificPublicationsDto.OrderedIds)))
            .Must(ids => ids.Count > 0)
            .WithMessage(ErrorMessagesConstants.CollectionCannotBeEmpty(
                nameof(ReorderScientificPublicationsDto.OrderedIds)))
            .Must(ids => ids.Count <= ReorderConstants.MaxElementsSwapCount)
            .WithMessage(ErrorMessagesConstants.CollectionCannotContainMoreThan(
                nameof(ReorderScientificPublicationsDto.OrderedIds),
                ReorderConstants.MaxElementsSwapCount))
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage(ErrorMessagesConstants.CollectionMustContainUniqueValues(
                nameof(ReorderScientificPublicationsDto.OrderedIds)));

        RuleForEach(x => x.ReorderScientificPublicationsDto.OrderedIds)
            .GreaterThan(0)
            .WithMessage(ErrorMessagesConstants
                .PropertyMustBePositive($"Each {nameof(ReorderScientificPublicationsDto.OrderedIds)} element"));
    }
}

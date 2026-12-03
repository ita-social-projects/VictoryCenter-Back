using FluentValidation;
using VictoryCenter.BLL.Commands.Admin.MediaCoverageItems.Reorder;
using VictoryCenter.BLL.Constants;
using VictoryCenter.BLL.DTOs.Admin.MediaCoverageItems;

namespace VictoryCenter.BLL.Validators.MediaCoverageItems;

public class ReorderMediaCoverageItemsValidator : AbstractValidator<ReorderMediaCoverageItemsCommand>
{
    public ReorderMediaCoverageItemsValidator()
    {
        RuleFor(x => x.ReorderMediaCoverageItemsDto.OrderedIds)
            .NotNull()
            .WithMessage(ErrorMessagesConstants.PropertyIsRequired(
                nameof(ReorderMediaCoverageItemsDto.OrderedIds)))
            .Must(ids => ids.Count > 0)
            .WithMessage(ErrorMessagesConstants.CollectionCannotBeEmpty(
                nameof(ReorderMediaCoverageItemsDto.OrderedIds)))
            .Must(ids => ids.Count <= ReorderConstants.MaxElementsSwapCount)
            .WithMessage(ErrorMessagesConstants.CollectionCannotContainMoreThan(
                nameof(ReorderMediaCoverageItemsDto.OrderedIds),
                ReorderConstants.MaxElementsSwapCount))
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage(ErrorMessagesConstants.CollectionMustContainUniqueValues(
                nameof(ReorderMediaCoverageItemsDto.OrderedIds)));

        RuleForEach(x => x.ReorderMediaCoverageItemsDto.OrderedIds)
            .GreaterThan(0)
            .WithMessage(ErrorMessagesConstants
                .PropertyMustBePositive($"Each {nameof(ReorderMediaCoverageItemsDto.OrderedIds)} element"));
    }
}

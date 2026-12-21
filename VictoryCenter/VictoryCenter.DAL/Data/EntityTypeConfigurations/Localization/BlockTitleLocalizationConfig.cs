using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations.Localization;

public class BlockTitleLocalizationConfig
    : EntityLocalizationConfig<BlockTitleLocalization, BlockTitle>
{
    public override void Configure(EntityTypeBuilder<BlockTitleLocalization> builder)
    {
        base.Configure(builder);

        builder.Property(localization => localization.Title)
            .IsRequired()
            .HasMaxLength(100);
    }
}

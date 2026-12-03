using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations.Localization;

public class MediaCoverageItemLocalizationConfig
    : EntityLocalizationConfig<MediaCoverageItemLocalization, MediaCoverageItem>
{
    public override void Configure(EntityTypeBuilder<MediaCoverageItemLocalization> builder)
    {
        base.Configure(builder);

        builder.Property(localization => localization.AltText)
            .IsRequired()
            .HasMaxLength(200);
    }
}

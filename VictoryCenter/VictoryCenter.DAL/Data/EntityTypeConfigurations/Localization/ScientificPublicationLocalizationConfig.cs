using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;
using VictoryCenter.DAL.Entities.Localization;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations.Localization;

public class ScientificPublicationLocalizationConfig
    : EntityLocalizationConfig<ScientificPublicationLocalization, ScientificPublication>
{
    public override void Configure(EntityTypeBuilder<ScientificPublicationLocalization> builder)
    {
        base.Configure(builder);

        builder.Property(localization => localization.Title)
            .IsRequired()
            .HasMaxLength(ScientificPublicationConfig.TitleMaxLength);

        builder.Property(localization => localization.Description)
            .IsRequired()
            .HasMaxLength(ScientificPublicationConfig.DescriptionMaxLength);
    }
}

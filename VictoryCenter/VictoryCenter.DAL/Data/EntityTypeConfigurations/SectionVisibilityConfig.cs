using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

public class SectionVisibilityConfig : IEntityTypeConfiguration<SectionVisibility>
{
    public void Configure(EntityTypeBuilder<SectionVisibility> entity)
    {
        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id)
            .ValueGeneratedOnAdd();

        entity.Property(e => e.CreatedAt)
            .IsRequired();

        entity.Property(e => e.Section)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        entity.HasIndex(e => e.Section)
            .IsUnique();

        entity.Property(e => e.IsHidden)
            .HasDefaultValue(false);
    }
}

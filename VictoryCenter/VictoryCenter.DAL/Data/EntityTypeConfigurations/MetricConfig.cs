using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

internal class MetricConfig : IEntityTypeConfiguration<Metric>
{
    public void Configure(EntityTypeBuilder<Metric> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity
            .Property(e => e.Id)
            .ValueGeneratedOnAdd();

        entity
            .Property(e => e.Value)
            .IsRequired();

        entity
            .Property(e => e.Name)
            .IsRequired();

        // The Kind column is a computed copy of KindValue that the previous backend version reads; see #5131.
        entity
            .Property(e => e.Kind)
            .HasColumnName("KindValue")
            .IsRequired();

        entity
            .Property(e => e.Prefix);

        entity
            .Property(e => e.IsAutoSynced)
            .IsRequired()
            .HasDefaultValue(false);

        entity
            .Property(e => e.StatisticId)
            .IsRequired();

        entity
            .Property(e => e.CreatedAt)
            .IsRequired();

        entity
            .Property(e => e.IsHidden)
            .IsRequired()
            .HasDefaultValue(false);

        entity
            .Property(e => e.Priority)
            .IsRequired();

        entity
            .Property(e => e.RowVersion)
            .IsRowVersion();
    }
}

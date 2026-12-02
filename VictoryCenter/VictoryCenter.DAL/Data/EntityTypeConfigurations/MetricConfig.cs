using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

internal class MetricConfig : IEntityTypeConfiguration<Metric>
{
    private const string LegacyTypeColumn = "Type";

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

        // Kind stays computed until the legacy Type column is dropped (#5095): the #4940 backend writes only Type,
        // so a metric it inserts after a rollback still gets the right kind. This version writes KindValue instead.
        entity
            .Property(e => e.Kind)
            .HasComputedColumnSql(
                "COALESCE([KindValue], CASE WHEN [Type] = 2 THEN 1 ELSE 0 END)",
                stored: false);

        entity
            .Property<int?>(Metric.KindValueProperty);

        // Mapped only so that the schema matches the database; it is never read or written.
        entity
            .Property<int>(LegacyTypeColumn)
            .HasDefaultValue(0);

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

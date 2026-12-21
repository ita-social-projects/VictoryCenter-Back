using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

public class ReportProgramOutcomesConfig : IEntityTypeConfiguration<ReportProgramOutcomes>
{
    private const long SingletonId = 1;
    private const int MetricPrecision = 5;
    private const int MetricScale = 1;

    public void Configure(EntityTypeBuilder<ReportProgramOutcomes> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedNever();

        builder.Property(e => e.EventsConductedCount);

        builder.Property(e => e.AvgDistressBefore)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.AvgDistressAfter)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.DistressChangePercent)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.NpsPromotersPercent)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.NpsPassivesPercent)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.NpsDetractorsPercent)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.NpsScore)
            .HasPrecision(MetricPrecision, MetricScale);

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.ToTable(tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_ReportProgramOutcomes_SingletonId", $"Id = {SingletonId}");
        });
    }
}

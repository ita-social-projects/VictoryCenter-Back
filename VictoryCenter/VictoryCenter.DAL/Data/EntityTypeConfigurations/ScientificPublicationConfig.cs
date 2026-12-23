using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

public class ScientificPublicationConfig : IEntityTypeConfiguration<ScientificPublication>
{
    public const int TitleMaxLength = 300;
    public const int DescriptionMaxLength = 2000;
    public const int ExternalUrlMaxLength = 2048;
    public const string ResourceRequiredConstraint = "CK_ScientificPublications_ResourceRequired";

    public void Configure(EntityTypeBuilder<ScientificPublication> entity)
    {
        entity.ToTable(table => table.HasCheckConstraint(
            ResourceRequiredConstraint,
            "[PdfBlobName] IS NOT NULL OR [ExternalUrl] IS NOT NULL"));

        entity.HasKey(e => e.Id);

        entity.Property(e => e.Id)
            .ValueGeneratedOnAdd();

        entity.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(TitleMaxLength);

        entity.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(DescriptionMaxLength);

        entity.Property(e => e.PdfBlobName)
            .HasMaxLength(100)
            .IsConcurrencyToken();

        entity.Property(e => e.PdfFileName)
            .HasMaxLength(255);

        entity.Property(e => e.ExternalUrl)
            .HasMaxLength(ExternalUrlMaxLength);

        entity.Property(e => e.Priority)
            .IsRequired();

        entity.Property(e => e.Status)
            .IsRequired();

        entity.HasIndex(e => e.Priority)
            .IsUnique();
    }
}

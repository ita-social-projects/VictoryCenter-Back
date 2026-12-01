using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

public class MediaCoverageItemConfig : IEntityTypeConfiguration<MediaCoverageItem>
{
    public void Configure(EntityTypeBuilder<MediaCoverageItem> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity
            .Property(e => e.Id)
            .ValueGeneratedOnAdd();

        entity
            .Property(e => e.ExternalUrl)
            .IsRequired()
            .HasMaxLength(2048);

        entity
            .Property(e => e.AltText)
            .IsRequired()
            .HasMaxLength(200);

        entity
            .Property(e => e.Priority)
            .IsRequired();

        entity
            .Property(e => e.Status)
            .IsRequired();

        entity
            .HasIndex(e => new { e.Status, e.Priority });

        // Restrict prevents deleting an image that is still referenced, so items never point at a missing file.
        entity
            .HasOne(e => e.Image)
            .WithMany()
            .HasForeignKey(e => e.ImageId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}

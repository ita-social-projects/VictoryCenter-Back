using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VictoryCenter.DAL.Entities;

namespace VictoryCenter.DAL.Data.EntityTypeConfigurations;

public class BlockTitleConfig : IEntityTypeConfiguration<BlockTitle>
{
    public void Configure(EntityTypeBuilder<BlockTitle> entity)
    {
        entity
            .HasKey(e => e.Id);

        entity
            .Property(e => e.Id)
            .ValueGeneratedOnAdd();

        entity
            .Property(e => e.Key)
            .IsRequired()
            .HasMaxLength(100);

        entity
            .HasIndex(e => e.Key)
            .IsUnique();

        entity
            .Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(100);

        entity
            .Property(e => e.CreatedAt)
            .IsRequired();

        entity
            .Property(e => e.Version)
            .IsConcurrencyToken();
    }
}

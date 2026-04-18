using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PKB.Domain.Entities;

namespace PKB.Infrastructure.Data.Configurations;

public class KnowledgeItemConfiguration : IEntityTypeConfiguration<KnowledgeItem>
{
    public void Configure(EntityTypeBuilder<KnowledgeItem> builder)
    {
        builder.ToTable("KnowledgeItems");

        builder.HasKey(k => k.Id);
        builder.Property(k => k.ItemNumber).IsRequired();
        builder.HasIndex(k => new { k.UserId, k.ItemNumber }).IsUnique();
        builder.Property(k => k.Title).IsRequired().HasMaxLength(500);
        builder.Property(k => k.Content).HasColumnType("text");
        builder.Property(k => k.Summary).HasColumnType("text");
        builder.Property(k => k.ExtractedText).HasColumnType("text");
        builder.Property(k => k.SourceUrl).HasMaxLength(2048);
        builder.Property(k => k.Type).IsRequired();
        builder.Property(k => k.Status).IsRequired();
        builder.Property(k => k.ProcessingStatus).IsRequired()
            .HasDefaultValue(PKB.Domain.Enums.ProcessingStatus.Pending);
        builder.Property(k => k.IsImportant).HasDefaultValue(false);
        builder.Property(k => k.SourceChatTitle).HasMaxLength(256);
        builder.Property(k => k.FilePath).HasMaxLength(512);
        builder.Property(k => k.FileSizeBytes).HasDefaultValue(0L);
        builder.Property(k => k.CreatedAt).IsRequired();

        builder.HasIndex(k => new { k.UserId, k.Status })
            .HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(k => new { k.UserId, k.SourceChatId });
        builder.HasIndex(k => k.CreatedAt);
    }
}

using FamilyBudget.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FamilyBudget.Persistence.Configurations;

public sealed class ReceiptJobConfiguration : IEntityTypeConfiguration<ReceiptJob>
{
    public void Configure(EntityTypeBuilder<ReceiptJob> builder)
    {
        builder.HasKey(job => job.Id);
        builder.Property(job => job.FileId).HasMaxLength(Receipt.MAX_SOURCE_FILE_ID_LENGTH);
        builder.Property(job => job.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(job => job.Error).HasConversion<string>().HasMaxLength(64);
        builder.HasIndex(job => new { job.Status, job.CreatedAtUtc });
    }
}

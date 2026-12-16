// VaultDocumentConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class VaultDocumentConfiguration : IEntityTypeConfiguration<VaultDocument>
{
    public void Configure(EntityTypeBuilder<VaultDocument> builder)
    {
        builder.ToTable("VaultDocuments");
        builder.HasKey(document => document.Id);

        builder.Property(document => document.Title).IsRequired().HasMaxLength(200);
        builder.Property(document => document.OriginalFileName).IsRequired().HasMaxLength(260);
        builder.Property(document => document.VaultFilePath).IsRequired().HasMaxLength(500);
        builder.Property(document => document.ChecksumSha256).IsRequired().HasMaxLength(64);
        builder.Property(document => document.Tags).HasMaxLength(500);
        builder.Property(document => document.Folder).HasMaxLength(200);
        builder.Property(document => document.ContentType).HasMaxLength(100);
        builder.Property(document => document.Version).IsRequired().HasDefaultValue(1);
        builder.Property(document => document.Status).IsRequired().HasDefaultValue(DocumentStatus.Draft);
        builder.Property(document => document.CreatedAt).IsRequired();

        builder.HasIndex(document => document.Tags);
        builder.HasIndex(document => document.Folder);
        builder.HasIndex(document => document.Status);
    }
}
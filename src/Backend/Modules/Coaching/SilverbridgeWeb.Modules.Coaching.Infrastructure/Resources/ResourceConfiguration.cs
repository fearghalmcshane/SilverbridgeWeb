using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Resources;

internal sealed class ResourceConfiguration : IEntityTypeConfiguration<Resource>
{
    public void Configure(EntityTypeBuilder<Resource> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Title).HasMaxLength(120).IsRequired();
        builder.Property(r => r.Summary).HasMaxLength(300).IsRequired();
        builder.Property(r => r.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(r => r.Link).HasMaxLength(1000);
        builder.Property(r => r.Body).HasMaxLength(20_000);
        builder.Property(r => r.BlobName).HasMaxLength(50);
        builder.Property(r => r.FileName).HasMaxLength(200);
        builder.Property(r => r.FileContentType).HasMaxLength(100);

        builder.ComplexProperty(r => r.Audience, LibraryColumns.Configure);
        builder.ComplexProperty(r => r.Publication, LibraryColumns.Configure);

        // PostgreSQL's row version: the second of two simultaneous changes fails instead of overwriting.
        builder.Property<uint>("RowVersion").HasColumnName("xmin").IsRowVersion();
    }
}

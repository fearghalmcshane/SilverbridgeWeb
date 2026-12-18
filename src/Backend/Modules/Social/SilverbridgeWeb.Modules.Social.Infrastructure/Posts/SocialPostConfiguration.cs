using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

internal sealed class SocialPostConfiguration : IEntityTypeConfiguration<SocialPost>
{
    public void Configure(EntityTypeBuilder<SocialPost> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Content).IsRequired();
        builder.Property(p => p.DraftError).HasMaxLength(500);
        builder.Property(p => p.ApprovedByName).HasMaxLength(200);

        // PostgreSQL's row version: the second of two simultaneous changes to a post fails instead of overwriting.
        builder.Property<uint>("RowVersion").HasColumnName("xmin").IsRowVersion();

        builder.HasIndex(p => new { p.RequestId, p.Channel }).IsUnique();
        builder.HasIndex(p => p.NextAttemptAtUtc).HasFilter("status = 'Drafting'");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

internal sealed class SocialPostRequestConfiguration : IEntityTypeConfiguration<SocialPostRequest>
{
    public void Configure(EntityTypeBuilder<SocialPostRequest> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Tone).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Link).HasMaxLength(SocialPostRequest.MaxLinkLength);
        builder.Property(r => r.Brief).HasMaxLength(SocialPostRequest.MaxBriefLength).IsRequired();
        builder.Property(r => r.ImageAltText).HasMaxLength(SocialPostRequest.MaxAltTextLength);
        builder.Property(r => r.SourceType).HasMaxLength(50).IsRequired();
        builder.Property(r => r.SourceId).HasMaxLength(100);
        builder.Property(r => r.RequestedByName).HasMaxLength(200).IsRequired();

        builder.HasIndex(r => r.CreatedAtUtc);

        builder.HasMany(r => r.Posts).WithOne().HasForeignKey(p => p.RequestId);
        builder.HasOne(r => r.Image).WithOne().HasForeignKey<SocialPostImage>(i => i.RequestId);
    }
}

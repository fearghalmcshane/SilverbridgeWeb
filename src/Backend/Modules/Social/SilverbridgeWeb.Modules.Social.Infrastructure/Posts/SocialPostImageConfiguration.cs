using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

/// <remarks>A table of its own, so loading a request never loads its photo.</remarks>
internal sealed class SocialPostImageConfiguration : IEntityTypeConfiguration<SocialPostImage>
{
    public void Configure(EntityTypeBuilder<SocialPostImage> builder)
    {
        builder.ToTable("social_post_images");
        builder.HasKey(i => i.RequestId);
        builder.Property(i => i.Content).IsRequired();
    }
}

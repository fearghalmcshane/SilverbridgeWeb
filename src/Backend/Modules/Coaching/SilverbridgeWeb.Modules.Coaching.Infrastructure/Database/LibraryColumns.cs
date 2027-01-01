using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

/// <summary>The columns that drills, sessions and resources share. <c>LibraryFilter</c> queries them by these names.</summary>
internal static class LibraryColumns
{
    public static void Configure(ComplexPropertyBuilder<Audience> audience)
    {
        audience.Property(a => a.Code).HasColumnName("code").HasConversion<string>().HasMaxLength(20);
        audience.Property(a => a.Group).HasColumnName("player_group").HasConversion<string>().HasMaxLength(20);
        audience.Property(a => a.MinAge).HasColumnName("min_age");
        audience.Property(a => a.MaxAge).HasColumnName("max_age");
    }

    public static void Configure(ComplexPropertyBuilder<Publication> publication)
    {
        publication.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        publication.Property(p => p.AuthorId).HasColumnName("author_id");
        publication.Property(p => p.AuthorName).HasColumnName("author_name").HasMaxLength(200).IsRequired();
        publication.Property(p => p.ReviewNote).HasColumnName("review_note").HasMaxLength(1000);
        publication.Property(p => p.Version).HasColumnName("version");
        publication.Property(p => p.CreatedAtUtc).HasColumnName("created_at_utc");
        publication.Property(p => p.UpdatedAtUtc).HasColumnName("updated_at_utc");
    }
}

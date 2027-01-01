using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Sessions;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    /// <summary><c>GetSessionsQueryHandler</c> reads <c>minutes</c> and <c>drillId</c> by these names.</summary>
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Title).HasMaxLength(Session.MaxTitleLength).IsRequired();
        builder.Property(s => s.Summary).HasMaxLength(300).IsRequired();
        builder.Property(s => s.Notes).HasMaxLength(2000);

        // The list is never changed in place, so it doesn't need a copy to compare with.
        builder.Property(s => s.Items)
            .HasColumnType("jsonb")
            .HasConversion(
                items => JsonSerializer.Serialize(items, _jsonOptions),
                json => JsonSerializer.Deserialize<List<SessionItem>>(json, _jsonOptions)!,
                new ValueComparer<IReadOnlyList<SessionItem>>(
                    (first, second) => ReferenceEquals(first, second) || first != null && second != null && first.SequenceEqual(second),
                    items => items.Count));

        builder.ComplexProperty(s => s.Audience, LibraryColumns.Configure);
        builder.ComplexProperty(s => s.Publication, LibraryColumns.Configure);

        // PostgreSQL's row version: the second of two simultaneous changes fails instead of overwriting.
        builder.Property<uint>("RowVersion").HasColumnName("xmin").IsRowVersion();
    }
}

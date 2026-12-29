using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Drills;

internal sealed class DrillConfiguration : IEntityTypeConfiguration<Drill>
{
    public void Configure(EntityTypeBuilder<Drill> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.Title).HasMaxLength(Drill.MaxTitleLength).IsRequired();
        builder.Property(d => d.Summary).HasMaxLength(300).IsRequired();
        builder.Property(d => d.Section).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Setting).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Equipment).HasMaxLength(500);
        builder.Property(d => d.Setup).HasMaxLength(2000);
        builder.Property(d => d.CoachingPoints).HasMaxLength(2000);
        builder.Property(d => d.Easier).HasMaxLength(2000);
        builder.Property(d => d.Harder).HasMaxLength(2000);

        builder.Property(d => d.Diagram)
            .HasColumnType("jsonb")
            .HasConversion(diagram => diagram!.ToJson(), json => DrillDiagram.FromJson(json));

        builder.ComplexProperty(d => d.Audience, LibraryColumns.Configure);
        builder.ComplexProperty(d => d.Publication, LibraryColumns.Configure);

        // PostgreSQL's row version: the second of two simultaneous changes fails instead of overwriting.
        builder.Property<uint>("RowVersion").HasColumnName("xmin").IsRowVersion();
    }
}

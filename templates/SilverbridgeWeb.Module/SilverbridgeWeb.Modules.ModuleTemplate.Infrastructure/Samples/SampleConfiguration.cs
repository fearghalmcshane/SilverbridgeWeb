using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Samples;

internal sealed class SampleConfiguration : IEntityTypeConfiguration<Sample>
{
    public void Configure(EntityTypeBuilder<Sample> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();

        builder.Property(s => s.CreatedAtUtc).IsRequired();
    }
}

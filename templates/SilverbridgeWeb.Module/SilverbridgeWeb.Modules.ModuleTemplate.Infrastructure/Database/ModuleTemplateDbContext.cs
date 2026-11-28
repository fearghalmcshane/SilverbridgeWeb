using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SilverbridgeWeb.Common.Infrastructure.Inbox;
using SilverbridgeWeb.Common.Infrastructure.Outbox;
using SilverbridgeWeb.Modules.ModuleTemplate.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;
using SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Samples;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Database;

public sealed class ModuleTemplateDbContext(DbContextOptions<ModuleTemplateDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Sample> Samples { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.ModuleTemplate);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new SampleConfiguration());
    }
}

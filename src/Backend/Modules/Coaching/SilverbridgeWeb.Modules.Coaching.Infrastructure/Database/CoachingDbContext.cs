using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Drills;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Resources;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

/// <remarks>No outbox or inbox tables: the module doesn't exchange events with other modules yet.</remarks>
public sealed class CoachingDbContext(DbContextOptions<CoachingDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Drill> Drills { get; set; }

    internal DbSet<Resource> Resources { get; set; }

    internal DbSet<Session> Sessions { get; set; }

    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Coaching);

        modelBuilder.ApplyConfiguration(new DrillConfiguration());
        modelBuilder.ApplyConfiguration(new ResourceConfiguration());
        modelBuilder.ApplyConfiguration(new SessionConfiguration());
    }
}

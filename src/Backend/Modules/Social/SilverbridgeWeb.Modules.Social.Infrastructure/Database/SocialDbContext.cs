using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Database;

/// <remarks>No outbox or inbox tables: the module doesn't exchange events with other modules yet.</remarks>
public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<SocialPostRequest> SocialPostRequests { get; set; }

    internal DbSet<SocialPost> SocialPosts { get; set; }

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
        modelBuilder.HasDefaultSchema(Schemas.Social);

        modelBuilder.ApplyConfiguration(new SocialPostRequestConfiguration());
        modelBuilder.ApplyConfiguration(new SocialPostConfiguration());
        modelBuilder.ApplyConfiguration(new SocialPostImageConfiguration());
    }
}

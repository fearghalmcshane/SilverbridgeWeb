using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Resources;

internal sealed class ResourceRepository(CoachingDbContext context) : IResourceRepository
{
    public async Task<Resource?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Resources.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public void Insert(Resource resource)
    {
        context.Resources.Add(resource);
    }

    public void Delete(Resource resource)
    {
        context.Resources.Remove(resource);
    }
}

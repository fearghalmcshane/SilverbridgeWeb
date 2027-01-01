using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Drills;

internal sealed class DrillRepository(CoachingDbContext context) : IDrillRepository
{
    public async Task<Drill?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Drills.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<Drill>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        return ids.Count == 0 ? [] : await context.Drills.AsNoTracking().Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken);
    }

    public void Insert(Drill drill)
    {
        context.Drills.Add(drill);
    }

    public void Delete(Drill drill)
    {
        context.Drills.Remove(drill);
    }
}

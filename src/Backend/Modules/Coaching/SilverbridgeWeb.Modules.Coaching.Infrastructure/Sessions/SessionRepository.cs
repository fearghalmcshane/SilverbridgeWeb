using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Sessions;

internal sealed class SessionRepository(CoachingDbContext context) : ISessionRepository
{
    public async Task<Session?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Sessions.SingleOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public void Insert(Session session)
    {
        context.Sessions.Add(session);
    }

    public void Delete(Session session)
    {
        context.Sessions.Remove(session);
    }
}

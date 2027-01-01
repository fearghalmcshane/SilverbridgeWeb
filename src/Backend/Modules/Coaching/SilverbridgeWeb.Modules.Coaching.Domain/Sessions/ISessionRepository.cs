namespace SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

public interface ISessionRepository
{
    Task<Session?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    void Insert(Session session);

    void Delete(Session session);
}

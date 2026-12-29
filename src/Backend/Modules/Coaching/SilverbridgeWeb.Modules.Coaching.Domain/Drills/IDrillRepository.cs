namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public interface IDrillRepository
{
    Task<Drill?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    void Insert(Drill drill);

    void Delete(Drill drill);
}

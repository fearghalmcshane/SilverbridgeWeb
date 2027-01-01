namespace SilverbridgeWeb.Modules.Coaching.Domain.Drills;

public interface IDrillRepository
{
    Task<Drill?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <returns>The drills that exist. Read only.</returns>
    Task<IReadOnlyCollection<Drill>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    void Insert(Drill drill);

    void Delete(Drill drill);
}

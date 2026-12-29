namespace SilverbridgeWeb.Modules.Coaching.Domain.Resources;

public interface IResourceRepository
{
    Task<Resource?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    void Insert(Resource resource);

    void Delete(Resource resource);
}

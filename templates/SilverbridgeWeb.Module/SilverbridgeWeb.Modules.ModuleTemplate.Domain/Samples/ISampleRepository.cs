namespace SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

public interface ISampleRepository
{
    Task<Sample?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    void Insert(Sample sample);
}

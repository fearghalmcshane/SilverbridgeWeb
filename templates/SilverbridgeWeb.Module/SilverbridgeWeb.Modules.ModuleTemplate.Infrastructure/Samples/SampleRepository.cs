using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;
using SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Samples;

internal sealed class SampleRepository(ModuleTemplateDbContext context) : ISampleRepository
{
    public async Task<Sample?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Samples.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public void Insert(Sample sample)
    {
        context.Samples.Add(sample);
    }
}

using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

public sealed class SampleCreatedDomainEvent(Guid sampleId, string name) : DomainEvent
{
    public Guid SampleId { get; init; } = sampleId;

    public string Name { get; init; } = name;
}

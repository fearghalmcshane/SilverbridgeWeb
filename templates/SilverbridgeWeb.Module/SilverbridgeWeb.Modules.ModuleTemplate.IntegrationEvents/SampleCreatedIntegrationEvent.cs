using SilverbridgeWeb.Common.Application.EventBus;

namespace SilverbridgeWeb.Modules.ModuleTemplate.IntegrationEvents;

public sealed class SampleCreatedIntegrationEvent : IntegrationEvent
{
    public SampleCreatedIntegrationEvent(
        Guid id,
        DateTime occurredOnUtc,
        Guid sampleId,
        string name)
        : base(id, occurredOnUtc)
    {
        SampleId = sampleId;
        Name = name;
    }

    public Guid SampleId { get; init; }

    public string Name { get; init; }
}

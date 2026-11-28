using SilverbridgeWeb.Common.Application.EventBus;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;
using SilverbridgeWeb.Modules.ModuleTemplate.IntegrationEvents;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.CreateSample;

internal sealed class SampleCreatedDomainEventHandler(IEventBus eventBus)
    : DomainEventHandler<SampleCreatedDomainEvent>
{
    public override async Task Handle(
        SampleCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await eventBus.PublishAsync(
            new SampleCreatedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.SampleId,
                domainEvent.Name),
            cancellationToken);
    }
}

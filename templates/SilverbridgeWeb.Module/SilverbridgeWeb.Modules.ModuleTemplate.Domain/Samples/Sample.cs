using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

public sealed class Sample : Entity
{
    private Sample()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public static Sample Create(string name, DateTime createdAtUtc)
    {
        var sample = new Sample
        {
            Id = Ulid.NewUlid().ToGuid(),
            Name = name,
            CreatedAtUtc = createdAtUtc
        };

        sample.Raise(new SampleCreatedDomainEvent(sample.Id, sample.Name));

        return sample;
    }
}

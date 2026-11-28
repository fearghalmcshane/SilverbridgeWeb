using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.ModuleTemplate.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.ModuleTemplate.Domain.Samples;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.CreateSample;

internal sealed class CreateSampleCommandHandler(
    ISampleRepository sampleRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateSampleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateSampleCommand request, CancellationToken cancellationToken)
    {
        var sample = Sample.Create(request.Name, dateTimeProvider.UtcNow);

        sampleRepository.Insert(sample);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return sample.Id;
    }
}

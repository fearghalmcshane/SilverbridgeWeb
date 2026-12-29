using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Application.Drills.CreateDrill;

internal sealed class CreateDrillCommandHandler(
    IDrillRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateDrillCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateDrillCommand request, CancellationToken cancellationToken)
    {
        var drill = Drill.Create(request.Content, request.Author, dateTimeProvider.UtcNow);

        repository.Insert(drill);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return drill.Id;
    }
}

using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.ChangeResourceStatus;

internal sealed class ChangeResourceStatusCommandHandler(
    IResourceRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeResourceStatusCommand>
{
    public async Task<Result> Handle(ChangeResourceStatusCommand request, CancellationToken cancellationToken)
    {
        Resource? resource = await repository.GetAsync(request.ResourceId, cancellationToken);
        if (resource is null || !resource.Publication.CanView(request.Actor))
        {
            return Result.Failure(ResourceErrors.NotFound(request.ResourceId));
        }

        Result result = resource.ChangeStatus(
            request.Action, request.Note, request.ExpectedVersion, request.Actor, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}

using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.EditResource;

internal sealed class EditResourceCommandHandler(
    IResourceRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<EditResourceCommand>
{
    public async Task<Result> Handle(EditResourceCommand request, CancellationToken cancellationToken)
    {
        Resource? resource = await repository.GetAsync(request.ResourceId, cancellationToken);
        if (resource is null || !resource.Publication.CanView(request.Actor))
        {
            return Result.Failure(ResourceErrors.NotFound(request.ResourceId));
        }

        Result result = resource.Edit(request.Content, request.ExpectedVersion, request.Actor, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(LibraryErrors.VersionChanged);
    }
}

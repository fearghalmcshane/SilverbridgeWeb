using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.DeleteResource;

internal sealed class DeleteResourceCommandHandler(
    IResourceRepository repository,
    ICoachingFileStorage storage,
    IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteResourceCommand>
{
    public async Task<Result> Handle(DeleteResourceCommand request, CancellationToken cancellationToken)
    {
        Resource? resource = await repository.GetAsync(request.ResourceId, cancellationToken);
        if (resource is null || !resource.Publication.CanView(request.Actor))
        {
            return Result.Failure(ResourceErrors.NotFound(request.ResourceId));
        }

        if (!resource.Publication.CanDelete(request.Actor))
        {
            return Result.Failure(LibraryErrors.NotAllowed);
        }

        repository.Delete(resource);

        if (!await unitOfWork.TrySaveChangesAsync(cancellationToken))
        {
            return Result.Failure(LibraryErrors.VersionChanged);
        }

        if (resource.BlobName is not null)
        {
            await storage.DeleteAsync(resource.BlobName, CancellationToken.None);
        }

        return Result.Success();
    }
}

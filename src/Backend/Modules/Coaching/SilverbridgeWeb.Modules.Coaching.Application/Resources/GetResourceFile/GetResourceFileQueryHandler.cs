using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResourceFile;

internal sealed class GetResourceFileQueryHandler(IResourceRepository repository, ICoachingFileStorage storage)
    : IQueryHandler<GetResourceFileQuery, ResourceFileResponse>
{
    public async Task<Result<ResourceFileResponse>> Handle(GetResourceFileQuery request, CancellationToken cancellationToken)
    {
        Resource? resource = await repository.GetAsync(request.ResourceId, cancellationToken);
        if (resource?.BlobName is null || !resource.Publication.CanView(request.Actor))
        {
            return Result.Failure<ResourceFileResponse>(ResourceErrors.NotFound(request.ResourceId));
        }

        if (!await storage.IsAvailableAsync(cancellationToken))
        {
            return Result.Failure<ResourceFileResponse>(ResourceErrors.StorageUnavailable);
        }

        Stream? content = await storage.OpenReadAsync(resource.BlobName, cancellationToken);
        if (content is null)
        {
            return Result.Failure<ResourceFileResponse>(ResourceErrors.NotFound(request.ResourceId));
        }

        return new ResourceFileResponse(content, resource.FileName!, resource.FileContentType!);
    }
}

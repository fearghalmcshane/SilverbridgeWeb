using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResource;

/// <remarks>Reads through the repository, not Dapper, so the domain decides who may see and change the resource.</remarks>
internal sealed class GetResourceQueryHandler(IResourceRepository repository)
    : IQueryHandler<GetResourceQuery, ResourceResponse>
{
    public async Task<Result<ResourceResponse>> Handle(GetResourceQuery request, CancellationToken cancellationToken)
    {
        Resource? resource = await repository.GetAsync(request.ResourceId, cancellationToken);
        if (resource is null || !resource.Publication.CanView(request.Actor))
        {
            return Result.Failure<ResourceResponse>(ResourceErrors.NotFound(request.ResourceId));
        }

        return new ResourceResponse(
            resource.Id,
            resource.Kind,
            new ResourceContent(
                resource.Title, resource.Summary, resource.Category, resource.Audience, resource.Link, resource.Body),
            resource.FileName,
            resource.FileSizeInBytes,
            PublicationResponse.From(resource.Publication, request.Actor));
    }
}

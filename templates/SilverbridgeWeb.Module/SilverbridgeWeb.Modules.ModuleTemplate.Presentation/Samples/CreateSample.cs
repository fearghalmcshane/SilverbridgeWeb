using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.CreateSample;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Presentation.Samples;

internal sealed class CreateSample : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("moduletemplate/samples", async (Request request, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new CreateSampleCommand(request.Name));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireAuthorization(Permissions.ModifySamples)
        .WithTags(Tags.ModuleTemplate);
    }

    internal sealed class Request
    {
        public string Name { get; init; }
    }
}

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Common.Presentation.Endpoints;
using SilverbridgeWeb.Common.Presentation.Results;
using SilverbridgeWeb.Modules.ModuleTemplate.Application.Samples.GetSample;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Presentation.Samples;

internal sealed class GetSample : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("moduletemplate/samples/{id:guid}", async (Guid id, ISender sender) =>
        {
            Result<SampleResponse> result = await sender.Send(new GetSampleQuery(id));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .AllowAnonymous()
        .WithTags(Tags.ModuleTemplate);
    }
}

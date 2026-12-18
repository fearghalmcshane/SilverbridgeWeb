using Microsoft.Extensions.DependencyInjection;
using Quartz;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Posts.GenerateNextDraft;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

/// <summary>Writes drafts one at a time, because a self-hosted model can only work on one.</summary>
[DisallowConcurrentExecution]
internal sealed class GenerateDraftsJob(IServiceScopeFactory serviceScopeFactory) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        bool hadWork = true;
        while (hadWork && !context.CancellationToken.IsCancellationRequested)
        {
            await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
            ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

            Result<bool> result = await sender.Send(new GenerateNextDraftCommand(), context.CancellationToken);
            hadWork = result.IsSuccess && result.Value;
        }
    }
}

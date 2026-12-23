using Microsoft.EntityFrameworkCore;
using SilverbridgeWeb.Modules.Social.Domain.Posts;
using SilverbridgeWeb.Modules.Social.Infrastructure.Database;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Posts;

internal sealed class SocialPostRepository(SocialDbContext context) : ISocialPostRepository
{
    public async Task<SocialPost?> GetPostAsync(Guid postId, CancellationToken cancellationToken = default)
    {
        return await context.SocialPosts.SingleOrDefaultAsync(p => p.Id == postId, cancellationToken);
    }

    public async Task<SocialPost?> GetNextDueForDraftingAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        return await context.SocialPosts
            .Where(p => p.Status == SocialPostStatus.Drafting && p.NextAttemptAtUtc <= utcNow)
            .OrderBy(p => p.NextAttemptAtUtc)
            .ThenBy(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SocialPostBrief> GetBriefAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await context.SocialPostRequests
            .Where(r => r.Id == requestId)
            .Select(r => new SocialPostBrief(r.Type, r.Brief, r.Tone, r.Link, r.IncludeIrish))
            .SingleAsync(cancellationToken);
    }

    public void Insert(SocialPostRequest request)
    {
        context.SocialPostRequests.Add(request);
    }
}

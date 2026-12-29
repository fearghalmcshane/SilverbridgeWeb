namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

public interface ISocialPostRepository
{
    Task<SocialPost?> GetPostAsync(Guid postId, CancellationToken cancellationToken = default);

    /// <summary>The post that has waited longest for a draft, or <see langword="null"/> when none is due.</summary>
    Task<SocialPost?> GetNextDueForDraftingAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    Task<SocialPostBrief> GetBriefAsync(Guid requestId, CancellationToken cancellationToken = default);

    void Insert(SocialPostRequest request);
}

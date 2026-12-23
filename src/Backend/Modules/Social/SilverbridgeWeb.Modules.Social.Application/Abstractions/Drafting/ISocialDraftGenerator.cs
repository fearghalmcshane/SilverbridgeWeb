using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;

public interface ISocialDraftGenerator
{
    /// <summary>The longest a call can take, after which its attempt is presumed lost.</summary>
    TimeSpan Timeout { get; }

    Task<Result<string>> GenerateAsync(
        Guid attemptId,
        SocialChannel channel,
        SocialPostBrief brief,
        CancellationToken cancellationToken = default);
}

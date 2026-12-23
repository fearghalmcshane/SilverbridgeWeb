using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GenerateNextDraft;

/// <remarks>
/// The attempt is saved before the AI is called and no transaction is held open during the call, which can take
/// minutes. If the process dies mid-call, the attempt times out and another is made.
/// </remarks>
internal sealed class GenerateNextDraftCommandHandler(
    ISocialPostRepository repository,
    ISocialDraftGenerator draftGenerator,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<GenerateNextDraftCommand, bool>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

    public async Task<Result<bool>> Handle(GenerateNextDraftCommand request, CancellationToken cancellationToken)
    {
        SocialPost? post = await repository.GetNextDueForDraftingAsync(dateTimeProvider.UtcNow, cancellationToken);
        if (post is null)
        {
            return false;
        }

        // Allow a margin beyond the call's own timeout, so a slow reply is never mistaken for a lost one.
        Guid? attemptId = post.StartDraftAttempt(
            dateTimeProvider.UtcNow,
            draftGenerator.Timeout + TimeSpan.FromMinutes(1));

        // When the save fails, another instance or an edit got there first.
        if (!await unitOfWork.TrySaveChangesAsync(cancellationToken) || attemptId is null)
        {
            return true;
        }

        SocialPostBrief brief = await repository.GetBriefAsync(post.RequestId, cancellationToken);
        Result<string> draft = await draftGenerator.GenerateAsync(attemptId.Value, post.Channel, brief, cancellationToken);

        if (draft.IsSuccess)
        {
            post.CompleteDraftAttempt(attemptId.Value, draft.Value, dateTimeProvider.UtcNow);
        }
        else
        {
            TimeSpan? retryDelay = draft.Error == SocialDraftErrors.NotConfigured ? null : RetryDelay * post.DraftAttempts;
            post.FailDraftAttempt(attemptId.Value, draft.Error.Description, retryDelay, dateTimeProvider.UtcNow);
        }

        // This save fails when someone edited or rejected the post during the call. Their change wins.
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return true;
    }
}

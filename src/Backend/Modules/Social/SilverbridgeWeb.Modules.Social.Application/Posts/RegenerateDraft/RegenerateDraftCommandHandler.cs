using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.RegenerateDraft;

internal sealed class RegenerateDraftCommandHandler(
    ISocialPostRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RegenerateDraftCommand>
{
    public async Task<Result> Handle(RegenerateDraftCommand request, CancellationToken cancellationToken)
    {
        SocialPost? post = await repository.GetPostAsync(request.PostId, cancellationToken);
        if (post is null)
        {
            return Result.Failure(SocialPostErrors.NotFound(request.PostId));
        }

        Result result = post.Regenerate(request.ExpectedVersion, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(SocialPostErrors.VersionChanged);
    }
}

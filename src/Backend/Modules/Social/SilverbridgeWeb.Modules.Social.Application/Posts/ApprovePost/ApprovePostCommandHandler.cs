using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.ApprovePost;

internal sealed class ApprovePostCommandHandler(
    ISocialPostRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ApprovePostCommand>
{
    public async Task<Result> Handle(ApprovePostCommand request, CancellationToken cancellationToken)
    {
        SocialPost? post = await repository.GetPostAsync(request.PostId, cancellationToken);
        if (post is null)
        {
            return Result.Failure(SocialPostErrors.NotFound(request.PostId));
        }

        Result result = post.Approve(request.ExpectedVersion, request.UserId, request.UserName, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(SocialPostErrors.VersionChanged);
    }
}

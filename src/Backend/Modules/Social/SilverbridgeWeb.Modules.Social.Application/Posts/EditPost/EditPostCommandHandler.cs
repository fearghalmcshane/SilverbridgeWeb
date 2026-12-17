using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.EditPost;

internal sealed class EditPostCommandHandler(
    ISocialPostRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<EditPostCommand>
{
    public async Task<Result> Handle(EditPostCommand request, CancellationToken cancellationToken)
    {
        SocialPost? post = await repository.GetPostAsync(request.PostId, cancellationToken);
        if (post is null)
        {
            return Result.Failure(SocialPostErrors.NotFound(request.PostId));
        }

        Result result = post.Edit(request.Content, request.ExpectedVersion, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        return await unitOfWork.TrySaveChangesAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(SocialPostErrors.VersionChanged);
    }
}

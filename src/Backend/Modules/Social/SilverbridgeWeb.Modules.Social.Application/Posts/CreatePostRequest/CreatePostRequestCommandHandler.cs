using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.CreatePostRequest;

internal sealed class CreatePostRequestCommandHandler(
    ISocialPostRepository repository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreatePostRequestCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePostRequestCommand request, CancellationToken cancellationToken)
    {
        Result<SocialPostRequest> result = SocialPostRequest.Create(
            request.Brief,
            request.Channels,
            request.Jpeg?.ToArray(),
            request.ImageAltText,
            request.UserId,
            request.UserName,
            dateTimeProvider.UtcNow);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        repository.Insert(result.Value);
        await unitOfWork.TrySaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}

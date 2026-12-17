using FluentValidation;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.CreatePostRequest;

internal sealed class CreatePostRequestCommandValidator : AbstractValidator<CreatePostRequestCommand>
{
    public CreatePostRequestCommandValidator()
    {
        RuleFor(c => c.Brief).NotEmpty().MaximumLength(SocialPostRequest.MaxBriefLength);
        RuleForEach(c => c.Channels).IsInEnum();
        RuleFor(c => c.ImageAltText).MaximumLength(SocialPostRequest.MaxAltTextLength);
        RuleFor(c => c.UserId).NotEmpty();
    }
}

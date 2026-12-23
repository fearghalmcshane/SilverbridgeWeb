using FluentValidation;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.CreatePostRequest;

internal sealed class CreatePostRequestCommandValidator : AbstractValidator<CreatePostRequestCommand>
{
    public CreatePostRequestCommandValidator()
    {
        RuleFor(c => c.Brief.Type).IsInEnum();
        RuleFor(c => c.Brief.Tone).IsInEnum();
        RuleFor(c => c.Brief.Points).NotEmpty().MaximumLength(SocialPostRequest.MaxBriefLength);
        RuleFor(c => c.Brief.Link)
            .MaximumLength(SocialPostRequest.MaxLinkLength)
            .Must(BeAWebAddress).WithMessage("The link must be a full web address, starting with https://.");
        RuleForEach(c => c.Channels).IsInEnum();
        RuleFor(c => c.ImageAltText).MaximumLength(SocialPostRequest.MaxAltTextLength);
        RuleFor(c => c.UserId).NotEmpty();
    }

    private static bool BeAWebAddress(string? link) =>
        string.IsNullOrWhiteSpace(link) ||
        Uri.TryCreate(link.Trim(), UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}

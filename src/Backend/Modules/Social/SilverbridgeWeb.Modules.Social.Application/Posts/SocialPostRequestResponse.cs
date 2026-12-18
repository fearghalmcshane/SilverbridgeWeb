namespace SilverbridgeWeb.Modules.Social.Application.Posts;

public sealed record SocialPostRequestResponse
{
    public Guid Id { get; init; }

    public string Brief { get; init; }

    public bool HasImage { get; init; }

    public string? ImageAltText { get; init; }

    public string RequestedByName { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public IReadOnlyCollection<SocialPostResponse> Posts { get; init; } = [];

    internal const string Columns =
        $"""
         r.id AS {nameof(Id)},
         r.brief AS {nameof(Brief)},
         EXISTS (SELECT 1 FROM social.social_post_images i WHERE i.request_id = r.id) AS {nameof(HasImage)},
         r.image_alt_text AS {nameof(ImageAltText)},
         r.requested_by_name AS {nameof(RequestedByName)},
         r.created_at_utc AS {nameof(CreatedAtUtc)}
         """;
}

using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts;

public sealed record SocialPostResponse
{
    public Guid Id { get; init; }

    public Guid RequestId { get; init; }

    public SocialChannel Channel { get; init; }

    public SocialPostStatus Status { get; init; }

    public string Content { get; init; }

    public int Version { get; init; }

    public string? DraftError { get; init; }

    public string? ApprovedByName { get; init; }

    public DateTime? ApprovedAtUtc { get; init; }

    public int MaxLength => SocialPost.MaxLengthFor(Channel);

    internal const string Columns =
        $"""
         id AS {nameof(Id)},
         request_id AS {nameof(RequestId)},
         channel AS {nameof(Channel)},
         status AS {nameof(Status)},
         content AS {nameof(Content)},
         version AS {nameof(Version)},
         draft_error AS {nameof(DraftError)},
         approved_by_name AS {nameof(ApprovedByName)},
         approved_at_utc AS {nameof(ApprovedAtUtc)}
         """;
}

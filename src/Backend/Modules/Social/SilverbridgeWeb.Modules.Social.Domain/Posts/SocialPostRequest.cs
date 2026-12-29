using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <summary>What someone asked the club to post, with one <see cref="SocialPost"/> for each channel.</summary>
public sealed class SocialPostRequest : Entity
{
    public const int MaxBriefLength = 4000;
    public const int MaxAltTextLength = 500;
    public const int MaxLinkLength = 1000;
    public const string ManualSource = "Manual";

    private readonly List<SocialPost> _posts = [];

    private SocialPostRequest()
    {
    }

    public Guid Id { get; private set; }

    public SocialPostType Type { get; private set; }

    public string Brief { get; private set; }

    public SocialPostTone? Tone { get; private set; }

    public string? Link { get; private set; }

    public bool IncludeIrish { get; private set; }

    public string? ImageAltText { get; private set; }

    public SocialPostImage? Image { get; private set; }

    /// <summary>What the request came from, so articles and match results can create requests later.</summary>
    public string SourceType { get; private set; }

    public string? SourceId { get; private set; }

    public Guid RequestedByUserId { get; private set; }

    public string RequestedByName { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<SocialPost> Posts => [.. _posts];

    public static Result<SocialPostRequest> Create(
        SocialPostBrief brief,
        IReadOnlyCollection<SocialChannel> channels,
        byte[]? jpeg,
        string? imageAltText,
        Guid requestedByUserId,
        string requestedByName,
        DateTime utcNow)
    {
        if (channels.Count == 0)
        {
            return Result.Failure<SocialPostRequest>(SocialPostErrors.NoChannels);
        }

        if (jpeg is null && channels.Contains(SocialChannel.Instagram))
        {
            return Result.Failure<SocialPostRequest>(SocialPostErrors.InstagramNeedsImage);
        }

        if (jpeg is not null && string.IsNullOrWhiteSpace(imageAltText))
        {
            return Result.Failure<SocialPostRequest>(SocialPostErrors.ImageNeedsAltText);
        }

        var request = new SocialPostRequest
        {
            Id = Ulid.NewUlid().ToGuid(),
            Type = brief.Type,
            Brief = brief.Points.Trim(),
            Tone = brief.Tone,
            Link = string.IsNullOrWhiteSpace(brief.Link) ? null : brief.Link.Trim(),
            IncludeIrish = brief.IncludeIrish,
            ImageAltText = jpeg is null ? null : imageAltText!.Trim(),
            SourceType = ManualSource,
            RequestedByUserId = requestedByUserId,
            RequestedByName = requestedByName,
            CreatedAtUtc = utcNow
        };

        if (jpeg is not null)
        {
            request.Image = SocialPostImage.Create(request.Id, jpeg);
        }

        request._posts.AddRange(channels.Distinct().Order().Select(channel => SocialPost.Create(request.Id, channel, utcNow)));

        return request;
    }
}

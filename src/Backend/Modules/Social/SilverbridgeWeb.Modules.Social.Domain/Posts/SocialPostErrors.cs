using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

public static class SocialPostErrors
{
    public static readonly Error NoChannels = Error.Problem(
        "SocialPosts.NoChannels",
        "Choose at least one place to post.");

    public static readonly Error InstagramNeedsImage = Error.Problem(
        "SocialPosts.InstagramNeedsImage",
        "Instagram posts need a photo.");

    public static readonly Error ImageNeedsAltText = Error.Problem(
        "SocialPosts.ImageNeedsAltText",
        "Describe the photo for people who can't see it.");

    public static readonly Error EmptyContent = Error.Problem(
        "SocialPosts.EmptyContent",
        "The post needs some text.");

    public static readonly Error NotDrafted = Error.Conflict(
        "SocialPosts.NotDrafted",
        "Only a draft that is ready for review can be approved.");

    public static readonly Error AlreadyDrafting = Error.Conflict(
        "SocialPosts.AlreadyDrafting",
        "A draft is already being written.");

    public static readonly Error AlreadyRejected = Error.Conflict(
        "SocialPosts.AlreadyRejected",
        "The post has already been rejected.");

    public static readonly Error VersionChanged = Error.Conflict(
        "SocialPosts.VersionChanged",
        "Someone else changed this post. Reload it to see the latest version.");

    public static Error NotFound(Guid id) =>
        Error.NotFound("SocialPosts.NotFound", $"The social post with the identifier {id} was not found.");

    public static Error TooLong(SocialChannel channel, int maxLength) =>
        Error.Problem("SocialPosts.TooLong", $"{channel} posts can have at most {maxLength} characters.");
}

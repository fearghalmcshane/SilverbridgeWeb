using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Social.Application.Abstractions.Drafting;

/// <remarks>The descriptions are shown to the person writing the post, so they carry no technical detail.</remarks>
public static class SocialDraftErrors
{
    public static readonly Error NotConfigured = Error.Failure(
        "SocialDrafts.NotConfigured",
        "Automatic drafts aren't set up on this site. You can write the post yourself.");

    public static readonly Error Unavailable = Error.Failure(
        "SocialDrafts.Unavailable",
        "The draft writer couldn't be reached.");

    public static readonly Error Failed = Error.Failure(
        "SocialDrafts.Failed",
        "The draft writer couldn't finish this draft.");
}

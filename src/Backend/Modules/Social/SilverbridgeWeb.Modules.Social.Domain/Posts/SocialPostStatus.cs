namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <remarks>Approved is the last step for now: nothing in this module can publish.</remarks>
public enum SocialPostStatus
{
    Drafting = 0,
    DraftFailed = 1,
    Drafted = 2,
    Approved = 3,
    Rejected = 4
}

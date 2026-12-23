namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <summary>What a post is for. It decides how the draft is written and laid out.</summary>
public enum SocialPostType
{
    /// <summary>News and anything that fits no other type.</summary>
    News = 0,

    /// <summary>Christmas, St Patrick's Day, a thank you, good luck.</summary>
    Greeting = 1,
    Congratulations = 2,
    Fixture = 3,
    TeamLineout = 4,
    Result = 5,
    Event = 6,

    /// <summary>Something cancelled, postponed or changed.</summary>
    Cancellation = 7,
    Bereavement = 8
}

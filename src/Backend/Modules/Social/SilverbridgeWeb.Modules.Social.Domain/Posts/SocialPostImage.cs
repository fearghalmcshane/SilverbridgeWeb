namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <summary>The photo attached to a request. Always a JPEG, the only format Instagram accepts.</summary>
public sealed class SocialPostImage
{
    private SocialPostImage()
    {
    }

    public Guid RequestId { get; private set; }

    public byte[] Content { get; private set; }

    internal static SocialPostImage Create(Guid requestId, byte[] content) =>
        new() { RequestId = requestId, Content = content };
}

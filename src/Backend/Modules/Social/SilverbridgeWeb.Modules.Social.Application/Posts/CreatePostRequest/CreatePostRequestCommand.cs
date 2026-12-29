using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.CreatePostRequest;

public sealed record CreatePostRequestCommand(
    SocialPostBrief Brief,
    IReadOnlyCollection<SocialChannel> Channels,
    ReadOnlyMemory<byte>? Jpeg,
    string? ImageAltText,
    Guid UserId,
    string UserName) : ICommand<Guid>;

using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GetPostImage;

public sealed record GetPostImageQuery(Guid RequestId) : IQuery<ReadOnlyMemory<byte>>;

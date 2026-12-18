using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.RejectPost;

public sealed record RejectPostCommand(Guid PostId) : ICommand;

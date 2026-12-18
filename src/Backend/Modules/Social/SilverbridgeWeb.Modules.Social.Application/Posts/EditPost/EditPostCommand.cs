using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.EditPost;

public sealed record EditPostCommand(Guid PostId, string Content, int ExpectedVersion) : ICommand;

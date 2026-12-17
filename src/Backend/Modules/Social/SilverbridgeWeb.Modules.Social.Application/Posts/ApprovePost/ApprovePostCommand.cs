using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.ApprovePost;

public sealed record ApprovePostCommand(Guid PostId, int ExpectedVersion, Guid UserId, string UserName) : ICommand;

using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.RegenerateDraft;

public sealed record RegenerateDraftCommand(Guid PostId, int ExpectedVersion) : ICommand;

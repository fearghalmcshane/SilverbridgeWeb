using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Social.Application.Posts.GenerateNextDraft;

/// <summary>Writes the next draft that is due. Returns <see langword="false"/> when there was nothing to do.</summary>
public sealed record GenerateNextDraftCommand : ICommand<bool>;

using SilverbridgeWeb.Common.Application.Messaging;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.CreateResource;

public sealed record CreateResourceCommand(
    ResourceKind Kind,
    ResourceContent Content,
    ResourceUpload? File,
    CoachingActor Author) : ICommand<Guid>;

/// <param name="Content">Must be seekable. The caller disposes it.</param>
public sealed record ResourceUpload(Stream Content, string FileName, long SizeInBytes);

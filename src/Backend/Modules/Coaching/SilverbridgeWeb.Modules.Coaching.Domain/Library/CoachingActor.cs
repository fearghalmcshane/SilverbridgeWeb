namespace SilverbridgeWeb.Modules.Coaching.Domain.Library;

/// <summary>The person using the library, and whether they look after it (the Coaching Officer or an administrator).</summary>
public sealed record CoachingActor(Guid UserId, string Name, bool CanManage);

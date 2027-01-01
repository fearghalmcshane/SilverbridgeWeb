using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

public static class SessionErrors
{
    public static readonly Error DrillNotFound =
        Error.Problem("Sessions.DrillNotFound", "One of the drills you added isn't there any more. Take it out and try again.");

    public static Error NotFound(Guid sessionId) =>
        Error.NotFound("Sessions.NotFound", $"The session with the identifier {sessionId} was not found");

    public static Error DrillsNotShared(IEnumerable<string> titles) =>
        Error.Problem(
            "Sessions.DrillsNotShared",
            $"Other coaches can't use these drills: {string.Join(", ", titles)}. Send each one for approval first, or take it out of the session.");

    public static Error DrillsNotPublished(IEnumerable<string> titles) =>
        Error.Problem(
            "Sessions.DrillsNotPublished",
            $"These drills have to be in the library first: {string.Join(", ", titles)}. Publish each one, or take it out of the session.");

    public static Error DrillsNotRestored(IEnumerable<string> titles) =>
        Error.Problem(
            "Sessions.DrillsNotRestored",
            $"These drills aren't in the library any more: {string.Join(", ", titles)}. Put each one back first, or copy the session and take it out of the copy.");
}

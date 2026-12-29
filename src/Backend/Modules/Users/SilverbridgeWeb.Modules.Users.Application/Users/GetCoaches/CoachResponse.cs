namespace SilverbridgeWeb.Modules.Users.Application.Users.GetCoaches;

/// <remarks>Leaves out people's other roles, which the Coaching Officer has no need to see.</remarks>
public sealed record CoachResponse(Guid Id, string Email, string FirstName, string LastName, bool IsCoach);

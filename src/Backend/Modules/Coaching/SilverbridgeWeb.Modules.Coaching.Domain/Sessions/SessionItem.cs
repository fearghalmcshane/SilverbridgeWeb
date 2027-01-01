using SilverbridgeWeb.Modules.Coaching.Domain.Drills;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

/// <summary>One part of a session: a drill from the library, or something else such as a water break.</summary>
/// <param name="Title">For a drill, its name when the session was saved, in case the drill is deleted later.</param>
/// <param name="Minutes">For this session. The drill keeps its own time.</param>
public sealed record SessionItem(DrillSection Section, Guid? DrillId, string? Title, int Minutes, string? Note);

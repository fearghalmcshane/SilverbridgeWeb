namespace SilverbridgeWeb.Modules.Coaching.Domain.Library;

/// <summary>
/// Who an item suits. An age range, not a named team: the players in "U16 boys" change every year, but a session for
/// 14 to 16 year olds stays right.
/// </summary>
public sealed record Audience(GaelicCode Code, PlayerGroup Group, int MinAge, int MaxAge)
{
    /// <summary>Nursery.</summary>
    public const int YoungestAge = 4;

    /// <summary>Stands for every adult team.</summary>
    public const int AdultAge = 21;
}

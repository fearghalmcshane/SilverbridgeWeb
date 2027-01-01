using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Sessions.GetSessions;

public sealed record SessionSummaryResponse
{
    public Guid Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public GaelicCode Code { get; init; }

    public PlayerGroup Group { get; init; }

    public int MinAge { get; init; }

    public int MaxAge { get; init; }

    public int DurationMinutes { get; init; }

    public int DrillCount { get; init; }

    public PublicationStatus Status { get; init; }

    public string AuthorName { get; init; } = string.Empty;

    public DateTime UpdatedAtUtc { get; init; }
}

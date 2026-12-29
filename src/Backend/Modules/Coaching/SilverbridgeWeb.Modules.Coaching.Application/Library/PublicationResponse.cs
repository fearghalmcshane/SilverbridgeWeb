using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Library;

/// <summary>An item's status, and what the person asking may do with it.</summary>
public sealed record PublicationResponse(
    PublicationStatus Status,
    string AuthorName,
    string? ReviewNote,
    int Version,
    DateTime UpdatedAtUtc,
    bool CanEdit,
    bool CanDelete,
    IReadOnlyList<PublicationAction> Actions)
{
    internal static PublicationResponse From(Publication publication, CoachingActor actor) => new(
        publication.Status,
        publication.AuthorName,
        publication.ReviewNote,
        publication.Version,
        publication.UpdatedAtUtc,
        publication.CanEdit(actor),
        publication.CanDelete(actor),
        publication.AllowedActions(actor));
}

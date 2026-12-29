using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Library;

/// <summary>Where a library item is between draft and published, and who may do what with it.</summary>
public sealed class Publication
{
    private Publication()
    {
    }

    public PublicationStatus Status { get; private set; }

    public Guid AuthorId { get; private set; }

    public string AuthorName { get; private set; }

    /// <summary>What the Coaching Officer asked the author to change.</summary>
    public string? ReviewNote { get; private set; }

    /// <summary>Goes up with every change, so nobody overwrites or approves something they haven't seen.</summary>
    public int Version { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public bool CanView(CoachingActor actor) => Status switch
    {
        PublicationStatus.Published => true,
        PublicationStatus.Draft => IsAuthor(actor),
        _ => IsAuthor(actor) || actor.CanManage
    };

    public bool CanEdit(CoachingActor actor) => Status switch
    {
        PublicationStatus.Draft => IsAuthor(actor),
        PublicationStatus.Submitted or PublicationStatus.Published => actor.CanManage,
        _ => false
    };

    public bool CanDelete(CoachingActor actor) => Status switch
    {
        PublicationStatus.Draft => IsAuthor(actor),
        PublicationStatus.Archived => actor.CanManage,
        _ => false
    };

    public IReadOnlyList<PublicationAction> AllowedActions(CoachingActor actor) => Status switch
    {
        PublicationStatus.Draft when IsAuthor(actor) => [actor.CanManage ? PublicationAction.Publish : PublicationAction.Submit],
        PublicationStatus.Submitted when actor.CanManage => [PublicationAction.Publish, PublicationAction.Return],
        PublicationStatus.Submitted when IsAuthor(actor) => [PublicationAction.Withdraw],
        PublicationStatus.Published when actor.CanManage => [PublicationAction.Archive],
        PublicationStatus.Archived when actor.CanManage => [PublicationAction.Restore],
        _ => []
    };

    internal static Publication Start(CoachingActor author, DateTime utcNow) => new()
    {
        Status = PublicationStatus.Draft,
        AuthorId = author.UserId,
        AuthorName = author.Name,
        Version = 1,
        CreatedAtUtc = utcNow,
        UpdatedAtUtc = utcNow
    };

    internal Result RecordEdit(int expectedVersion, CoachingActor actor, DateTime utcNow) =>
        CanEdit(actor) ? Change(expectedVersion, utcNow) : Result.Failure(LibraryErrors.NotAllowed);

    internal Result Apply(PublicationAction action, string? note, int expectedVersion, CoachingActor actor, DateTime utcNow)
    {
        if (!AllowedActions(actor).Contains(action))
        {
            return Result.Failure(LibraryErrors.NotAllowed);
        }

        if (action == PublicationAction.Return && string.IsNullOrWhiteSpace(note))
        {
            return Result.Failure(LibraryErrors.NoteRequired);
        }

        Result result = Change(expectedVersion, utcNow);
        if (result.IsFailure)
        {
            return result;
        }

        ReviewNote = action == PublicationAction.Return ? note!.Trim() : null;
        Status = action switch
        {
            PublicationAction.Submit => PublicationStatus.Submitted,
            PublicationAction.Withdraw or PublicationAction.Return => PublicationStatus.Draft,
            PublicationAction.Archive => PublicationStatus.Archived,
            _ => PublicationStatus.Published
        };

        return Result.Success();
    }

    private Result Change(int expectedVersion, DateTime utcNow)
    {
        if (Version != expectedVersion)
        {
            return Result.Failure(LibraryErrors.VersionChanged);
        }

        Version++;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    private bool IsAuthor(CoachingActor actor) => AuthorId == actor.UserId;
}

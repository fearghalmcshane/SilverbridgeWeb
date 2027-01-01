using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

/// <summary>
/// A training session made from drills and other activities. It points to its drills, so it always shows their latest
/// version. A shared session only has drills that the same people can see.
/// </summary>
public sealed class Session : Entity
{
    public const int MaxTitleLength = 120;

    private Session()
    {
    }

    public Guid Id { get; private set; }

    public string Title { get; private set; }

    public string Summary { get; private set; }

    public string? Notes { get; private set; }

    public Audience Audience { get; private set; }

    /// <summary>In the order they happen.</summary>
    public IReadOnlyList<SessionItem> Items { get; private set; } = [];

    public Publication Publication { get; private set; }

    /// <param name="drills">The drills that the content names, as far as they still exist.</param>
    public static Result<Session> Create(
        SessionContent content,
        IReadOnlyCollection<Drill> drills,
        CoachingActor author,
        DateTime utcNow)
    {
        var session = new Session
        {
            Id = Ulid.NewUlid().ToGuid(),
            Publication = Publication.Start(author, utcNow)
        };

        Result result = session.CheckNewDrills(content, drills, author);
        if (result.IsFailure)
        {
            return Result.Failure<Session>(result.Error);
        }

        session.SetContent(content, drills);

        return session;
    }

    /// <param name="drills">The drills that the content names, as far as they still exist.</param>
    public Result Edit(
        SessionContent content,
        IReadOnlyCollection<Drill> drills,
        int expectedVersion,
        CoachingActor actor,
        DateTime utcNow)
    {
        if (Publication.CanEdit(actor))
        {
            Result check = CheckNewDrills(content, drills, actor);
            if (check.IsFailure)
            {
                return check;
            }
        }

        Result result = Publication.RecordEdit(expectedVersion, actor, utcNow);
        if (result.IsSuccess)
        {
            SetContent(content, drills);
        }

        return result;
    }

    /// <param name="drills">The session's drills, as far as they still exist.</param>
    public Result ChangeStatus(
        PublicationAction action,
        string? note,
        IReadOnlyCollection<Drill> drills,
        int expectedVersion,
        CoachingActor actor,
        DateTime utcNow)
    {
        if (action is PublicationAction.Submit or PublicationAction.Publish && Publication.AllowedActions(actor).Contains(action))
        {
            PublicationStatus next = action == PublicationAction.Submit ? PublicationStatus.Submitted : PublicationStatus.Published;
            Result check = CheckShared(Items.Where(item => item.DrillId is not null), drills, next);
            if (check.IsFailure)
            {
                return check;
            }
        }

        return Publication.Apply(action, note, expectedVersion, actor, utcNow);
    }

    /// <summary>A draft of their own for another coach to adapt.</summary>
    public Session Duplicate(CoachingActor actor, DateTime utcNow)
    {
        const string suffix = " (copy)";
        string title = Title.Length + suffix.Length > MaxTitleLength ? Title[..(MaxTitleLength - suffix.Length)] : Title;

        return new Session
        {
            Id = Ulid.NewUlid().ToGuid(),
            Title = title + suffix,
            Summary = Summary,
            Notes = Notes,
            Audience = Audience,
            Items = Items,
            Publication = Publication.Start(actor, utcNow)
        };
    }

    public SessionContent GetContent() => new()
    {
        Title = Title,
        Summary = Summary,
        Notes = Notes,
        Audience = Audience,
        Items = Items
    };

    /// <summary>Only checks drills that are new to the session, so one that was archived since doesn't block other changes.</summary>
    private Result CheckNewDrills(SessionContent content, IReadOnlyCollection<Drill> drills, CoachingActor actor)
    {
        HashSet<Guid?> known = [.. Items.Select(item => item.DrillId)];
        SessionItem[] added = [.. content.Items.Where(item => item.DrillId is not null && !known.Contains(item.DrillId))];

        return added.All(item => drills.Any(drill => drill.Id == item.DrillId && drill.Publication.CanView(actor)))
            ? CheckShared(added, drills, Publication.Status)
            : Result.Failure(SessionErrors.DrillNotFound);
    }

    /// <summary>Whether everyone who can see the session in this status can see its drills too.</summary>
    private static Result CheckShared(IEnumerable<SessionItem> items, IReadOnlyCollection<Drill> drills, PublicationStatus status)
    {
        if (status is not (PublicationStatus.Submitted or PublicationStatus.Published))
        {
            return Result.Success();
        }

        string[] titles =
        [
            .. items
                .Where(item => !drills.Any(drill => drill.Id == item.DrillId && IsShared(drill.Publication.Status)))
                .Select(item => drills.FirstOrDefault(drill => drill.Id == item.DrillId)?.Title ?? item.Title ?? "a deleted drill")
                .Distinct()
        ];

        return titles switch
        {
            [] => Result.Success(),
            _ when status == PublicationStatus.Submitted => Result.Failure(SessionErrors.DrillsNotShared(titles)),
            _ => Result.Failure(SessionErrors.DrillsNotPublished(titles))
        };

        bool IsShared(PublicationStatus drillStatus) =>
            drillStatus == PublicationStatus.Published ||
            drillStatus == PublicationStatus.Submitted && status == PublicationStatus.Submitted;
    }

    private void SetContent(SessionContent content, IReadOnlyCollection<Drill> drills)
    {
        var knownTitles = Items.Where(item => item.DrillId is not null)
            .DistinctBy(item => item.DrillId)
            .ToDictionary(item => item.DrillId!.Value, item => item.Title);

        Title = content.Title.Trim();
        Summary = content.Summary.Trim();
        Notes = Clean(content.Notes);
        Audience = content.Audience;
        Items =
        [
            .. content.Items
                .OrderBy(item => item.Section)
                .Select(item => item with { Title = TitleOf(item), Note = Clean(item.Note) })
        ];

        string? TitleOf(SessionItem item) => item.DrillId is not { } drillId
            ? Clean(item.Title)
            : drills.FirstOrDefault(drill => drill.Id == drillId)?.Title ?? knownTitles.GetValueOrDefault(drillId);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

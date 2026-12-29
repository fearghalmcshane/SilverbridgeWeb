using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.UnitTests;

public sealed class DrillPublicationTests
{
    private static readonly DateTime _now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    private static readonly CoachingActor _author = new(Guid.NewGuid(), "Pat", CanManage: false);
    private static readonly CoachingActor _otherCoach = new(Guid.NewGuid(), "Niamh", CanManage: false);
    private static readonly CoachingActor _officer = new(Guid.NewGuid(), "Tom", CanManage: true);

    [Fact]
    public void Draft_IsPrivateToItsAuthor()
    {
        Drill drill = CreateDrill();

        Assert.True(drill.Publication.CanView(_author));
        Assert.False(drill.Publication.CanView(_otherCoach));
        Assert.False(drill.Publication.CanView(_officer));
    }

    [Fact]
    public void Drill_ReachesOtherCoachesOnlyThroughTheOfficer()
    {
        Drill drill = CreateDrill();

        Assert.Equal(LibraryErrors.NotAllowed, Change(drill, PublicationAction.Publish, _author).Error);

        Assert.True(Change(drill, PublicationAction.Submit, _author).IsSuccess);
        Assert.False(drill.Publication.CanView(_otherCoach));
        Assert.Equal(LibraryErrors.NotAllowed, Change(drill, PublicationAction.Publish, _author).Error);

        Assert.True(Change(drill, PublicationAction.Publish, _officer).IsSuccess);
        Assert.True(drill.Publication.CanView(_otherCoach));
    }

    [Fact]
    public void Officer_PublishesTheirOwnDraftDirectly()
    {
        var drill = Drill.Create(new DrillContent { Title = "Drill" }, _officer, _now);

        Assert.Equal([PublicationAction.Publish], drill.Publication.AllowedActions(_officer));
    }

    [Fact]
    public void Author_CannotChangeWhatWasSubmittedOrPublished()
    {
        Drill drill = CreateDrill();
        Change(drill, PublicationAction.Submit, _author);

        Assert.Equal(LibraryErrors.NotAllowed, drill.Edit(new DrillContent(), 2, _author, _now).Error);

        Change(drill, PublicationAction.Publish, _officer);

        Assert.Equal(LibraryErrors.NotAllowed, drill.Edit(new DrillContent(), 3, _author, _now).Error);
        Assert.True(drill.Edit(new DrillContent { Title = "Better" }, 3, _officer, _now).IsSuccess);
        Assert.Equal("Better", drill.Title);
    }

    [Fact]
    public void Return_NeedsANoteAndGivesTheDraftBackWithIt()
    {
        Drill drill = CreateDrill();
        Change(drill, PublicationAction.Submit, _author);

        Assert.Equal(LibraryErrors.NoteRequired, Change(drill, PublicationAction.Return, _officer, " ").Error);
        Assert.True(Change(drill, PublicationAction.Return, _officer, "Add the numbers").IsSuccess);

        Assert.Equal(PublicationStatus.Draft, drill.Publication.Status);
        Assert.Equal("Add the numbers", drill.Publication.ReviewNote);
        Assert.False(drill.Publication.CanView(_officer));

        Change(drill, PublicationAction.Submit, _author);
        Assert.Null(drill.Publication.ReviewNote);
    }

    [Fact]
    public void OutOfDateChange_IsRefusedAndChangesNothing()
    {
        Drill drill = CreateDrill();
        drill.Edit(new DrillContent { Title = "Second" }, 1, _author, _now);

        Assert.Equal(LibraryErrors.VersionChanged, drill.Edit(new DrillContent { Title = "Stale" }, 1, _author, _now).Error);
        Assert.Equal(LibraryErrors.VersionChanged, drill.ChangeStatus(PublicationAction.Submit, null, 1, _author, _now).Error);
        Assert.Equal("Second", drill.Title);
        Assert.Equal(PublicationStatus.Draft, drill.Publication.Status);
    }

    [Fact]
    public void Delete_IsOnlyForOwnDraftsAndTheOfficersArchive()
    {
        Drill drill = CreateDrill();
        Assert.True(drill.Publication.CanDelete(_author));

        Change(drill, PublicationAction.Submit, _author);
        Change(drill, PublicationAction.Publish, _officer);
        Assert.False(drill.Publication.CanDelete(_author));
        Assert.False(drill.Publication.CanDelete(_officer));

        Change(drill, PublicationAction.Archive, _officer);
        Assert.False(drill.Publication.CanDelete(_author));
        Assert.True(drill.Publication.CanDelete(_officer));
    }

    [Fact]
    public void Duplicate_IsTheOtherCoachsOwnDraftAndItsTitleStillFits()
    {
        var original = Drill.Create(new DrillContent { Title = new string('a', Drill.MaxTitleLength), Setup = "Cones" }, _author, _now);

        Drill copy = original.Duplicate(_otherCoach, _now);

        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal(_otherCoach.UserId, copy.Publication.AuthorId);
        Assert.Equal(PublicationStatus.Draft, copy.Publication.Status);
        Assert.Equal(Drill.MaxTitleLength, copy.Title.Length);
        Assert.EndsWith(" (copy)", copy.Title, StringComparison.Ordinal);
        Assert.Equal("Cones", copy.Setup);
    }

    private static Drill CreateDrill() => Drill.Create(new DrillContent { Title = "Drill" }, _author, _now);

    private static Result Change(Drill drill, PublicationAction action, CoachingActor actor, string? note = null) =>
        drill.ChangeStatus(action, note, drill.Publication.Version, actor, _now);
}

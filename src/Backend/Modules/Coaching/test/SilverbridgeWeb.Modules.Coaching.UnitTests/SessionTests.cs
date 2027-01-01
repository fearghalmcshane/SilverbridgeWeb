using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Domain.Drills;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Sessions;

namespace SilverbridgeWeb.Modules.Coaching.UnitTests;

public sealed class SessionTests
{
    private static readonly DateTime _now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly CoachingActor _author = new(Guid.NewGuid(), "Pat", CanManage: false);
    private static readonly CoachingActor _otherCoach = new(Guid.NewGuid(), "Niamh", CanManage: false);
    private static readonly CoachingActor _officer = new(Guid.NewGuid(), "Tom", CanManage: true);

    [Fact]
    public void Items_AreInSessionOrderAndUseTheDrillsOwnName()
    {
        Drill drill = CreateDrill("Third man run", _author);

        Session session = Create(
            [
                new SessionItem(DrillSection.CoolDown, null, " Stretch ", 5, " "),
                new SessionItem(DrillSection.Skills, drill.Id, "Something else", 15, "Left foot only"),
                new SessionItem(DrillSection.Skills, null, "Water", 2, null)
            ],
            drill);

        Assert.Equal(
            [
                new SessionItem(DrillSection.Skills, drill.Id, "Third man run", 15, "Left foot only"),
                new SessionItem(DrillSection.Skills, null, "Water", 2, null),
                new SessionItem(DrillSection.CoolDown, null, "Stretch", 5, null)
            ],
            session.Items);
    }

    [Fact]
    public void Drill_MustExistAndBeVisibleToTheCoach()
    {
        Drill someoneElses = CreateDrill("Private", _otherCoach);
        SessionContent content = Content([Use(someoneElses)]);

        Assert.Equal(SessionErrors.DrillNotFound, Session.Create(content, [], _author, _now).Error);
        Assert.Equal(SessionErrors.DrillNotFound, Session.Create(content, [someoneElses], _author, _now).Error);
    }

    [Fact]
    public void Session_IsOnlySharedWithDrillsThatOthersCanSee()
    {
        Drill drill = CreateDrill("Third man run", _author);
        Session session = Create([Use(drill)], drill);

        Result submitted = Change(session, PublicationAction.Submit, _author, drill);
        Assert.Equal("Sessions.DrillsNotShared", submitted.Error.Code);
        Assert.Contains("Third man run", submitted.Error.Description, StringComparison.Ordinal);
        Assert.Equal(PublicationStatus.Draft, session.Publication.Status);

        drill.ChangeStatus(PublicationAction.Submit, null, 1, _author, _now);
        Assert.True(Change(session, PublicationAction.Submit, _author, drill).IsSuccess);
        Assert.Equal("Sessions.DrillsNotPublished", Change(session, PublicationAction.Publish, _officer, drill).Error.Code);

        drill.ChangeStatus(PublicationAction.Publish, null, 2, _officer, _now);
        Assert.True(Change(session, PublicationAction.Publish, _officer, drill).IsSuccess);
    }

    [Fact]
    public void SharedSession_RefusesANewDraftDrillButKeepsAnArchivedOne()
    {
        Drill archived = CreateDrill("Old", _officer);
        archived.ChangeStatus(PublicationAction.Publish, null, 1, _officer, _now);
        Session session = Session.Create(Content([Use(archived)]), [archived], _officer, _now).Value;
        Change(session, PublicationAction.Publish, _officer, archived);
        archived.ChangeStatus(PublicationAction.Archive, null, 2, _officer, _now);
        Drill draft = CreateDrill("New", _officer);

        Result withDraft = session.Edit(Content([Use(archived), Use(draft)]), [archived, draft], 2, _officer, _now);
        Result withoutDraft = session.Edit(Content([Use(archived)]), [archived], 2, _officer, _now);

        Assert.Equal("Sessions.DrillsNotPublished", withDraft.Error.Code);
        Assert.True(withoutDraft.IsSuccess);
    }

    [Fact]
    public void Restore_NeedsTheDrillsToBePublished()
    {
        Drill drill = CreateDrill("Third man run", _officer);
        drill.ChangeStatus(PublicationAction.Publish, null, 1, _officer, _now);
        Session session = Session.Create(Content([Use(drill)]), [drill], _officer, _now).Value;
        Change(session, PublicationAction.Publish, _officer, drill);
        Change(session, PublicationAction.Archive, _officer, drill);
        drill.ChangeStatus(PublicationAction.Archive, null, 2, _officer, _now);

        Assert.Equal("Sessions.DrillsNotRestored", Change(session, PublicationAction.Restore, _officer, drill).Error.Code);
        Assert.Equal(PublicationStatus.Archived, session.Publication.Status);

        drill.ChangeStatus(PublicationAction.Restore, null, 3, _officer, _now);
        Assert.True(Change(session, PublicationAction.Restore, _officer, drill).IsSuccess);
    }

    [Fact]
    public void DrillThatIsPrivateAgain_KeepsTheNameTheOfficerAlreadyKnew()
    {
        Drill drill = CreateDrill("Third man run", _author);
        drill.ChangeStatus(PublicationAction.Submit, null, 1, _author, _now);
        Session session = Create([Use(drill)], drill);
        Change(session, PublicationAction.Submit, _author, drill);
        drill.ChangeStatus(PublicationAction.Withdraw, null, 2, _author, _now);
        drill.Edit(new DrillContent { Title = "Secret" }, 3, _author, _now);

        string error = Change(session, PublicationAction.Publish, _officer, drill).Error.Description;
        Result edited = session.Edit(Content([Use(drill)]), [drill], 2, _officer, _now);

        Assert.Contains("Third man run", error, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret", error, StringComparison.Ordinal);
        Assert.True(edited.IsSuccess);
        Assert.Equal("Third man run", Assert.Single(session.Items).Title);
    }

    [Fact]
    public void DeletedDrill_KeepsItsNameAndBlocksSharing()
    {
        Drill drill = CreateDrill("Third man run", _author);
        Session session = Create([Use(drill)], drill);

        Assert.True(session.Edit(Content([new SessionItem(DrillSection.Skills, drill.Id, null, 20, null)]), [], 1, _author, _now).IsSuccess);

        Assert.Equal("Third man run", Assert.Single(session.Items).Title);
        Assert.Contains("Third man run", Change(session, PublicationAction.Submit, _author).Error.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Edit_ByAnotherCoachIsNotAllowed()
    {
        Session session = Create([new SessionItem(DrillSection.WarmUp, null, "Jog", 5, null)]);

        Assert.Equal(LibraryErrors.NotAllowed, session.Edit(Content([]), [], 1, _otherCoach, _now).Error);
    }

    [Fact]
    public void Duplicate_IsTheOtherCoachsOwnDraft()
    {
        Session session = Create([new SessionItem(DrillSection.WarmUp, null, "Jog", 5, null)]);

        Session copy = session.Duplicate(_otherCoach, _now);

        Assert.NotEqual(session.Id, copy.Id);
        Assert.Equal("Tuesday (copy)", copy.Title);
        Assert.Equal(session.Items, copy.Items);
        Assert.Equal(_otherCoach.UserId, copy.Publication.AuthorId);
        Assert.Equal(PublicationStatus.Draft, copy.Publication.Status);
    }

    private static Drill CreateDrill(string title, CoachingActor author) =>
        Drill.Create(new DrillContent { Title = title }, author, _now);

    private static SessionItem Use(Drill drill) => new(DrillSection.Skills, drill.Id, null, 10, null);

    private static SessionContent Content(IReadOnlyList<SessionItem> items) =>
        new() { Title = "Tuesday", Summary = "Passing", Items = items };

    private static Session Create(IReadOnlyList<SessionItem> items, params Drill[] drills) =>
        Session.Create(Content(items), drills, _author, _now).Value;

    private static Result Change(Session session, PublicationAction action, CoachingActor actor, params Drill[] drills) =>
        session.ChangeStatus(action, null, drills, session.Publication.Version, actor, _now);
}

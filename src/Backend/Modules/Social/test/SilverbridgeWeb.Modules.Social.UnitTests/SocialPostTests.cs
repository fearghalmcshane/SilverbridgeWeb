using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Social.Domain.Posts;

namespace SilverbridgeWeb.Modules.Social.UnitTests;

public sealed class SocialPostTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 20, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);
    private static readonly Guid Approver = Guid.Parse("0198a000-0000-7000-8000-000000000001");

    [Fact]
    public void Create_MakesOnePostPerChannel()
    {
        Result<SocialPostRequest> result = Create([SocialChannel.WhatsApp, SocialChannel.Facebook, SocialChannel.Facebook]);

        Assert.Equal([SocialChannel.Facebook, SocialChannel.WhatsApp], result.Value.Posts.Select(p => p.Channel));
        Assert.All(result.Value.Posts, p => Assert.Equal(SocialPostStatus.Drafting, p.Status));
    }

    [Fact]
    public void Create_NeedsAChannel() => Assert.Equal(SocialPostErrors.NoChannels, Create([]).Error);

    [Fact]
    public void Create_NeedsAPhotoForInstagram() =>
        Assert.Equal(SocialPostErrors.InstagramNeedsImage, Create([SocialChannel.Instagram]).Error);

    [Fact]
    public void Create_NeedsAltTextForAPhoto() =>
        Assert.Equal(SocialPostErrors.ImageNeedsAltText, Create([SocialChannel.Instagram], [1], " ").Error);

    [Fact]
    public void Approve_RecordsWhoApprovedWhichVersion()
    {
        SocialPost post = Drafted();

        Result result = post.Approve(post.Version, Approver, "Pat", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(SocialPostStatus.Approved, post.Status);
        Assert.Equal((Approver, "Pat", Now, post.Version), (post.ApprovedByUserId, post.ApprovedByName, post.ApprovedAtUtc, post.ApprovedVersion));
    }

    [Fact]
    public void Approve_RefusesAVersionTheApproverHasNotSeen()
    {
        SocialPost post = Drafted();
        int seen = post.Version;
        post.Edit("Changed", seen, Now);

        Assert.Equal(SocialPostErrors.VersionChanged, post.Approve(seen, Approver, "Pat", Now).Error);
    }

    [Fact]
    public void Approve_RefusesAnUnfinishedDraft() =>
        Assert.Equal(SocialPostErrors.NotDrafted, NewPost().Approve(0, Approver, "Pat", Now).Error);

    [Fact]
    public void Approve_RefusesAnAiDraftThatIsTooLong()
    {
        SocialPost post = NewPost();
        post.CompleteDraftAttempt(post.StartDraftAttempt(Now, Timeout)!.Value, new string('a', 5001), Now);

        Assert.Equal("SocialPosts.TooLong", post.Approve(post.Version, Approver, "Pat", Now).Error.Code);
    }

    [Fact]
    public void Edit_RemovesTheApproval()
    {
        SocialPost post = Drafted();
        post.Approve(post.Version, Approver, "Pat", Now);

        post.Edit("New words", post.Version, Now);

        Assert.Equal(SocialPostStatus.Drafted, post.Status);
        Assert.Null(post.ApprovedByUserId);
        Assert.Null(post.ApprovedVersion);
    }

    [Fact]
    public void Edit_WinsOverADraftStillBeingWritten()
    {
        SocialPost post = NewPost();
        Guid attemptId = post.StartDraftAttempt(Now, Timeout)!.Value;
        post.Edit("Written by hand", post.Version, Now);

        Assert.False(post.CompleteDraftAttempt(attemptId, "Written by AI", Now));
        Assert.Equal("Written by hand", post.Content);
    }

    [Fact]
    public void StartDraftAttempt_WaitsForTheRunningAttempt_ThenReplacesIt()
    {
        SocialPost post = NewPost();
        Guid first = post.StartDraftAttempt(Now, Timeout)!.Value;

        Assert.Null(post.StartDraftAttempt(Now.AddMinutes(1), Timeout));
        Guid second = post.StartDraftAttempt(Now + Timeout, Timeout)!.Value;

        Assert.False(post.CompleteDraftAttempt(first, "Late", Now));
        Assert.True(post.CompleteDraftAttempt(second, "In time", Now));
    }

    [Fact]
    public void FailDraftAttempt_GivesUpAfterTheLastAttempt()
    {
        SocialPost post = NewPost();
        for (int i = 0; i < SocialPost.MaxDraftAttempts; i++)
        {
            Assert.Equal(SocialPostStatus.Drafting, post.Status);
            post.FailDraftAttempt(post.StartDraftAttempt(Now, Timeout)!.Value, "No answer", TimeSpan.Zero, Now);
        }

        Assert.Equal(SocialPostStatus.DraftFailed, post.Status);
        Assert.Equal("No answer", post.DraftError);
    }

    [Fact]
    public void Regenerate_RemovesTheApprovalAndDraftsAgain()
    {
        SocialPost post = Drafted();
        post.Approve(post.Version, Approver, "Pat", Now);

        Assert.True(post.Regenerate(post.Version, Now).IsSuccess);

        Assert.Equal(SocialPostStatus.Drafting, post.Status);
        Assert.Null(post.ApprovedVersion);
        Assert.NotNull(post.StartDraftAttempt(Now, Timeout));
    }

    [Fact]
    public void Reject_RemovesTheApproval()
    {
        SocialPost post = Drafted();
        post.Approve(post.Version, Approver, "Pat", Now);

        post.Reject(Now);

        Assert.Equal(SocialPostStatus.Rejected, post.Status);
        Assert.Null(post.ApprovedVersion);
    }

    private static Result<SocialPostRequest> Create(SocialChannel[] channels, byte[]? jpeg = null, string? altText = null) =>
        SocialPostRequest.Create(new SocialPostBrief(SocialPostType.News, "Training is on"), channels, jpeg, altText, Approver, "Pat", Now);

    private static SocialPost NewPost() => Create([SocialChannel.Facebook]).Value.Posts.Single();

    private static SocialPost Drafted()
    {
        SocialPost post = NewPost();
        post.CompleteDraftAttempt(post.StartDraftAttempt(Now, Timeout)!.Value, "Training is on!", Now);
        return post;
    }
}

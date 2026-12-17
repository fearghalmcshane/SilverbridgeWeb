using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Social.Domain.Posts;

/// <summary>The post for one channel: its text, and where it is between drafting and approval.</summary>
public sealed class SocialPost : Entity
{
    public const int MaxDraftAttempts = 3;

    private SocialPost()
    {
    }

    public Guid Id { get; private set; }

    public Guid RequestId { get; private set; }

    public SocialChannel Channel { get; private set; }

    public SocialPostStatus Status { get; private set; }

    public string Content { get; private set; }

    /// <summary>Goes up each time the text changes. An approval is for one exact version.</summary>
    public int Version { get; private set; }

    public string? DraftError { get; private set; }

    public int DraftAttempts { get; private set; }

    /// <summary>The draft attempt in progress. A reply from any other attempt is out of date and ignored.</summary>
    public Guid? CurrentAttemptId { get; private set; }

    /// <summary>When a draft may next be attempted. While an attempt runs, this is when it is presumed lost.</summary>
    public DateTime? NextAttemptAtUtc { get; private set; }

    public Guid? ApprovedByUserId { get; private set; }

    public string? ApprovedByName { get; private set; }

    public DateTime? ApprovedAtUtc { get; private set; }

    public int? ApprovedVersion { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static int MaxLengthFor(SocialChannel channel) => channel switch
    {
        SocialChannel.Facebook => 5000,
        SocialChannel.Instagram => 2200,
        SocialChannel.WhatsApp => 4000,
        _ => throw new ArgumentOutOfRangeException(nameof(channel))
    };

    /// <returns>The new attempt's ID, or <see langword="null"/> when no draft is due or the attempts have run out.</returns>
    public Guid? StartDraftAttempt(DateTime utcNow, TimeSpan timeout)
    {
        if (Status != SocialPostStatus.Drafting || NextAttemptAtUtc > utcNow)
        {
            return null;
        }

        if (DraftAttempts >= MaxDraftAttempts)
        {
            StopDrafting(SocialPostStatus.DraftFailed, utcNow);
            DraftError ??= "The draft took too long.";
            return null;
        }

        DraftAttempts++;
        CurrentAttemptId = Ulid.NewUlid().ToGuid();
        NextAttemptAtUtc = utcNow + timeout;

        return CurrentAttemptId;
    }

    /// <returns><see langword="false"/> when the attempt is out of date, for example because someone wrote the text by hand.</returns>
    public bool CompleteDraftAttempt(Guid attemptId, string content, DateTime utcNow)
    {
        if (Status != SocialPostStatus.Drafting || CurrentAttemptId != attemptId)
        {
            return false;
        }

        StopDrafting(SocialPostStatus.Drafted, utcNow);
        DraftError = null;
        SetContent(content);

        return true;
    }

    /// <param name="retryDelay">How long to wait before trying again, or <see langword="null"/> when that is pointless.</param>
    public bool FailDraftAttempt(Guid attemptId, string error, TimeSpan? retryDelay, DateTime utcNow)
    {
        if (Status != SocialPostStatus.Drafting || CurrentAttemptId != attemptId)
        {
            return false;
        }

        DraftError = error;

        if (retryDelay is null || DraftAttempts >= MaxDraftAttempts)
        {
            StopDrafting(SocialPostStatus.DraftFailed, utcNow);
        }
        else
        {
            CurrentAttemptId = null;
            NextAttemptAtUtc = utcNow + retryDelay;
        }

        return true;
    }

    /// <summary>Replaces the text, which removes any approval. Works in every state, so posts can be written by hand.</summary>
    public Result Edit(string content, int expectedVersion, DateTime utcNow)
    {
        if (Version != expectedVersion)
        {
            return Result.Failure(SocialPostErrors.VersionChanged);
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return Result.Failure(SocialPostErrors.EmptyContent);
        }

        int maxLength = MaxLengthFor(Channel);
        if (content.Trim().Length > maxLength)
        {
            return Result.Failure(SocialPostErrors.TooLong(Channel, maxLength));
        }

        StopDrafting(SocialPostStatus.Drafted, utcNow);
        ClearApproval();
        DraftError = null;
        SetContent(content);

        return Result.Success();
    }

    public Result Regenerate(int expectedVersion, DateTime utcNow)
    {
        if (Status == SocialPostStatus.Drafting)
        {
            return Result.Failure(SocialPostErrors.AlreadyDrafting);
        }

        if (Version != expectedVersion)
        {
            return Result.Failure(SocialPostErrors.VersionChanged);
        }

        ClearApproval();
        Status = SocialPostStatus.Drafting;
        DraftAttempts = 0;
        DraftError = null;
        NextAttemptAtUtc = utcNow;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    public Result Approve(int expectedVersion, Guid userId, string userName, DateTime utcNow)
    {
        if (Status != SocialPostStatus.Drafted)
        {
            return Result.Failure(SocialPostErrors.NotDrafted);
        }

        if (Version != expectedVersion)
        {
            return Result.Failure(SocialPostErrors.VersionChanged);
        }

        int maxLength = MaxLengthFor(Channel);
        if (Content.Length > maxLength)
        {
            return Result.Failure(SocialPostErrors.TooLong(Channel, maxLength));
        }

        Status = SocialPostStatus.Approved;
        ApprovedByUserId = userId;
        ApprovedByName = userName;
        ApprovedAtUtc = utcNow;
        ApprovedVersion = Version;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    public Result Reject(DateTime utcNow)
    {
        if (Status == SocialPostStatus.Rejected)
        {
            return Result.Failure(SocialPostErrors.AlreadyRejected);
        }

        StopDrafting(SocialPostStatus.Rejected, utcNow);
        ClearApproval();

        return Result.Success();
    }

    internal static SocialPost Create(Guid requestId, SocialChannel channel, DateTime utcNow) => new()
    {
        Id = Ulid.NewUlid().ToGuid(),
        RequestId = requestId,
        Channel = channel,
        Status = SocialPostStatus.Drafting,
        Content = string.Empty,
        NextAttemptAtUtc = utcNow,
        UpdatedAtUtc = utcNow
    };

    private void SetContent(string content)
    {
        Content = content.Trim();
        Version++;
    }

    private void StopDrafting(SocialPostStatus status, DateTime utcNow)
    {
        Status = status;
        CurrentAttemptId = null;
        NextAttemptAtUtc = null;
        UpdatedAtUtc = utcNow;
    }

    private void ClearApproval()
    {
        ApprovedByUserId = null;
        ApprovedByName = null;
        ApprovedAtUtc = null;
        ApprovedVersion = null;
    }
}

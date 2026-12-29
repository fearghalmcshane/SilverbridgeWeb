namespace SilverbridgeWeb.Modules.Coaching.Application.Library;

/// <param name="AwaitingReview">How many items need the Coaching Officer. Always 0 for other coaches.</param>
public sealed record LibraryPage<T>(IReadOnlyCollection<T> Items, int TotalCount, int Page, int PageSize, int AwaitingReview);

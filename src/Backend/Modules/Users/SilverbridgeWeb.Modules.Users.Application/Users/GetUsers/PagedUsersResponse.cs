namespace SilverbridgeWeb.Modules.Users.Application.Users.GetUsers;

public sealed record PagedUsersResponse(
    IReadOnlyCollection<UserSummaryResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record UserSummaryResponse
{
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = [];
}

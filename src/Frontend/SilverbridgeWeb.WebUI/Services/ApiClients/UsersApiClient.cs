using System.Net.Http.Json;

namespace SilverbridgeWeb.WebUI.Services.ApiClients;

internal sealed class UsersApiClient(HttpClient httpClient) : IApiClient
{
    public string BaseEndpoint => "/users";

    public async Task<UserProfileResponse?> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<UserProfileResponse>($"{BaseEndpoint}/profile", cancellationToken);
    }

    public async Task<UserRolesResponse?> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<UserRolesResponse>($"{BaseEndpoint}/roles", cancellationToken);
    }

    public async Task<UserPermissionsResponse?> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<UserPermissionsResponse>($"{BaseEndpoint}/permissions", cancellationToken);
    }

    public async Task<PagedUsersResponse?> GetUsersAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        string searchQuery = string.IsNullOrWhiteSpace(search) ? string.Empty : $"&search={Uri.EscapeDataString(search.Trim())}";

        return await httpClient.GetFromJsonAsync<PagedUsersResponse>(
            $"{BaseEndpoint}?page={page}&pageSize={pageSize}{searchQuery}",
            cancellationToken);
    }

    public async Task AssignRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            $"{BaseEndpoint}/{userId}/roles",
            new AssignRoleRequest(roleName),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task RemoveRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.DeleteAsync(
            $"{BaseEndpoint}/{userId}/roles/{Uri.EscapeDataString(roleName)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

internal sealed record UserProfileResponse
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
}

internal sealed record UserRolesResponse
{
    public required Guid UserId { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
}

internal sealed record PagedUsersResponse
{
    public required IReadOnlyList<UserSummaryResponse> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}

internal sealed record UserSummaryResponse
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }

    public string DisplayName => $"{FirstName} {LastName}".Trim() is { Length: > 0 } name ? name : Email;
}

internal sealed record UserPermissionsResponse
{
    public required HashSet<string> Permissions { get; init; }
}

internal sealed record AssignRoleRequest(string RoleName);

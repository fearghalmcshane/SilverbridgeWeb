using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Users.Application.Users.GetUsers;

public sealed record GetUsersQuery(string? Search, int Page, int PageSize) : IQuery<PagedUsersResponse>;

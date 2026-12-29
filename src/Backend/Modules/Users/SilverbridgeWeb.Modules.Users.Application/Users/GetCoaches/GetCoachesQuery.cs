using SilverbridgeWeb.Common.Application.Messaging;

namespace SilverbridgeWeb.Modules.Users.Application.Users.GetCoaches;

/// <summary>The current coaches, or with a search, anyone who could be made one.</summary>
public sealed record GetCoachesQuery(string? Search) : IQuery<IReadOnlyCollection<CoachResponse>>;

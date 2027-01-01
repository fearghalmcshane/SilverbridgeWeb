using Dapper;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Application.Library;

/// <summary>The filters that drills, sessions and resources share.</summary>
public sealed record LibraryFilter(
    LibraryView View,
    string? Search,
    int? Age,
    PlayerGroup? Group,
    GaelicCode? Code,
    int Page,
    int PageSize)
{
    /// <summary>Also decides who sees what: drafts are only ever listed for their author.</summary>
    internal const string Where =
        """
        ((@View = 'Library' AND status = 'Published')
          OR (@View = 'Mine' AND author_id = @UserId AND status <> 'Archived')
          OR (@View = 'Review' AND @CanManage AND status = 'Submitted')
          OR (@View = 'Archived' AND @CanManage AND status = 'Archived'))
        AND (@Search::text IS NULL OR title ILIKE @Search OR summary ILIKE @Search)
        AND (@Age::int IS NULL OR @Age::int BETWEEN min_age AND max_age)
        AND (@Group::text IS NULL OR player_group IN ('Everyone', @Group::text))
        AND (@Code::text IS NULL OR code IN ('Any', @Code::text))
        """;

    internal DynamicParameters ToParameters(CoachingActor actor)
    {
        var parameters = new DynamicParameters();
        parameters.Add("View", View.ToString());
        parameters.Add("UserId", actor.UserId);
        parameters.Add("CanManage", actor.CanManage);
        parameters.Add("Search", string.IsNullOrWhiteSpace(Search) ? null : $"%{EscapeLikePattern(Search.Trim())}%");
        parameters.Add("Age", Age);
        parameters.Add("Group", Group is null or PlayerGroup.Everyone ? null : Group.ToString());
        parameters.Add("Code", Code is null or GaelicCode.Any ? null : Code.ToString());
        parameters.Add("PageSize", PageSize);
        parameters.Add("Offset", (Page - 1) * PageSize);

        return parameters;
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}

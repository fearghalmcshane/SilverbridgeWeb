using SilverbridgeWeb.Modules.Coaching.Application.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Presentation.Library;

/// <summary>The query string that every list shares.</summary>
internal sealed record LibraryFilterRequest(
    LibraryView? View,
    string? Search,
    int? Age,
    PlayerGroup? Group,
    GaelicCode? Code,
    int? Page,
    int? PageSize)
{
    public LibraryFilter ToFilter() => new(View ?? LibraryView.Library, Search, Age, Group, Code, Page ?? 1, PageSize ?? 24);
}

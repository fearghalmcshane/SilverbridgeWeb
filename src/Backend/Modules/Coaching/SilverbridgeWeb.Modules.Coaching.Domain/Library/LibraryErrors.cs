using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Library;

public static class LibraryErrors
{
    public static readonly Error NotAllowed =
        Error.Problem("Coaching.NotAllowed", "You can't do that with this item as it stands. Refresh the page to see its current status.");

    public static readonly Error VersionChanged =
        Error.Conflict("Coaching.VersionChanged", "Someone else changed this since you opened it. Refresh the page to see the latest version.");

    public static readonly Error NoteRequired =
        Error.Problem("Coaching.NoteRequired", "Say what needs to change before sending it back.");
}

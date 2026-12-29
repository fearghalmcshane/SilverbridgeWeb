namespace SilverbridgeWeb.Modules.Coaching.Domain.Library;

public enum PublicationStatus
{
    /// <summary>Only the author can see it.</summary>
    Draft = 0,

    /// <summary>Waiting for the Coaching Officer.</summary>
    Submitted = 1,

    /// <summary>Every coach can see it.</summary>
    Published = 2,

    /// <summary>Taken out of the library, but kept.</summary>
    Archived = 3
}

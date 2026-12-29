using SilverbridgeWeb.Common.Domain;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Resources;

public static class ResourceErrors
{
    public static readonly Error FileRequired =
        Error.Problem("Resources.FileRequired", "Choose a file to upload.");

    public static readonly Error InvalidLink =
        Error.Problem("Resources.InvalidLink", "Enter a full web address, starting with https://");

    public static readonly Error EmptyGuide =
        Error.Problem("Resources.EmptyGuide", "Write something in the guide.");

    public static readonly Error UnsupportedFile =
        Error.Problem("Resources.UnsupportedFile", "Upload a PDF, Word, Excel, PowerPoint, JPG, PNG or WebP file.");

    public static readonly Error FileTooLarge =
        Error.Problem("Resources.FileTooLarge", "The file is larger than 20 MB.");

    public static readonly Error StorageUnavailable =
        Error.Problem("Resources.StorageUnavailable", "File uploads aren't set up on this site yet. You can still add guides and links.");

    public static Error NotFound(Guid resourceId) =>
        Error.NotFound("Resources.NotFound", $"The resource with the identifier {resourceId} was not found");
}

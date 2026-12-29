using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Resources;

public sealed class Resource : Entity
{
    private Resource()
    {
    }

    public Guid Id { get; private set; }

    public ResourceKind Kind { get; private set; }

    public string Title { get; private set; }

    public string Summary { get; private set; }

    public ResourceCategory Category { get; private set; }

    public Audience Audience { get; private set; }

    public string? Link { get; private set; }

    public string? Body { get; private set; }

    public string? BlobName { get; private set; }

    public string? FileName { get; private set; }

    public string? FileContentType { get; private set; }

    public long? FileSizeInBytes { get; private set; }

    public Publication Publication { get; private set; }

    public static Result<Resource> Create(
        ResourceKind kind,
        ResourceContent content,
        StoredFile? file,
        CoachingActor author,
        DateTime utcNow)
    {
        if (kind == ResourceKind.File == file is null)
        {
            return Result.Failure<Resource>(ResourceErrors.FileRequired);
        }

        var resource = new Resource
        {
            Id = Ulid.NewUlid().ToGuid(),
            Kind = kind,
            BlobName = file?.BlobName,
            FileName = file?.FileName,
            FileContentType = file?.ContentType,
            FileSizeInBytes = file?.SizeInBytes,
            Publication = Publication.Start(author, utcNow)
        };

        Result result = resource.SetContent(content);

        return result.IsSuccess ? resource : Result.Failure<Resource>(result.Error);
    }

    public Result Edit(ResourceContent content, int expectedVersion, CoachingActor actor, DateTime utcNow)
    {
        Result result = Publication.RecordEdit(expectedVersion, actor, utcNow);

        return result.IsSuccess ? SetContent(content) : result;
    }

    public Result ChangeStatus(PublicationAction action, string? note, int expectedVersion, CoachingActor actor, DateTime utcNow) =>
        Publication.Apply(action, note, expectedVersion, actor, utcNow);

    private Result SetContent(ResourceContent content)
    {
        if (Kind == ResourceKind.Link && !IsWebAddress(content.Link))
        {
            return Result.Failure(ResourceErrors.InvalidLink);
        }

        if (Kind == ResourceKind.Guide && string.IsNullOrWhiteSpace(content.Body))
        {
            return Result.Failure(ResourceErrors.EmptyGuide);
        }

        Title = content.Title.Trim();
        Summary = content.Summary.Trim();
        Category = content.Category;
        Audience = content.Audience;
        Link = Kind == ResourceKind.Link ? content.Link!.Trim() : null;
        Body = Kind == ResourceKind.Guide ? content.Body!.Trim() : null;

        return Result.Success();
    }

    private static bool IsWebAddress(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out Uri? uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}

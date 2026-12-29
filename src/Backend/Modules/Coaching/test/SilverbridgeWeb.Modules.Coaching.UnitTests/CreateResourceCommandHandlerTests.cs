using SilverbridgeWeb.Common.Application.Clock;
using SilverbridgeWeb.Common.Domain;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Data;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Application.Resources.CreateResource;
using SilverbridgeWeb.Modules.Coaching.Domain.Library;
using SilverbridgeWeb.Modules.Coaching.Domain.Resources;

namespace SilverbridgeWeb.Modules.Coaching.UnitTests;

public sealed class CreateResourceCommandHandlerTests
{
    private readonly FakeStorage _storage = new();
    private readonly FakeDatabase _database = new();

    [Fact]
    public async Task File_IsStoredWithTheTypeItsBytesShow()
    {
        Result<Guid> result = await SendAsync(ResourceKind.File, "%PDF-1.7 plan", "Plan.PDF");

        Assert.True(result.IsSuccess);
        Resource resource = Assert.Single(_database.Resources);
        Assert.Equal("Plan.PDF", resource.FileName);
        Assert.Equal("application/pdf", resource.FileContentType);
        Assert.Equal(resource.BlobName, Assert.Single(_storage.Blobs));
    }

    [Theory]
    [InlineData("<script>", "plan.pdf")]
    [InlineData("<script>", "plan.html")]
    [InlineData("", "plan.pdf")]
    public async Task File_IsRefusedWhenItIsNotWhatItClaims(string content, string fileName)
    {
        Result<Guid> result = await SendAsync(ResourceKind.File, content, fileName);

        Assert.Equal(ResourceErrors.UnsupportedFile, result.Error);
        Assert.Empty(_storage.Blobs);
    }

    [Fact]
    public async Task File_IsRemovedAgainWhenSavingFails()
    {
        _database.Fails = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => SendAsync(ResourceKind.File, "%PDF-1.7", "plan.pdf"));

        Assert.Empty(_storage.Blobs);
    }

    [Fact]
    public async Task WithoutStorage_FilesAreRefusedButGuidesStillWork()
    {
        _storage.IsAvailable = false;

        Assert.Equal(ResourceErrors.StorageUnavailable, (await SendAsync(ResourceKind.File, "%PDF-1.7", "plan.pdf")).Error);
        Assert.True((await SendAsync(ResourceKind.Guide)).IsSuccess);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("learning.gaa.ie")]
    [InlineData(null)]
    public async Task Link_MustBeAWebAddress(string? link)
    {
        Assert.Equal(ResourceErrors.InvalidLink, (await SendAsync(ResourceKind.Link, link: link)).Error);
    }

    private async Task<Result<Guid>> SendAsync(ResourceKind kind, string? file = null, string fileName = "", string? link = null)
    {
        var handler = new CreateResourceCommandHandler(_database, _storage, new FixedClock(), _database);
        using var content = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(file ?? string.Empty));

        return await handler.Handle(
            new CreateResourceCommand(
                kind,
                new ResourceContent(
                    "Title", "Summary", ResourceCategory.Nutrition, new Audience(GaelicCode.Any, PlayerGroup.Everyone, 4, 21), link, "Eat well"),
                file is null ? null : new ResourceUpload(content, fileName, content.Length),
                new CoachingActor(Guid.NewGuid(), "Pat", CanManage: false)),
            TestContext.Current.CancellationToken);
    }

    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class FakeStorage : ICoachingFileStorage
    {
        public List<string> Blobs { get; } = [];

        public bool IsAvailable { get; set; } = true;

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken) => Task.FromResult(IsAvailable);

        public Task<string> UploadAsync(Stream content, string extension, string contentType, CancellationToken cancellationToken)
        {
            Assert.Equal(0, content.Position);
            string name = $"{Guid.NewGuid():N}{extension}";
            Blobs.Add(name);
            return Task.FromResult(name);
        }

        public Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken) => Task.FromResult<Stream?>(null);

        public Task DeleteAsync(string blobName, CancellationToken cancellationToken)
        {
            Blobs.Remove(blobName);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDatabase : IResourceRepository, IUnitOfWork
    {
        public List<Resource> Resources { get; } = [];

        public bool Fails { get; set; }

        public Task<Resource?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resources.Find(r => r.Id == id));

        public void Insert(Resource resource) => Resources.Add(resource);

        public void Delete(Resource resource) => Resources.Remove(resource);

        public Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken = default) =>
            Fails ? throw new InvalidOperationException("The database is down.") : Task.FromResult(true);
    }
}

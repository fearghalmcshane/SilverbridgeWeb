using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SilverbridgeWeb.Modules.Coaching.Application.Abstractions.Storage;
using SilverbridgeWeb.Modules.Coaching.Infrastructure;

namespace SilverbridgeWeb.Modules.Coaching.IntegrationTests;

public sealed class CoachingFilePrivacyTests
{
    private readonly FakeContainer _container = new();

    [Fact]
    public async Task Files_AreOffUntilAPublicContainerHasBeenMadePrivate()
    {
        _container.Access = PublicAccessType.Blob;
        _container.RefusesChanges = true;
        await using ServiceProvider services = CreateServices(_container);
        ICoachingFileStorage storage = services.GetRequiredService<ICoachingFileStorage>();

        Assert.False(await storage.IsAvailableAsync(TestContext.Current.CancellationToken));

        _container.RefusesChanges = false;

        Assert.True(await storage.IsAvailableAsync(TestContext.Current.CancellationToken));
        Assert.Equal(PublicAccessType.None, _container.Access);
    }

    [Fact]
    public async Task Files_AreOffWithoutAContainer()
    {
        await using ServiceProvider services = CreateServices(container: null);

        Assert.False(await services.GetRequiredService<ICoachingFileStorage>().IsAvailableAsync(TestContext.Current.CancellationToken));
    }

    private static ServiceProvider CreateServices(BlobContainerClient? container)
    {
        ServiceCollection services = new();
        services.AddLogging();

        if (container is not null)
        {
            services.AddKeyedSingleton(CoachingModule.FilesConnectionName, container);
        }

        services.AddCoachingModule(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:silverbridgeDb", "Host=unused")])
            .Build());

        return services.BuildServiceProvider();
    }

    private sealed class FakeContainer : BlobContainerClient
    {
        public PublicAccessType Access { get; set; }

        public bool RefusesChanges { get; set; }

        public override string Name => "coaching-files";

        public override Task<Response<BlobContainerInfo>> CreateIfNotExistsAsync(
            PublicAccessType publicAccessType = PublicAccessType.None,
            IDictionary<string, string>? metadata = null,
            BlobContainerEncryptionScopeOptions? encryptionScopeOptions = null,
            CancellationToken cancellationToken = default) => Task.FromResult<Response<BlobContainerInfo>>(null!);

        public override Task<Response<BlobContainerProperties>> GetPropertiesAsync(
            BlobRequestConditions? conditions = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Response.FromValue(
                BlobsModelFactory.BlobContainerProperties(DateTimeOffset.UnixEpoch, new ETag("1"), publicAccess: Access), null!));

        public override Task<Response<BlobContainerInfo>> SetAccessPolicyAsync(
            PublicAccessType accessType = PublicAccessType.None,
            IEnumerable<BlobSignedIdentifier>? permissions = null,
            BlobRequestConditions? conditions = null,
            CancellationToken cancellationToken = default)
        {
            if (RefusesChanges)
            {
                throw new RequestFailedException(403, "Refused");
            }

            Access = accessType;
            return Task.FromResult<Response<BlobContainerInfo>>(null!);
        }
    }
}

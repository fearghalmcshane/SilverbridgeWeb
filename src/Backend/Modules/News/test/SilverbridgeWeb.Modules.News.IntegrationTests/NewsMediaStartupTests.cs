using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SilverbridgeWeb.Modules.News.Infrastructure;

namespace SilverbridgeWeb.Modules.News.IntegrationTests;

public sealed class NewsMediaStartupTests
{
    private readonly TaskCompletionSource<Response<BlobContainerInfo>> _storage = new();

    [Fact]
    public async Task UnreachableStorage_NeitherDelaysNorStopsTheApi()
    {
        await using ServiceProvider services = CreateServices();
        BackgroundService initializer = services.GetServices<IHostedService>().OfType<BackgroundService>().Single();

        // Returns while storage still hasn't answered.
        await initializer.StartAsync(TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.False(initializer.ExecuteTask!.IsCompleted);

        // What the Azure client throws after its last try. An exception that got out would stop the API.
        _storage.SetException(new AggregateException("Retry failed after 6 tries."));
        await initializer.ExecuteTask.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    private ServiceProvider CreateServices()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<BlobContainerClient>(new UnreachableContainer(_storage.Task));
        services.AddNewsModule(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:silverbridgeDb", "Host=unused")])
            .Build());

        return services.BuildServiceProvider();
    }

    private sealed class UnreachableContainer(Task<Response<BlobContainerInfo>> answer) : BlobContainerClient
    {
        public override string Name => "news-media";

        public override Task<Response<BlobContainerInfo>> CreateIfNotExistsAsync(
            PublicAccessType publicAccessType = PublicAccessType.None,
            IDictionary<string, string>? metadata = null,
            BlobContainerEncryptionScopeOptions? encryptionScopeOptions = null,
            CancellationToken cancellationToken = default) => answer;
    }
}

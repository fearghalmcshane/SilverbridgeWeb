using Aspire.Hosting.Azure;
using Aspire.Hosting.Dotnet;
using Azure.Provisioning.Storage;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<AzurePostgresFlexibleServerResource> postgres = builder.AddAzurePostgresFlexibleServer("postgres")
    .RunAsContainer(options =>
    {
        options.WithDataVolume();
        options.WithPgAdmin(pgadmin =>
        {
            pgadmin.WithHostPort(5050);
        });
    });

IResourceBuilder<AzurePostgresFlexibleServerDatabaseResource> silverbridgeDb = postgres.AddDatabase("silverbridgeDb");

if (builder.ExecutionContext.IsPublishMode)
{
    IResourceBuilder<ParameterResource> postgresUser = builder.AddParameter("PostgresUser", value: "postgres");
    IResourceBuilder<ParameterResource> postgresPassword = builder.AddParameter("PostgresPassword", secret: true);
    postgres.WithPasswordAuthentication(postgresUser, postgresPassword);
}

IResourceBuilder<AzureStorageResource> storage = builder.AddAzureStorage("storage");

if (!builder.ExecutionContext.IsPublishMode)
{
    storage.RunAsEmulator(emulator =>
    {
        emulator.WithDataVolume();
        emulator.WithBlobPort(10000);
    });
}

IResourceBuilder<AzureBlobStorageContainerResource> newsMedia = storage.AddBlobContainer("newsMedia", "news-media");

// News media is embedded in pages by URL, so browsers fetch it anonymously. Granting this in Bicep keeps the
// app identity (Storage Blob Data Contributor) free of container-ACL rights, which it cannot be granted anyway.
storage.ConfigureInfrastructure(infrastructure =>
{
    StorageAccount account = infrastructure.GetProvisionableResources().OfType<StorageAccount>().Single();
    account.AllowBlobPublicAccess = true;

    // Blob (not Container) level: anonymous read of individual blobs, no container listing.
    BlobContainer mediaContainer = infrastructure.GetProvisionableResources().OfType<BlobContainer>().Single();
    mediaContainer.PublicAccess = StoragePublicAccessType.Blob;
});

IResourceBuilder<RedisResource> redis = builder.AddRedis("redis")
    .WithDataVolume();

IResourceBuilder<ParameterResource> clerkAuthority = builder.AddParameter("clerk-authority");
IResourceBuilder<ParameterResource> clerkApiKey = builder.AddParameter("clerk-api-key", secret: true);
IResourceBuilder<ParameterResource> clerkWebhookSigningSecret = builder.AddParameter("clerk-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> teamTallyWebhookSigningSecret = builder.AddParameter("team-tally-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> clerkClientId = builder.AddParameter("clerk-client-id");
IResourceBuilder<ParameterResource> clerkClientSecret = builder.AddParameter("clerk-client-secret", secret: true);

IResourceBuilder<ParameterResource> webUiCustomDomain = builder.AddParameter(
    "webui-custom-domain",
    value: "silverbridgeharps.club");
IResourceBuilder<ParameterResource> webUiCustomDomainCertificate = builder.AddParameter(
    "webui-custom-domain-certificate",
    value: "silverbridgeharps.club-silverbr-260913213917");

IResourceBuilder<ParameterResource> foireannPrimaryKey = builder.AddParameter("foireann-primary-api-key", secret: true);
IResourceBuilder<ParameterResource> foireannSecondaryKey = builder.AddParameter("foireann-secondary-api-key", secret: true);

IResourceBuilder<ParameterResource> stripeSecretKey = builder.AddParameter("stripe-secret-key", secret: true);
IResourceBuilder<ParameterResource> stripeWebhookSigningSecret = builder.AddParameter("stripe-webhook-signing-secret", secret: true);

IResourceBuilder<DotnetProjectResource> migrator = builder.AddDotnetProject("silverbridgeweb-migrator", "../../Backend/SilverbridgeWeb.Migrator")
    .WithReference(silverbridgeDb)
    .WaitFor(silverbridgeDb)
    .WithEnvironment("Clerk__BackfillOnStartup", (!builder.ExecutionContext.IsPublishMode).ToString())
    .WithEnvironment("Clerk__Authority", clerkAuthority)
    .WithEnvironment("Clerk__ApiKey", clerkApiKey);

IResourceBuilder<DotnetProjectResource> api = builder.AddDotnetProject("silverbridgeweb-api", "../../Backend/API/SilverbridgeWeb.Api")
    .WithReference(silverbridgeDb)
    .WithReference(newsMedia)
    .WithReference(redis)
    .WaitFor(redis)
    .WaitForCompletion(migrator)
    .WithEnvironment("Clerk__Authority", clerkAuthority)
    .WithEnvironment("Clerk__WebhookSigningSecret", clerkWebhookSigningSecret)
    .WithEnvironment("TeamTally__WebhookSigningSecret", teamTallyWebhookSigningSecret)
    .WithEnvironment("Foireann__PrimaryApiKey", foireannPrimaryKey)
    .WithEnvironment("Foireann__SecondaryApiKey", foireannSecondaryKey)
    .WithEnvironment("Payments__Stripe__SecretKey", stripeSecretKey)
    .WithEnvironment("Payments__Stripe__WebhookSigningSecret", stripeWebhookSigningSecret)
    .WithHttpHealthCheck("/health");

IResourceBuilder<DotnetProjectResource> webUi = builder.AddDotnetProject("silverbridgeweb-webui", "../../Frontend/SilverbridgeWeb.WebUI")
    .WithExternalHttpEndpoints()
    .WithUrlForEndpoint("https", url => url.DisplayText = "Website (HTTPS)")
    .WithUrlForEndpoint("http", url => url.DisplayText = "Website (HTTP)")
    .WithHttpHealthCheck("/health")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("Clerk__Authority", clerkAuthority)
    .WithEnvironment("Clerk__ClientId", clerkClientId)
    .WithEnvironment("Clerk__ClientSecret", clerkClientSecret)
    .PublishAsAzureContainerApp((_, app) =>
    {
        app.ConfigureCustomDomain(webUiCustomDomain, webUiCustomDomainCertificate);
    });

// Stripe sends payers back to the website, so the API needs its public address: the custom domain once deployed.
if (builder.ExecutionContext.IsPublishMode)
{
    api.WithEnvironment("Payments__PublicBaseUrl", ReferenceExpression.Create($"https://{webUiCustomDomain}"));
}
else
{
    api.WithEnvironment("Payments__PublicBaseUrl", webUi.GetEndpoint("https"));
}

string acaEnvironmentName = Environment.GetEnvironmentVariable("ACA_ENVIRONMENT_NAME") ?? "silverbridgeweb-env";

builder.AddAzureContainerAppEnvironment(acaEnvironmentName);

await builder.Build().RunAsync().ConfigureAwait(false);

using Aspire.Hosting.Azure;
using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Aspire.Hosting.Dotnet;
using Azure.Provisioning.Storage;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// Where `aspire publish`/`aspire deploy` targets. "aca" (the default) provisions Azure Container Apps, Azure PostgreSQL
// and Azure Storage. "compose" writes a Docker Compose file for Dokploy on a VPS: PostgreSQL runs as a container in the
// stack, blob storage is supplied as a connection string, and Traefik (managed by Dokploy) terminates TLS in front of the WebUI.
// Run mode (local development) is the same for both.
bool publishToCompose = builder.ExecutionContext.IsPublishMode
    && string.Equals(builder.Configuration["DeployTarget"], "compose", StringComparison.OrdinalIgnoreCase);

IResourceBuilder<IResourceWithConnectionString> silverbridgeDb;
IResourceBuilder<IResourceWithConnectionString> newsMedia;

if (publishToCompose)
{
    builder.AddDockerComposeEnvironment("silverbridgeweb")
        .ConfigureComposeFile(file =>
        {
            // The dashboard is reached through a Dokploy domain (it asks for the login token from its logs), never a
            // host port, which would bypass the host firewall.
            file.Services["silverbridgeweb-dashboard"].Ports.Clear();

            // The migrator runs once, so it must wait until PostgreSQL accepts connections, not just until its container
            // starts: on the first deploy initdb takes several seconds.
            file.Services["postgres"].Healthcheck = new Healthcheck
            {
                Test = ["CMD-SHELL", "pg_isready -U postgres"],
                Interval = "5s",
                Timeout = "5s",
                Retries = 12,
                StartPeriod = "10s",
            };
            file.Services["silverbridgeweb-migrator"].DependsOn["postgres"] = new ServiceDependency { Condition = "service_healthy" };

            // Come back after a VPS reboot or crash. The migrator keeps its explicit "no".
            foreach (Service service in file.Services.Values)
            {
                service.Restart ??= "unless-stopped";
            }
        });

    // PostgreSQL runs in the stack with a fixed volume name, so the data survives redeploys (the default name hashes
    // the AppHost path). Only the stack's own network reaches it: no host port.
    IResourceBuilder<ParameterResource> postgresPassword = builder.AddParameter("PostgresPassword", secret: true);
    silverbridgeDb = builder.AddPostgres("postgres", password: postgresPassword)
        .WithDataVolume("postgres-data")
        .PublishAsDockerComposeService((_, service) => service.Ports.Clear())
        .AddDatabase("silverbridgeDb");

    // News media stays in an Azure storage account. The connection string must name its container, e.g.
    // "...;EndpointSuffix=core.windows.net;ContainerName=news-media".
    newsMedia = builder.AddConnectionString("newsMedia");
}
else
{
    IResourceBuilder<AzurePostgresFlexibleServerResource> postgres = builder.AddAzurePostgresFlexibleServer("postgres")
        .RunAsContainer(options =>
        {
            options.WithDataVolume();
            options.WithPgAdmin(pgadmin =>
            {
                pgadmin.WithHostPort(5050);
            });
        });

    silverbridgeDb = postgres.AddDatabase("silverbridgeDb");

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

    newsMedia = storage.AddBlobContainer("newsMedia", "news-media");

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
}

// A fixed volume name when publishing keeps the same volume across deploys (the default name hashes the AppHost path).
IResourceBuilder<RedisResource> redis = builder.AddRedis("redis")
    .WithDataVolume(publishToCompose ? "redis-data" : null);

IResourceBuilder<ParameterResource> clerkAuthority = builder.AddParameter("clerk-authority");
IResourceBuilder<ParameterResource> clerkApiKey = builder.AddParameter("clerk-api-key", secret: true);
IResourceBuilder<ParameterResource> clerkWebhookSigningSecret = builder.AddParameter("clerk-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> teamTallyWebhookSigningSecret = builder.AddParameter("team-tally-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> clerkClientId = builder.AddParameter("clerk-client-id");
IResourceBuilder<ParameterResource> clerkClientSecret = builder.AddParameter("clerk-client-secret", secret: true);

IResourceBuilder<ParameterResource> webUiCustomDomain = builder.AddParameter(
    "webui-custom-domain",
    value: "silverbridgeharps.club");

IResourceBuilder<ParameterResource> foireannPrimaryKey = builder.AddParameter("foireann-primary-api-key", secret: true);
IResourceBuilder<ParameterResource> foireannSecondaryKey = builder.AddParameter("foireann-secondary-api-key", secret: true);

IResourceBuilder<ParameterResource> stripeSecretKey = builder.AddParameter("stripe-secret-key", secret: true);
IResourceBuilder<ParameterResource> stripeWebhookSigningSecret = builder.AddParameter("stripe-webhook-signing-secret", secret: true);

IResourceBuilder<DotnetProjectResource> migrator = builder.AddDotnetProject("silverbridgeweb-migrator", "../../Backend/SilverbridgeWeb.Migrator")
    .WithReference(silverbridgeDb)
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
    // Data protection keys live in Redis so sign-in cookies survive redeploys and restarts.
    .WithReference(redis)
    .WaitFor(redis)
    .WithEnvironment("Clerk__Authority", clerkAuthority)
    .WithEnvironment("Clerk__ClientId", clerkClientId)
    .WithEnvironment("Clerk__ClientSecret", clerkClientSecret);

if (publishToCompose)
{
    // "true" on the dev site: shows the test-site banner and asks search engines not to index it.
    IResourceBuilder<ParameterResource> testSite = builder.AddParameter("test-site", value: "false");
    // "true" on the dev site to import existing Clerk users into the empty database on each deploy.
    IResourceBuilder<ParameterResource> clerkBackfill = builder.AddParameter("clerk-backfill-on-startup", value: "false");

    migrator
        .WaitFor(silverbridgeDb)
        .WithEnvironment("Clerk__BackfillOnStartup", clerkBackfill)
        // Run once per deploy. Restarting it would re-run migrations in a loop (as happened on Container Apps).
        .PublishAsDockerComposeService((_, service) => service.Restart = "no");

    // Traefik (Dokploy) terminates TLS and forwards X-Forwarded-Proto/For. Without this the apps think requests are
    // plain HTTP and build http:// redirect URIs for Clerk and Stripe.
    api.WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true");

    webUi
        .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")
        .WithEnvironment("Site__IsTestSite", testSite)
        // Dokploy routes the domain to the container through Traefik on its own network, so nothing is published
        // on the host. Publishing a port would also bypass the host firewall.
        .PublishAsDockerComposeService((_, service) => service.Ports.Clear());
}
else
{
    migrator
        .WaitFor(silverbridgeDb)
        .WithEnvironment("Clerk__BackfillOnStartup", (!builder.ExecutionContext.IsPublishMode).ToString());

    IResourceBuilder<ParameterResource> webUiCustomDomainCertificate = builder.AddParameter(
        "webui-custom-domain-certificate",
        value: "silverbridgeharps.club-silverbr-260913213917");

    webUi.PublishAsAzureContainerApp((_, app) =>
    {
        app.ConfigureCustomDomain(webUiCustomDomain, webUiCustomDomainCertificate);
    });

    string acaEnvironmentName = Environment.GetEnvironmentVariable("ACA_ENVIRONMENT_NAME") ?? "silverbridgeweb-env";

    builder.AddAzureContainerAppEnvironment(acaEnvironmentName);
}

// Stripe sends payers back to the website, so the API needs its public address: the custom domain once deployed.
if (builder.ExecutionContext.IsPublishMode)
{
    api.WithEnvironment("Payments__PublicBaseUrl", ReferenceExpression.Create($"https://{webUiCustomDomain}"));
}
else
{
    api.WithEnvironment("Payments__PublicBaseUrl", webUi.GetEndpoint("https"));
}

await builder.Build().RunAsync().ConfigureAwait(false);

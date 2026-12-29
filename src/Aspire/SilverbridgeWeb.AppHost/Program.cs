using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Dotnet;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

// Publishing writes a Docker Compose file for Dokploy on a VPS: PostgreSQL (a Dokploy database service) and blob storage are
// supplied as connection strings, and Traefik (managed by Dokploy) terminates TLS in front of the WebUI. Run mode (local
// development) starts its own PostgreSQL and storage emulator instead.
bool isPublishMode = builder.ExecutionContext.IsPublishMode;

IResourceBuilder<IResourceWithConnectionString> silverbridgeDb;
IResourceBuilder<IResourceWithConnectionString> newsMedia;
IResourceBuilder<IResourceWithConnectionString> coachingFiles;

if (isPublishMode)
{
    const string dokployNetwork = "dokploy-network";

    builder.AddDockerComposeEnvironment("silverbridgeweb")
        .ConfigureComposeFile(file =>
        {
            // The dashboard is reached through a Dokploy domain (it asks for the login token from its logs), never a
            // host port, which would bypass the host firewall.
            file.Services["silverbridgeweb-dashboard"].Ports.Clear();

            // Dokploy's shared network: the migrator and API reach the Dokploy database service on it. Dokploy attaches
            // the WebUI itself when a domain is added to it, together with the Traefik labels.
            file.Networks[dokployNetwork] = new Network { Name = dokployNetwork, External = true };
            file.Services["silverbridgeweb-migrator"].Networks.Add(dokployNetwork);
            file.Services["silverbridgeweb-api"].Networks.Add(dokployNetwork);

            // Come back after a VPS reboot or crash. The migrator keeps its explicit "no".
            foreach (Service service in file.Services.Values)
            {
                service.Restart ??= "unless-stopped";
            }
        });

    // A Dokploy database service, separate from this stack: Dokploy schedules its backups, and redeploying or deleting
    // the stack cannot touch the data.
    silverbridgeDb = builder.AddConnectionString("silverbridgeDb");

    // News media stays in an Azure storage account. The connection string must name its container, e.g.
    // "...;EndpointSuffix=core.windows.net;ContainerName=news-media".
    newsMedia = builder.AddConnectionString("newsMedia");

    // The coaches' files are in a private container of the same account (";ContainerName=coaching-files"). The deploy may
    // pass an empty value, which turns file uploads off for coaches (see docs/deployment.md).
    coachingFiles = builder.AddConnectionString("coachingFiles");
}
else
{
    silverbridgeDb = builder.AddPostgres("postgres")
        .WithDataVolume()
        .WithPgAdmin(pgadmin => pgadmin.WithHostPort(5050))
        .AddDatabase("silverbridgeDb");

    IResourceBuilder<Aspire.Hosting.Azure.AzureStorageResource> storage = builder.AddAzureStorage("storage")
        .RunAsEmulator(emulator =>
        {
            emulator.WithDataVolume();
            emulator.WithBlobPort(10000);
        });

    // NewsMediaContainerInitializer (News module) makes the container's images publicly readable.
    newsMedia = storage.AddBlobContainer("newsMedia", "news-media");

    // Private: only the API reads it (CoachingFilesContainerInitializer keeps it that way).
    coachingFiles = storage.AddBlobContainer("coachingFiles", "coaching-files");
}

// A fixed volume name when publishing keeps the same volume across deploys (the default name hashes the AppHost path).
IResourceBuilder<RedisResource> redis = builder.AddRedis("redis")
    .WithDataVolume(isPublishMode ? "redis-data" : null);

IResourceBuilder<ParameterResource> clerkAuthority = builder.AddParameter("clerk-authority");
IResourceBuilder<ParameterResource> clerkApiKey = builder.AddParameter("clerk-api-key", secret: true);
IResourceBuilder<ParameterResource> clerkWebhookSigningSecret = builder.AddParameter("clerk-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> teamTallyWebhookSigningSecret = builder.AddParameter("team-tally-webhook-signing-secret", secret: true);
IResourceBuilder<ParameterResource> clerkClientId = builder.AddParameter("clerk-client-id");
IResourceBuilder<ParameterResource> clerkClientSecret = builder.AddParameter("clerk-client-secret", secret: true);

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
    .WithReference(coachingFiles)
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

// The AI that drafts social posts. Nothing here can publish to Facebook or Instagram. Without it the Social module still
// runs, and posts are written by hand. Locally it is opt-in (dotnet user-secrets set SocialDrafts ollama|openai):
// - ollama: a local model in a container. The first start downloads about 3 GB.
// - openai: OpenAI, with Parameters:social-ai-api-key and Parameters:social-ai-model in user secrets.
// The Dokploy deploy always passes the key and model, which may be empty (see docs/deployment.md).
string? socialDrafts = isPublishMode ? null : builder.Configuration["SocialDrafts"];

if (string.Equals(socialDrafts, "ollama", StringComparison.OrdinalIgnoreCase))
{
    const string model = "gemma3:4b";

    IResourceBuilder<ContainerResource> ollama = builder.AddContainer("ollama", "ollama/ollama", "0.40.22")
        .WithVolume("silverbridgeweb-ollama", "/root/.ollama")
        .WithHttpEndpoint(targetPort: 11434)
        .WithEntrypoint("/bin/sh")
        .WithArgs("-c", $"ollama serve & until ollama list > /dev/null 2>&1; do sleep 1; done; ollama pull {model}; wait");

    // No WaitFor: the API must work while the model is still downloading. Ollama ignores the key.
    api.WithEnvironment("Social__Drafting__Endpoint", ReferenceExpression.Create($"{ollama.GetEndpoint("http")}/v1"))
        .WithEnvironment("Social__Drafting__ApiKey", "ollama")
        .WithEnvironment("Social__Drafting__Model", model)
        // A small model keeps closer to the facts when it is less inventive, and needs no room to reason.
        .WithEnvironment("Social__Drafting__Temperature", "0.3")
        .WithEnvironment("Social__Drafting__MaxOutputTokens", "1000");
}
else if (isPublishMode || string.Equals(socialDrafts, "openai", StringComparison.OrdinalIgnoreCase))
{
    api.WithEnvironment("Social__Drafting__ApiKey", builder.AddParameter("social-ai-api-key", secret: true))
        .WithEnvironment("Social__Drafting__Model", builder.AddParameter("social-ai-model"));
}

if (isPublishMode)
{
    IResourceBuilder<ParameterResource> webUiCustomDomain = builder.AddParameter(
        "webui-custom-domain",
        value: "silverbridgeharps.club");
    // "true" on the dev site: shows the test-site banner and asks search engines not to index it.
    IResourceBuilder<ParameterResource> testSite = builder.AddParameter("test-site", value: "false");
    // Club address on the contact page. Empty leaves only the social channels there.
    IResourceBuilder<ParameterResource> contactEmail = builder.AddParameter("contact-email", value: "");
    // "true" on the dev site to import existing Clerk users into the empty database on each deploy.
    IResourceBuilder<ParameterResource> clerkBackfill = builder.AddParameter("clerk-backfill-on-startup", value: "false");

    migrator
        .WithEnvironment("Clerk__BackfillOnStartup", clerkBackfill)
        // Run once per deploy. Restarting it would re-run migrations in a loop.
        .PublishAsDockerComposeService((_, service) => service.Restart = "no");

    // Traefik (Dokploy) terminates TLS and forwards X-Forwarded-Proto/For. Without this the apps think requests are
    // plain HTTP and build http:// redirect URIs for Clerk and Stripe.
    api
        .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")
        // Stripe sends payers back to the website, so the API needs its public address.
        .WithEnvironment("Payments__PublicBaseUrl", ReferenceExpression.Create($"https://{webUiCustomDomain}"));

    webUi
        .WithEnvironment("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")
        .WithEnvironment("Site__IsTestSite", testSite)
        .WithEnvironment("Site__ContactEmail", contactEmail)
        // Dokploy routes the domain to the container through Traefik on its own network, so nothing is published
        // on the host. Publishing a port would also bypass the host firewall.
        .PublishAsDockerComposeService((_, service) => service.Ports.Clear());
}
else
{
    migrator
        .WaitFor(silverbridgeDb)
        .WithEnvironment("Clerk__BackfillOnStartup", "true");

    api.WithEnvironment("Payments__PublicBaseUrl", webUi.GetEndpoint("https"));
}

await builder.Build().RunAsync().ConfigureAwait(false);

using Microsoft.Extensions.Options;

namespace SilverbridgeWeb.WebUI.Services.Site;

internal static class TestSiteExtensions
{
    private const string DisallowAllRobots = "User-agent: *\nDisallow: /\n";

    public static IServiceCollection AddSiteOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SiteOptions>()
            .Bind(configuration.GetSection(SiteOptions.SectionName));

        return services;
    }

    /// <summary>
    /// On the test site, marks every response <c>noindex</c> and serves a <c>robots.txt</c> that disallows everything.
    /// Does nothing on the public site.
    /// </summary>
    public static void UseTestSiteNoIndex(this WebApplication app)
    {
        if (!app.Services.GetRequiredService<IOptions<SiteOptions>>().Value.IsTestSite)
        {
            return;
        }

        app.Use((context, next) =>
        {
            context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            return next(context);
        });

        app.MapGet("/robots.txt", () => TypedResults.Text(DisallowAllRobots, "text/plain"))
            .AllowAnonymous();
    }
}

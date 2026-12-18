using Microsoft.Extensions.Options;
using Quartz;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Drafting;

internal sealed class ConfigureGenerateDraftsJob(IOptions<DraftingOptions> options) : IConfigureOptions<QuartzOptions>
{
    private readonly DraftingOptions _options = options.Value;

    public void Configure(QuartzOptions options)
    {
        string jobName = typeof(GenerateDraftsJob).FullName!;

        options
            .AddJob<GenerateDraftsJob>(configure => configure.WithIdentity(jobName))
            .AddTrigger(configure =>
                configure
                    .ForJob(jobName)
                    .WithSimpleSchedule(schedule =>
                        schedule.WithIntervalInSeconds(_options.IntervalInSeconds).RepeatForever()));
    }
}

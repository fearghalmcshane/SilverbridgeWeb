using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using SilverbridgeWeb.Common.Application;
using SilverbridgeWeb.Common.Infrastructure.Outbox;
using SilverbridgeWeb.Migrator;
using SilverbridgeWeb.Modules.Attendance.Infrastructure.Database;
using SilverbridgeWeb.Modules.Bookings.Infrastructure.Database;
using SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;
using SilverbridgeWeb.Modules.Events.Infrastructure.Database;
using SilverbridgeWeb.Modules.News.Infrastructure.Database;
using SilverbridgeWeb.Modules.Matches.Infrastructure.Database;
using SilverbridgeWeb.Modules.Payments.Infrastructure.Database;
using SilverbridgeWeb.Modules.Social.Infrastructure.Database;
using SilverbridgeWeb.Modules.Users.Application;
using SilverbridgeWeb.Modules.Ticketing.Infrastructure.Database;
using SilverbridgeWeb.Modules.Users.Infrastructure;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddHostedService<MigratorWorker>();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(MigratorWorker.ActivitySourceName));

builder.Services.AddApplication([
    AssemblyReference.Assembly
]);

builder.Services.AddSingleton<InsertOutboxMessagesInterceptor>();
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddHttpClient<ClerkUserBackfillService>();

string connectionString = builder.Configuration.GetConnectionString("silverbridgeDb")!;

builder.Services.AddDbContext<EventsDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "events"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<TicketingDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "ticketing"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "attendance"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<BookingsDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "bookings"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<NewsDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "news"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<MatchesDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "matches"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<PaymentsDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "payments"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<SocialDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "social"))
        .UseSnakeCaseNamingConvention());

builder.Services.AddDbContext<CoachingDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, "coaching"))
        .UseSnakeCaseNamingConvention());

await builder.Build().RunAsync();

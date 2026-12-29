using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SilverbridgeWeb.Modules.Coaching.Infrastructure.Database;

internal sealed class CoachingDbContextFactory : IDesignTimeDbContextFactory<CoachingDbContext>
{
    public CoachingDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CoachingDbContext>();

        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=silverbridgeweb;Username=postgres",
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Coaching))
            .UseSnakeCaseNamingConvention();

        return new CoachingDbContext(optionsBuilder.Options);
    }
}

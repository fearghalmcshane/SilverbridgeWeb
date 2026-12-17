using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SilverbridgeWeb.Modules.Social.Infrastructure.Database;

internal sealed class SocialDbContextFactory : IDesignTimeDbContextFactory<SocialDbContext>
{
    public SocialDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SocialDbContext>();

        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=silverbridgeweb;Username=postgres",
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Social))
            .UseSnakeCaseNamingConvention();

        return new SocialDbContext(optionsBuilder.Options);
    }
}

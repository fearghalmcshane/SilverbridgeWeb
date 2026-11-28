using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure.Database;

internal sealed class ModuleTemplateDbContextFactory : IDesignTimeDbContextFactory<ModuleTemplateDbContext>
{
    public ModuleTemplateDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ModuleTemplateDbContext>();

        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=silverbridgeweb;Username=postgres",
            npgsqlOptions => npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.ModuleTemplate))
            .UseSnakeCaseNamingConvention();

        return new ModuleTemplateDbContext(optionsBuilder.Options);
    }
}

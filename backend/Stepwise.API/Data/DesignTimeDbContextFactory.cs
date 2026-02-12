using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Stepwise.API.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<StepwiseDbContext>
{
    public StepwiseDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Database=stepwise;Username=stepwise;Password=stepwise";

        var optionsBuilder = new DbContextOptionsBuilder<StepwiseDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new StepwiseDbContext(optionsBuilder.Options);
    }
}

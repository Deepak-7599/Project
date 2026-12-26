using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ViadhaiFarms.Api.Infrastructure.Persistence;

public sealed class FarmsDbContextFactory : IDesignTimeDbContextFactory<FarmsDbContext>
{
    public FarmsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<FarmsDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__Default to run EF Core migration commands.");
        }

        var options = new DbContextOptionsBuilder<FarmsDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new FarmsDbContext(options);
    }
}

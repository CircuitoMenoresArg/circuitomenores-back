using Infrastructure.Data;
using Infrastructure.Data.Seeders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly SemaphoreSlim PostgresInitLock = new(1, 1);
    private SqliteConnection? _sqliteConnection;
    private readonly string? _postgresConnectionString = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:AutoMigrate"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType.Name.Contains("DbContextOptionsConfiguration", StringComparison.Ordinal))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            if (!string.IsNullOrWhiteSpace(_postgresConnectionString))
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(_postgresConnectionString));
            }
            else
            {
                _sqliteConnection = new SqliteConnection("DataSource=:memory:");
                _sqliteConnection.Open();

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlite(_sqliteConnection));
            }
        });
    }

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(_postgresConnectionString))
        {
            await PostgresInitLock.WaitAsync();
            try
            {
                using var scope = Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await dbContext.Database.MigrateAsync();
                await DatabaseSeeder.SeedAsync(dbContext);
            }
            finally
            {
                PostgresInitLock.Release();
            }

            return;
        }

        using var sqliteScope = Services.CreateScope();
        var sqliteDb = sqliteScope.ServiceProvider.GetRequiredService<AppDbContext>();
        await sqliteDb.Database.EnsureCreatedAsync();
        await DatabaseSeeder.SeedAsync(sqliteDb);
    }

    public new async Task DisposeAsync()
    {
        if (_sqliteConnection is not null)
        {
            await _sqliteConnection.DisposeAsync();
        }

        await base.DisposeAsync();
    }
}

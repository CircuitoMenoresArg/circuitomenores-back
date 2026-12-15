using Application.Interfaces.Security;
using Infrastructure.Data;
using Infrastructure.Data.Seeders;
using Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CircuitoMenores.Tests.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestJwtSecretKey = "test-only-jwt-secret-key-with-at-least-32-characters!";
    public const string TestJwtIssuer = "CircuitoMenores.Tests";
    public const string TestJwtAudience = "CircuitoMenores.Tests.Clients";
    public const string TestSuperAdminEmail = "superadmin@test.local";
    public const string TestSuperAdminPassword = "TestSuperAdmin!Password123";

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
                ["Database:AutoMigrate"] = "false",
                ["Jwt:SecretKey"] = TestJwtSecretKey,
                ["Jwt:Issuer"] = TestJwtIssuer,
                ["Jwt:Audience"] = TestJwtAudience,
                ["Jwt:ExpirationMinutes"] = "60",
                ["Jwt:PlanilleroExpirationMinutes"] = "720",
                ["RateLimiting:PlanilleroPin:PermitLimit"] = "100",
                ["RateLimiting:PlanilleroPin:WindowSeconds"] = "60",
                ["RateLimiting:AuthLogin:PermitLimit"] = "1000",
                ["RateLimiting:AuthLogin:WindowSeconds"] = "60",
                ["Seed:SuperAdmin:Nombre"] = "SuperAdmin Test",
                ["Seed:SuperAdmin:Email"] = TestSuperAdminEmail,
                ["Seed:SuperAdmin:Password"] = TestSuperAdminPassword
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
                var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
                var superAdminOptions = scope.ServiceProvider.GetRequiredService<IOptions<SuperAdminSeedOptions>>().Value;

                await dbContext.Database.MigrateAsync();
                await DatabaseSeeder.SeedAsync(dbContext, passwordHasher, superAdminOptions);
            }
            finally
            {
                PostgresInitLock.Release();
            }

            return;
        }

        using var sqliteScope = Services.CreateScope();
        var sqliteDb = sqliteScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sqliteHasher = sqliteScope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var sqliteSeedOptions = sqliteScope.ServiceProvider.GetRequiredService<IOptions<SuperAdminSeedOptions>>().Value;

        await sqliteDb.Database.EnsureCreatedAsync();
        await DatabaseSeeder.SeedAsync(sqliteDb, sqliteHasher, sqliteSeedOptions);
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

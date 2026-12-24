using API.Extensions;
using API.Hubs;
using API.Middleware;
using Application;
using Application.Interfaces.Security;
using Infrastructure;
using Infrastructure.Data;
using Infrastructure.Data.Seeders;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.ConfigureKestrel(options =>
        options.Limits.MaxRequestBodySize = 10 * 1024 * 1024);
}

var port = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(port, out var portNumber) && portNumber > 0)
{
    builder.WebHost.UseUrls($"http://*:{portNumber}");
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

if (app.Configuration.GetValue<bool>("Database:AutoMigrate") &&
    app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
    var superAdminOptions = scope.ServiceProvider.GetRequiredService<IOptions<SuperAdminSeedOptions>>().Value;

    await dbContext.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(dbContext, passwordHasher, superAdminOptions);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseResponseCompression();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    var dbOk = await db.Database.CanConnectAsync(ct);
    var payload = new
    {
        status = dbOk ? "ok" : "degraded",
        database = dbOk ? "ok" : "unreachable",
        service = "circuitomenores-api",
        timestamp = DateTimeOffset.UtcNow
    };

    return dbOk
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.MapControllers();
app.MapHub<TorneoHub>("/hubs/torneo");

app.Run();

public partial class Program;

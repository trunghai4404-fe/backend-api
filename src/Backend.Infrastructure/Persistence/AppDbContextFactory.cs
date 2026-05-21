using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.Text.Json;

namespace Backend.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? TryReadApiConnectionString()
            ?? "Host=localhost;Port=5432;Database=backend_design_time;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, b => b.MigrationsAssembly("Backend.Infrastructure"))
            .Options;

        return new AppDbContext(options);
    }

    private static string? TryReadApiConnectionString()
    {
        var currentDirectory = Directory.GetCurrentDirectory();
        var candidates = new[]
        {
            Path.Combine(currentDirectory, "src", "Backend.Api", "appsettings.Development.json"),
            Path.Combine(currentDirectory, "src", "Backend.Api", "appsettings.json"),
            Path.GetFullPath(Path.Combine(currentDirectory, "..", "Backend.Api", "appsettings.Development.json")),
            Path.GetFullPath(Path.Combine(currentDirectory, "..", "Backend.Api", "appsettings.json"))
        };

        foreach (var path in candidates.Distinct())
        {
            if (!File.Exists(path)) continue;

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
                connectionStrings.TryGetProperty("Default", out var defaultConnection))
            {
                var value = defaultConnection.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }
}

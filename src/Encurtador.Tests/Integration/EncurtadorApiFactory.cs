using Encurtador.Infrastructure.Persistence;
using Encurtador.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Encurtador.Tests.Integration;

/// <summary>
/// Sobe a API com SQLite em arquivo (D-1) e relógio controlável. Dois hosts com o mesmo
/// <see cref="DatabasePath"/> simulam o reinício da aplicação.
/// </summary>
public class EncurtadorApiFactory : WebApplicationFactory<Program>
{
    public const string BaseUrl = "https://enc.test";

    private readonly bool ownsDatabase;

    public EncurtadorApiFactory(string? databasePath = null)
    {
        ownsDatabase = databasePath is null;
        DatabasePath = databasePath ?? Path.Combine(Path.GetTempPath(), $"encurtador-{Guid.NewGuid():N}.db");
    }

    public string DatabasePath { get; }

    public FakeTimeProvider Time { get; } = new();

    public HttpClient CreateNoRedirectClient()
    {
        return CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:MigrateOnStartup"] = "false",
                ["Shortener:BaseUrl"] = BaseUrl,
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<LinkDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<LinkDbContext>>();
            services.AddDbContext<LinkDbContext>(options => options.UseSqlite($"Data Source={DatabasePath}"));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Time);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LinkDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && ownsDatabase)
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(DatabasePath);
        }
    }
}

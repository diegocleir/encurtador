using Encurtador.Application.Repositories;
using Encurtador.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Encurtador.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LinkDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));
        services.AddScoped<ILinkRepository, LinkRepository>();

        return services;
    }
}

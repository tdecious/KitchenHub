using KitchenHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KitchenHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddKitchenHubInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContextFactory<KitchenHubDbContext>(options =>
            options.UseSqlite(connectionString));

        return services;
    }
}

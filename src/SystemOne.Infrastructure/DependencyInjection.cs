using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SystemOne.Infrastructure.Data;

namespace SystemOne.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SystemOne")
            ?? throw new InvalidOperationException("Connection string 'SystemOne' não configurada.");

        services.AddDbContext<SystemOneDbContext>(options => options.UseNpgsql(connectionString));

        return services;
    }
}

using Billiards.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billiards.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = PostgresConnection.Resolve(configuration);
        services.AddDbContext<BilliardsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<BilliardsDbContext>());
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        return services;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using REBOOT.Infrastructure.Persistence;

namespace REBOOT.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Reboot");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:Reboot using local user-secrets or a secure environment setting.");
        }

        services.AddDbContext<RebootDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}

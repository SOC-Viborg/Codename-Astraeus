using Astraeus.Api.Data;
using Astraeus.Api.Data.Interceptors;
using Astraeus.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Extensions
{
    public static class DatabaseServiceExtensions
    {
        public static IServiceCollection AddDatabaseServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<EncryptionService>();
            services.AddSingleton<TimestampInterceptor>();
            services.AddSingleton<EncryptionInterceptor>();

            services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            {
                var connectionString = configuration.GetConnectionString("PostgresDb");
                options.UseNpgsql(connectionString);
                options.AddInterceptors(
                        serviceProvider.GetRequiredService<TimestampInterceptor>(),
                        serviceProvider.GetRequiredService<EncryptionInterceptor>());
            });

            services.AddHostedService<MigrationService>();

            return services;
        }
    }
}

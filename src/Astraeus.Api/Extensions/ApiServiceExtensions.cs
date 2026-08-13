using Astraeus.Api.Repositories;

namespace Astraeus.Api.Extensions
{
    public static class ApiServiceExtensions
    {

        public static IServiceCollection AddApiRepositories(this IServiceCollection services)
        {

            services.AddScoped<UserRepository>();
            services.AddScoped<ProjectRepository>();
            services.AddScoped<DatabaseRepository>();

            return services;
        }

        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            return services;
        }
    }
}

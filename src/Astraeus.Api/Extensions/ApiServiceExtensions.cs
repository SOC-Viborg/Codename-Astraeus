using Astraeus.Api.Repositories;
using Astraeus.Api.Services;

namespace Astraeus.Api.Extensions
{
    public static class ApiServiceExtensions
    {

        public static IServiceCollection AddApiRepositories(this IServiceCollection services)
        {

            //services.AddScoped<UserRepository>();
            services.AddScoped<ProjectRepository>();
            //services.AddScoped<DatabaseRepository>();

            return services;
        }

        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            services.AddScoped<ProjectService>();

            return services;
        }
    }
}

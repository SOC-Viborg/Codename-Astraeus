using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services;
using Astraeus.Api.Services.Database;
using Astraeus.Api.Services.Docker;

namespace Astraeus.Api.Extensions
{
    public static class ApiServiceExtensions
    {
        public static IServiceCollection AddApiConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<NetworkSettings>(configuration.GetSection("Network"));

            return services;
        }

        public static IServiceCollection AddApiRepositories(this IServiceCollection services)
        {

            //services.AddScoped<UserRepository>();
            services.AddScoped<ProjectRepository>();
            services.AddScoped<DatabaseRepository>();
            services.AddScoped<DbUserRepository>();
            services.AddScoped<ContainerRepository>();
            services.AddScoped<InvitationRepository>();
            services.AddScoped<PermissionRepository>();

            return services;
        }

        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            services.AddScoped<UserService>();

            services.AddScoped<UserContextFactory>();
            services.AddScoped<IUserContext, UserContext>();

            services.AddScoped<ProjectService>();
            services.AddScoped<SqlService>();
            services.AddScoped<InvitationService>();
            services.AddScoped<PermissionService>();
            services.AddScoped<DatabaseService>();

            services.AddSingleton<ContainerRequestQueue>();
            services.AddSingleton<DockerService>();
            services.AddSingleton<ContainerOrchestrationService>();
            services.AddHostedService<ContainerWorker>();

            services.AddSingleton<PostgresInterpreter>();
            services.AddSingleton<MySqlInterpreter>();
            services.AddSingleton<MariaDbInterpreter>();

            services.AddSingleton<DatabaseInterpreterFactory>();

            return services;
        }
    }
}

using Microsoft.OpenApi;
using Swagger.Bootstrap;

namespace Astraeus.Api.Extensions
{
    public static class SwaggerServiceExtensions
    {
        public static IServiceCollection AddSwaggerServices(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Version = "v1",
                    Title = "CodenameAstraeus",
                    Description = "ASP.NET Core Web API",
                });
            });

            services.AddSwaggerBootstrap(options =>
            {
                options.UseExperimentalFeatures = true;
            });

            return services;
        }

        public static IApplicationBuilder UseSwaggerServices(this WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerBootstrap();
            }

            return app;
        }
    }
}

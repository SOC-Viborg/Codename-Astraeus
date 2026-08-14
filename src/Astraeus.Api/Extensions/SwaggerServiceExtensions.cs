using Microsoft.OpenApi;
using Swagger.Bootstrap;

namespace Astraeus.Api.Extensions
{
    public static class SwaggerServiceExtensions
    {
        public static IServiceCollection AddSwaggerServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSwaggerGen(options =>
            {
                var oauthAuthority = configuration.GetValue<string>("OAuth:Authority");

                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Version = "v1",
                    Title = "CodenameAstraeus",
                    Description = "ASP.NET Core Web API",
                });

                options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    Flows = new OpenApiOAuthFlows
                    {
                        AuthorizationCode = new OpenApiOAuthFlow
                        {
                            AuthorizationUrl = new Uri($"{oauthAuthority}/protocol/openid-connect/auth"),
                            TokenUrl = new Uri($"{oauthAuthority}/protocol/openid-connect/token"),
                            Scopes = new Dictionary<string, string>
                            {
                                { "openid", "OpenID Connect" },
                                { "profile", "User profile" },
                                { "roles", "User Roles" }
                            }
                        }
                    }
                });

                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("oauth2", document)] = new List<string> { "openid", "profile", "roles" }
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
                app.UseSwaggerBootstrap(options =>
                {
                    options.OAuthUsePkce();
                    options.OAuthScopeSeparator(" ");
                });
            }

            return app;
        }
    }
}

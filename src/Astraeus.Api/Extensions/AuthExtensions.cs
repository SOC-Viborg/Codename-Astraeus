using Microsoft.IdentityModel.Tokens;

namespace Astraeus.Api.Extensions
{
    public static class AuthExtensions
    {
        public static void AddOidcAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuthentication("Bearer")
            .AddJwtBearer("Bearer", options =>
            {
                var oauthAuthority = configuration.GetValue<string>("OIDC:Authority");

                options.Authority = oauthAuthority;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    RoleClaimType = "groups",
                };

                if (configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") == "Development")
                {
                    options.RequireHttpsMetadata = false;
                }
            });

            services.AddAuthorization();

            var adminGroups = configuration
                .GetSection("Authorization:AdminGroups")
                .Get<string[]>() ?? [];

            services.AddAuthorizationBuilder()
                .AddPolicy("AdminOnly", policy =>
                {
                    policy.RequireAuthenticatedUser();

                    if (adminGroups.Length > 0)
                        policy.RequireRole(adminGroups);
                    else
                        policy.RequireAssertion(_ => false);
                });
        }
    }
}

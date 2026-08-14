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
                var oauthAuthority = configuration.GetValue<string>("OAuth:Authority");

                options.Authority = oauthAuthority;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false
                };

                if (configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") == "Development")
                {
                    options.RequireHttpsMetadata = false;
                }
            });

            services.AddAuthorization();
        }
    }
}

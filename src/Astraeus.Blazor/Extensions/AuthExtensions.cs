using Astraeus.Blazor.Oidc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Astraeus.Blazor.Extensions
{
    public static class AuthExtensions
    {
        public static IServiceCollection AddOpenIdConnectAuth(this IServiceCollection services, IConfiguration configuration)
        {
            const string MS_OIDC_SCHEME = "MicrosoftOidc";

            services.AddAuthentication(MS_OIDC_SCHEME)
                .AddOpenIdConnect(MS_OIDC_SCHEME, oidcOptions =>
                {
                    oidcOptions.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

                    //oidcOptions.Scope.Add("{APP ID URI}/Weather.Get");

                    oidcOptions.ResponseType = OpenIdConnectResponseType.Code;

                    oidcOptions.SaveTokens = true;

                    oidcOptions.MapInboundClaims = false;
                    oidcOptions.TokenValidationParameters.NameClaimType = JwtRegisteredClaimNames.Name;
                    oidcOptions.TokenValidationParameters.RoleClaimType = "roles";

                    if (configuration["ASPNETCORE_ENVIRONMENT"] == "Development")
                    {
                        oidcOptions.RequireHttpsMetadata = false;
                    }
                })
                .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme);

            services.ConfigureCookieOidc(CookieAuthenticationDefaults.AuthenticationScheme, MS_OIDC_SCHEME);

            services.AddAuthorization();

            services.AddCascadingAuthenticationState();

            return services;
        }

        public static IServiceCollection ConfigureCookieOidc(this IServiceCollection services, string cookieScheme, string oidcScheme)
        {
            services.AddSingleton<CookieOidcRefresher>();

            services.AddOptions<CookieAuthenticationOptions>(cookieScheme).Configure<CookieOidcRefresher>((cookieOptions, refresher) =>
            {
                cookieOptions.Events.OnValidatePrincipal = async context => await refresher.ValidateOrRefreshCookieAsync(context, oidcScheme);
            });

            services.AddOptions<OpenIdConnectOptions>(oidcScheme).Configure(oidcOptions =>
            {
                // Request a refresh_token.
                oidcOptions.Scope.Add(OpenIdConnectScope.OfflineAccess);

                // Store the refresh_token.
                oidcOptions.SaveTokens = true;
            });

            return services;
        }
    }
}

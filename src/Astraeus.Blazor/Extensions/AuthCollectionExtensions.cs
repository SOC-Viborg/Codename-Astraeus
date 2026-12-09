using Astraeus.Blazor.Oidc;
using Astraeus.Blazor.Services;
using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Astraeus.Blazor.Extensions
{
    public static class AuthCollectionExtensions
    {
        public static IServiceCollection AddOpenIdConnectAuth(this IServiceCollection services, IConfiguration configuration)
        {
            const string MS_OIDC_SCHEME = "MicrosoftOidc";

            services.AddAuthentication(options =>
                {
                    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = MS_OIDC_SCHEME;
                    options.DefaultSignOutScheme = MS_OIDC_SCHEME;
                })
                .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
                {
                    options.Cookie.Name = "__Host-Astraeus";

                    options.EventsType = typeof(CookieEvents);
                })
                .AddOpenIdConnect(MS_OIDC_SCHEME, oidcOptions =>
                {
                    oidcOptions.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

                    oidcOptions.ResponseType = OpenIdConnectResponseType.Code;

                    oidcOptions.GetClaimsFromUserInfoEndpoint = true;
                    oidcOptions.SaveTokens = false;

                    oidcOptions.MapInboundClaims = false;
                    oidcOptions.TokenValidationParameters.NameClaimType = JwtRegisteredClaimNames.Name;
                    oidcOptions.TokenValidationParameters.RoleClaimType = "groups";

                    if (configuration["ASPNETCORE_ENVIRONMENT"] == "Development")
                    {
                        oidcOptions.RequireHttpsMetadata = false;
                    }

                    oidcOptions.EventsType = typeof(OidcEvents);
                });

            services.AddMemoryCache();

            services.AddOpenIdConnectAccessTokenManagement()
                .AddBlazorServerAccessTokenManagement<ServerSideTokenStore>();

            services.AddTransient<CookieEvents>();
            services.AddTransient<OidcEvents>();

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

            services.AddCascadingAuthenticationState();

            return services;
        }

        [Obsolete("This method is deprecated and will be removed in a future version.")]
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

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
            //services.AddAuthentication(options =>
            //{
            //    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            //    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            //    //options.DefaultSignOutScheme = OpenIdConnectDefaults.AuthenticationScheme;
            //})
            //.AddCookie(options =>
            //{
            //    //options.Cookie.SameSite = SameSiteMode.None;
            //    //options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            //})
            //.AddOpenIdConnect(options =>
            //{
            //    //options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            //    options.Authority = configuration["OIDC:Authority"];
            //    options.ClientId = configuration["OIDC:ClientId"];
            //    options.ClientSecret = configuration["OIDC:ClientSecret"];
            //    options.ResponseType = "code";
            //    //options.SignedOutRedirectUri = "/";
            //    options.Scope.Add("openid");
            //    options.Scope.Add("profile");
            //    options.Scope.Add("roles");
            //    options.Scope.Add("email");
            //    options.Scope.Add("offline_access");
            //    options.SaveTokens = true;
            //    options.GetClaimsFromUserInfoEndpoint = true;
            //    //options.ResponseMode = "form_post";

            //    if (configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") == "Development")
            //    {
            //        options.RequireHttpsMetadata = false;
            //    }
            //});

            const string MS_OIDC_SCHEME = "MicrosoftOidc";

            services.AddAuthentication(MS_OIDC_SCHEME)
                .AddOpenIdConnect(MS_OIDC_SCHEME, oidcOptions =>
                {
                    oidcOptions.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

                    //oidcOptions.Scope.Add("{APP ID URI}/Weather.Get");

                    //oidcOptions.Authority = configuration["OIDC:Authority"];
                    //oidcOptions.ClientId = configuration["OIDC:ClientId"];
                    //oidcOptions.ClientSecret = configuration["OIDC:ClientSecret"];

                    //oidcOptions.Scope.Clear();
                    //oidcOptions.Scope.Add("openid");
                    //oidcOptions.Scope.Add("profile");
                    //oidcOptions.Scope.Add("offline_access");

                    oidcOptions.Events.OnRedirectToIdentityProvider = context =>
                    {
                        var req = context.Request;

                        Console.WriteLine($"[OIDC Redirect] Scheme: {req.Scheme}");
                        Console.WriteLine($"[OIDC Redirect] Host:   {req.Host}");
                        Console.WriteLine($"[OIDC Redirect] Path:   {req.Path}");
                        Console.WriteLine($"[OIDC Redirect] Query:  {req.QueryString}");
                        Console.WriteLine($"[OIDC Redirect] RedirectUri: {context.ProtocolMessage.RedirectUri}");

                        return Task.CompletedTask;
                    };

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

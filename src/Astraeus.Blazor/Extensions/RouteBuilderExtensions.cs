using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Astraeus.Blazor.Extensions
{
    public static class RouteBuilderExtensions
    {
        public static void MapAuthEndpoints(this IEndpointRouteBuilder builder)
        {
            builder.MapGet("/login", (HttpContext context) =>
            {
                var returnUrl = context.Request.Query["returnUrl"].ToString();
                if (string.IsNullOrEmpty(returnUrl))
                    returnUrl = "/";

                var props = new AuthenticationProperties
                {
                    RedirectUri = returnUrl
                };

                return Results.Challenge(props);
            }).AllowAnonymous();

            builder.MapGet("/logout", async context =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                //await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme,
                //    new AuthenticationProperties
                //    {
                //        RedirectUri = "/"
                //    });
            });
        }
    }
}

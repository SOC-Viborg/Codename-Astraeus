using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Blazor.Extensions
{
    internal static class LoginLogoutEndpointRouteBuilderExtensions
    {
        internal static IEndpointConventionBuilder MapLoginAndLogout(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup("");

            const string MS_OIDC_SCHEME = "MicrosoftOidc";

            group.MapGet("/login", (string? returnUrl) =>
                TypedResults.Challenge(GetAuthProperties(returnUrl), authenticationSchemes: new[] { MS_OIDC_SCHEME }))
                .AllowAnonymous();


            // Sign out of the Cookie and OIDC handlers. If you do not sign out with the OIDC handler,
            // the user will automatically be signed back in the next time they visit a page that requires authentication
            // without being able to choose another account.
            group.MapPost("/logout", ([FromForm] string? returnUrl) => TypedResults.SignOut(GetAuthProperties("/"),
                [CookieAuthenticationDefaults.AuthenticationScheme, "MicrosoftOidc"]));

            return group;
        }

        private static AuthenticationProperties GetAuthProperties(string? returnUrl)
        {
            const string pathBase = "/";

            // Prevent open redirects.
            if (string.IsNullOrEmpty(returnUrl))
            {
                returnUrl = pathBase;
            }
            else if (!Uri.IsWellFormedUriString(returnUrl, UriKind.Relative))
            {
                returnUrl = new Uri(returnUrl, UriKind.Absolute).PathAndQuery;
            }
            else if (returnUrl[0] != '/')
            {
                returnUrl = $"{pathBase}{returnUrl}";
            }

            return new AuthenticationProperties { RedirectUri = returnUrl };
        }
    }
}

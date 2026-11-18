using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Astraeus.Blazor.Oidc
{
    public class CookieEvents(IUserTokenStore store) : CookieAuthenticationEvents
    {
        public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
        {
            var token = await store.GetTokenAsync(context.Principal!);
            if (!token.Succeeded)
            {
                context.RejectPrincipal();
            }

            await base.ValidatePrincipal(context);
        }

        public override async Task SigningOut(CookieSigningOutContext context)
        {
            await context.HttpContext.RevokeRefreshTokenAsync();

            await base.SigningOut(context);
        }
    }
}

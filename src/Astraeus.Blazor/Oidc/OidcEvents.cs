using Duende.AccessTokenManagement;
using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Astraeus.Blazor.Oidc
{
    public class OidcEvents(IUserTokenStore store) : OpenIdConnectEvents
    {
        public override async Task TokenValidated(TokenValidatedContext context)
        {
            var exp = DateTimeOffset.UtcNow.AddSeconds(double.Parse(context.TokenEndpointResponse!.ExpiresIn));

            await store.StoreTokenAsync(context.Principal!, new UserToken
            {
                AccessToken = AccessToken.Parse(context.TokenEndpointResponse.AccessToken),
                AccessTokenType = AccessTokenType.Parse(context.TokenEndpointResponse.TokenType),
                RefreshToken = RefreshToken.Parse(context.TokenEndpointResponse.RefreshToken),
                Scope = Scope.Parse(context.TokenEndpointResponse.Scope),

                // The clientid isn't always returned from the protocol response.
                // Either get it from IOptions<OpenIdConnectOptions> or hard code it like below. 
                ClientId = ClientId.Parse(context.TokenEndpointResponse.ClientId ?? "interactive.confidential.short"),
                IdentityToken = IdentityToken.Parse(context.TokenEndpointResponse.IdToken),
                Expiration = exp,
            });

            await base.TokenValidated(context);
        }
    }
}

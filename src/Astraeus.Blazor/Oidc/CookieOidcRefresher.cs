using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Astraeus.Blazor.Oidc
{
    [Obsolete("This class is deprecated and will be removed in a future version.")]
    internal sealed class CookieOidcRefresher(IOptionsMonitor<OpenIdConnectOptions> oidcOptionsMonitor, ILogger<CookieOidcRefresher> logger)
    {
        private readonly OpenIdConnectProtocolValidator oidcTokenValidator = new()
        {
            RequireNonce = false,
        };

        public async Task ValidateOrRefreshCookieAsync(CookieValidatePrincipalContext validateContext, string oidcScheme)
        {
            // Check if the principal is null or if the authentication scheme is not the expected OIDC scheme
            if (validateContext.Principal == null)
            {
                // Log a warning and skip the refresh process if the principal is null
                logger.LogWarning("CookieOidcRefresher: Principal is null. Skipping refresh.");
                return;
            }

            // Check if the authentication scheme is not the expected OIDC scheme
            logger.LogInformation("CookieOidcRefresher: ValidateOrRefreshCookieAsync START for scheme {Scheme}", oidcScheme);

            var expiresAtText = validateContext.Properties.GetTokenValue("expires_at");

            // If the expires_at token is not present, we cannot determine if a refresh is needed
            if (string.IsNullOrEmpty(expiresAtText))
            {
                // Log a warning and skip the refresh process if the expires_at token is missing
                logger.LogWarning("CookieOidcRefresher: expires_at token is missing. Skipping refresh.");
                return;
            }

            // Log the current expires_at value for debugging purposes
            logger.LogInformation("CookieOidcRefresher: expires_at = {ExpiresAt}", expiresAtText);

            if (!DateTimeOffset.TryParse(expiresAtText, out var expiresAt))
            {
                // Log a warning and skip the refresh process if the expires_at token cannot be parsed
                logger.LogWarning("CookieOidcRefresher: Could not parse expires_at. Skipping refresh.");
                return;
            }

            var oidcOptions = oidcOptionsMonitor.Get(oidcScheme);
            var now = oidcOptions.TimeProvider!.GetUtcNow();

            // Log the current time and the expires_at value for debugging purposes
            logger.LogInformation("CookieOidcRefresher: now = {Now}, expires_at = {ExpiresAt}", now, expiresAt);

            // Not time to refresh yet
            if (now + TimeSpan.FromMinutes(5) < expiresAt)
            {
                // Log that the access token is still valid and no refresh is needed
                logger.LogInformation("CookieOidcRefresher: Access token still valid. No refresh needed.");
                return;
            }

            // Log that the access token is about to expire and a refresh will be attempted
            logger.LogWarning("CookieOidcRefresher: Access token expires soon. Attempting refresh...");

            var config = await oidcOptions.ConfigurationManager!.GetConfigurationAsync(validateContext.HttpContext.RequestAborted);
            var tokenEndpoint = config.TokenEndpoint;

            // Log the token endpoint for debugging purposes
            logger.LogInformation("CookieOidcRefresher: TokenEndpoint = {TokenEndpoint}", tokenEndpoint);

            var refreshToken = validateContext.Properties.GetTokenValue("refresh_token");

            // Log the current refresh_token for debugging purposes
            logger.LogInformation("CookieOidcRefresher: Current refresh_token = {RefreshToken}", refreshToken);

            using var refreshResponse = await oidcOptions.Backchannel.PostAsync(
                tokenEndpoint,
                new FormUrlEncodedContent(new Dictionary<string, string?>
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = oidcOptions.ClientId,
                    ["client_secret"] = oidcOptions.ClientSecret,
                    ["scope"] = string.Join(" ", oidcOptions.Scope),
                    ["refresh_token"] = refreshToken,
                }));

            // Log the response status code for debugging purposes
            logger.LogInformation("CookieOidcRefresher: Refresh response status = {StatusCode}", refreshResponse.StatusCode);

            if (!refreshResponse.IsSuccessStatusCode)
            {
                var errorText = await refreshResponse.Content.ReadAsStringAsync();

                // Log the error response for debugging purposes
                logger.LogError("CookieOidcRefresher: Refresh failed. Rejecting principal. Response: {Response}", errorText);

                validateContext.RejectPrincipal();
                return;
            }

            var refreshJson = await refreshResponse.Content.ReadAsStringAsync();

            // Log the refresh response JSON for debugging purposes
            logger.LogInformation("CookieOidcRefresher: Refresh JSON = {Json}", refreshJson);

            var message = new OpenIdConnectMessage(refreshJson);

            var validationParameters = oidcOptions.TokenValidationParameters.Clone();
            if (oidcOptions.ConfigurationManager is BaseConfigurationManager baseConfig)
            {
                validationParameters.ConfigurationManager = baseConfig;
            }
            else
            {
                validationParameters.ValidIssuer = config.Issuer;
                validationParameters.IssuerSigningKeys = config.SigningKeys;
            }

            // Log that the ID token validation is starting
            logger.LogInformation("CookieOidcRefresher: Validating ID token...");
            var validationResult = await oidcOptions.TokenHandler.ValidateTokenAsync(message.IdToken, validationParameters);

            if (!validationResult.IsValid)
            {
                // Log the validation failure and reject the principal if the ID token is invalid
                logger.LogError("CookieOidcRefresher: ID token validation failed. Rejecting principal.");
                validateContext.RejectPrincipal();
                return;
            }

            // Log that the ID token validation was successful
            logger.LogInformation("CookieOidcRefresher: ID token validated successfully.");

            var validatedIdToken = JwtSecurityTokenConverter.Convert(validationResult.SecurityToken as JsonWebToken);
            validatedIdToken.Payload["nonce"] = null;

            // Log that the token response validation is starting
            logger.LogInformation("CookieOidcRefresher: Validating token response with protocol validator...");
            oidcTokenValidator.ValidateTokenResponse(new()
            {
                ProtocolMessage = message,
                ClientId = oidcOptions.ClientId,
                ValidatedIdToken = validatedIdToken,
            });

            // Log that the token response validation was successful
            logger.LogInformation("CookieOidcRefresher: Token response validated.");

            validateContext.ShouldRenew = true;
            validateContext.ReplacePrincipal(new ClaimsPrincipal(validationResult.ClaimsIdentity));

            var expiresIn = int.Parse(message.ExpiresIn, NumberStyles.Integer, CultureInfo.InvariantCulture);
            var newExpiresAt = now + TimeSpan.FromSeconds(expiresIn);

            // Log the new expires_at value for debugging purposes
            logger.LogInformation("CookieOidcRefresher: New expires_at = {ExpiresAt}", newExpiresAt);

            validateContext.Properties.StoreTokens([
                new() { Name = "access_token", Value = message.AccessToken },
                new() { Name = "id_token", Value = message.IdToken },
                new() { Name = "refresh_token", Value = message.RefreshToken ?? refreshToken ?? string.Empty },
                new() { Name = "token_type", Value = message.TokenType },
                new() { Name = "expires_at", Value = newExpiresAt.ToString("o", CultureInfo.InvariantCulture) },
            ]);

            // Log that the tokens have been updated and the cookie will be renewed
            logger.LogInformation("CookieOidcRefresher: Tokens updated. Cookie will be renewed.");

            // Log that the ValidateOrRefreshCookieAsync method has completed
            logger.LogInformation("CookieOidcRefresher: ValidateOrRefreshCookieAsync END");
        }
    }
}

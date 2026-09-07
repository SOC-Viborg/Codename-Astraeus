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
    internal sealed class CookieOidcRefresher(IOptionsMonitor<OpenIdConnectOptions> oidcOptionsMonitor, ILogger<CookieOidcRefresher> logger)
    {
        private readonly OpenIdConnectProtocolValidator oidcTokenValidator = new()
        {
            RequireNonce = false,
        };

        public async Task ValidateOrRefreshCookieAsync(CookieValidatePrincipalContext validateContext, string oidcScheme)
        {
            logger.LogInformation("CookieOidcRefresher: ValidateOrRefreshCookieAsync START for scheme {Scheme}", oidcScheme);

            var expiresAtText = validateContext.Properties.GetTokenValue("expires_at");
            logger.LogInformation("CookieOidcRefresher: expires_at = {ExpiresAt}", expiresAtText);

            if (!DateTimeOffset.TryParse(expiresAtText, out var expiresAt))
            {
                logger.LogWarning("CookieOidcRefresher: Could not parse expires_at. Skipping refresh.");
                return;
            }

            var oidcOptions = oidcOptionsMonitor.Get(oidcScheme);
            var now = oidcOptions.TimeProvider!.GetUtcNow();
            logger.LogInformation("CookieOidcRefresher: now = {Now}, expires_at = {ExpiresAt}", now, expiresAt);

            // Not time to refresh yet
            if (now + TimeSpan.FromMinutes(5) < expiresAt)
            {
                logger.LogInformation("CookieOidcRefresher: Access token still valid. No refresh needed.");
                return;
            }

            logger.LogWarning("CookieOidcRefresher: Access token expires soon. Attempting refresh...");

            var config = await oidcOptions.ConfigurationManager!.GetConfigurationAsync(validateContext.HttpContext.RequestAborted);
            var tokenEndpoint = config.TokenEndpoint;
            logger.LogInformation("CookieOidcRefresher: TokenEndpoint = {TokenEndpoint}", tokenEndpoint);

            var refreshToken = validateContext.Properties.GetTokenValue("refresh_token");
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

            logger.LogInformation("CookieOidcRefresher: Refresh response status = {StatusCode}", refreshResponse.StatusCode);

            if (!refreshResponse.IsSuccessStatusCode)
            {
                var errorText = await refreshResponse.Content.ReadAsStringAsync();
                logger.LogError("CookieOidcRefresher: Refresh failed. Rejecting principal. Response: {Response}", errorText);

                validateContext.RejectPrincipal();
                return;
            }

            var refreshJson = await refreshResponse.Content.ReadAsStringAsync();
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

            logger.LogInformation("CookieOidcRefresher: Validating ID token...");
            var validationResult = await oidcOptions.TokenHandler.ValidateTokenAsync(message.IdToken, validationParameters);

            if (!validationResult.IsValid)
            {
                logger.LogError("CookieOidcRefresher: ID token validation failed. Rejecting principal.");
                validateContext.RejectPrincipal();
                return;
            }

            logger.LogInformation("CookieOidcRefresher: ID token validated successfully.");

            var validatedIdToken = JwtSecurityTokenConverter.Convert(validationResult.SecurityToken as JsonWebToken);
            validatedIdToken.Payload["nonce"] = null;

            logger.LogInformation("CookieOidcRefresher: Validating token response with protocol validator...");
            oidcTokenValidator.ValidateTokenResponse(new()
            {
                ProtocolMessage = message,
                ClientId = oidcOptions.ClientId,
                ValidatedIdToken = validatedIdToken,
            });

            logger.LogInformation("CookieOidcRefresher: Token response validated.");

            validateContext.ShouldRenew = true;
            validateContext.ReplacePrincipal(new ClaimsPrincipal(validationResult.ClaimsIdentity));

            var expiresIn = int.Parse(message.ExpiresIn, NumberStyles.Integer, CultureInfo.InvariantCulture);
            var newExpiresAt = now + TimeSpan.FromSeconds(expiresIn);

            logger.LogInformation("CookieOidcRefresher: New expires_at = {ExpiresAt}", newExpiresAt);

            validateContext.Properties.StoreTokens([
                new() { Name = "access_token", Value = message.AccessToken },
            new() { Name = "id_token", Value = message.IdToken },
            new() { Name = "refresh_token", Value = message.RefreshToken ?? refreshToken ?? string.Empty },
            new() { Name = "token_type", Value = message.TokenType },
            new() { Name = "expires_at", Value = newExpiresAt.ToString("o", CultureInfo.InvariantCulture) },
        ]);

            logger.LogInformation("CookieOidcRefresher: Tokens updated. Cookie will be renewed.");
            logger.LogInformation("CookieOidcRefresher: ValidateOrRefreshCookieAsync END");
        }
    }
}

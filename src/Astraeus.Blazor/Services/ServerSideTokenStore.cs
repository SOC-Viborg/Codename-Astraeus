using Duende.AccessTokenManagement;
using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace Astraeus.Blazor.Services
{
    public class ServerSideTokenStore(IMemoryCache cache) : IUserTokenStore
    {
        [Obsolete("Has been replaced with IMemoryCache")]
        private static readonly ConcurrentDictionary<string, TokenForParameters> _tokens = new();

        public Task<TokenResult<TokenForParameters>> GetTokenAsync(ClaimsPrincipal user, UserTokenRequestParameters? parameters = null,
            CancellationToken cancellationToken = default)
        {
            var sid = user.FindFirst("sid")?.Value ?? throw new InvalidOperationException("no sid claim");

            //if (_tokens.TryGetValue(sid, out var value))
            //{
            //    return Task.FromResult(TokenResult.Success(value));
            //}

            if (cache.TryGetValue(sid, out TokenForParameters? value))
            {
                if (value is not null)
                {
                    return Task.FromResult(TokenResult.Success(value));
                }
            }

            return Task.FromResult((TokenResult<TokenForParameters>)TokenResult.Failure("not found"));
        }

        public Task StoreTokenAsync(ClaimsPrincipal user, UserToken token, UserTokenRequestParameters? parameters = null, CancellationToken ct = default)
        {
            var sid = user.FindFirst("sid")?.Value ?? throw new InvalidOperationException("no sid claim");
            //_tokens[sub] = new TokenForParameters(token,
            //    token.RefreshToken == null
            //        ? null
            //        : new UserRefreshToken(token.RefreshToken.Value, token.DPoPJsonWebKey));

            var tokenForParameters = new TokenForParameters(token,
                token.RefreshToken == null
                    ? null
                    : new UserRefreshToken(token.RefreshToken.Value, token.DPoPJsonWebKey));

            cache.Set(sid, tokenForParameters, DateTime.UtcNow.AddDays(7));

            return Task.CompletedTask;
        }

        public Task ClearTokenAsync(ClaimsPrincipal user, UserTokenRequestParameters? parameters = null, CancellationToken ct = default)
        {
            var sid = user.FindFirst("sid")?.Value ?? throw new InvalidOperationException("no sid claim");

            //_tokens.TryRemove(sid, out _);
            cache.Remove(sid);
            return Task.CompletedTask;
        }
    }
}

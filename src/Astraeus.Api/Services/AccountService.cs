using Astraeus.Api.Models.Database;
using System.Security.Claims;

namespace Astraeus.Api.Services
{
    public class AccountService(IHttpContextAccessor httpContextAccessor)
    {
        public async Task<UserEntity> GetSignedInUser()
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity is null || !user.Identity.IsAuthenticated)
                throw new UnauthorizedAccessException("User is not authenticated.");

            var oidcSubject = (user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier))
                ?? throw new UnauthorizedAccessException("User does not have a valid OIDC subject.");
            
            var username = user.FindFirstValue("preferred_username")
                ?? user.FindFirstValue(ClaimTypes.Email)
                ?? "Unknown";

            var fullName = user.FindFirstValue("name") ?? "Unknown";

            return new UserEntity
            {
                OidcSubject = Guid.Parse(oidcSubject!),
                Username = username,
                FullName = fullName
            };
        }
    }
}

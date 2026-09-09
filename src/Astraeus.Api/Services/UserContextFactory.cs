using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using System.Security.Claims;

namespace Astraeus.Api.Services
{
    public sealed class UserContextFactory(IHttpContextAccessor httpContextAccessor, AppDbContext db)
    {
        public UserEntity Create()
        {
            var principal = httpContextAccessor.HttpContext?.User;

            if (principal?.Identity?.IsAuthenticated != true)
                throw new InvalidOperationException("User is not authenticated.");

            var externalId = (principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier))
                ?? throw new UnauthorizedAccessException("User does not have a valid OIDC subject.");

            var user = db.Users.FirstOrDefault(u => u.ExternalId == externalId)
                ?? throw new InvalidOperationException("User not found in database.");

            return user;
        }
    }
}

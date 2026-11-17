using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Astraeus.Api.Services
{
    public sealed class UserService
    {
        private readonly AppDbContext _db;

        public UserService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<UserEntity> UpsertUserAsync(ClaimsPrincipal principal, CancellationToken ct = default)
        {
            var externalId = (principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier))
                ?? throw new UnauthorizedAccessException("User does not have a valid OIDC subject.");

            var user = await _db.Users.FirstOrDefaultAsync(u => u.ExternalId == externalId, ct);

            if (user is null)
            {
                user = new UserEntity
                {
                    ExternalId = externalId,
                    DisplayName = principal.FindFirst("name")?.Value,
                    Email = principal.FindFirst(ClaimTypes.Email)?.Value ?? principal.FindFirst("email")?.Value
                };

                _db.Users.Add(user);
            }
            else
            {
                user.DisplayName = principal.FindFirst("name")?.Value;
                user.Email = principal.FindFirst(ClaimTypes.Email)?.Value ?? principal.FindFirst("email")?.Value;
            }

            await _db.SaveChangesAsync(ct);

            return user;
        }
    }
}

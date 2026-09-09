using Astraeus.Shared.Enums;

namespace Astraeus.Shared.Dtos.Responses
{
    public record PermissionResponse(Guid PermissionId, PermissionUserResponse User, ProjectPermissionType Permission);

    public record PermissionUserResponse(Guid UserId, string? Name);
}

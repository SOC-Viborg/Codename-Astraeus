using Astraeus.Shared.Enums;

namespace Astraeus.Shared.Dtos.Responses
{
    public class PermissionResponse(Guid permissionId, PermissionUserResponse user, ProjectPermissionType permission)
    {
        public Guid PermissionId { get; } = permissionId;
        public PermissionUserResponse User { get; } = user;
        public ProjectPermissionType Permission { get; set; } = permission;
    }

    public record PermissionUserResponse(Guid UserId, string? Name);
}

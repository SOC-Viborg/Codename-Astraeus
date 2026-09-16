namespace Astraeus.Shared.Enums
{
    public enum ProjectPermissionType
    {
        Read,
        Write,
        Admin
    }

    public static class ProjectPermissionTypeExtensions
    {
        public static IEnumerable<ProjectPermissionType> GetInheritedPermissions(this ProjectPermissionType permissionType)
        {
            return permissionType switch
            {
                ProjectPermissionType.Read => new[] { ProjectPermissionType.Read },
                ProjectPermissionType.Write => new[] { ProjectPermissionType.Read, ProjectPermissionType.Write },
                ProjectPermissionType.Admin => new[] { ProjectPermissionType.Read, ProjectPermissionType.Write, ProjectPermissionType.Admin },
                _ => throw new ArgumentOutOfRangeException(nameof(permissionType), permissionType, null)
            };
        }

        public static bool HasPermission(this ProjectPermissionType permissionType, ProjectPermissionType requiredPermission)
        {
            return permissionType.GetInheritedPermissions().Contains(requiredPermission);
        }
    }
}

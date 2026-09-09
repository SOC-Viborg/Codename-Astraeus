using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services
{
    public class PermissionService(PermissionRepository permissionRepository, ProjectRepository projectRepository, IUserContext userContext)
    {
        public async Task<List<PermissionResponse>> GetPermissionsAsync(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            await ValidateUserAccess(project);

            var permissions = await permissionRepository.GetPermissionsByProjectId(projectId);
            
            return permissions.Select(p => new PermissionResponse(
                p.Id,
                new PermissionUserResponse(
                    p.User.Id,
                    p.User.DisplayName),
                p.Permission))
                .ToList();
        }

        public async Task<PermissionResponse> SetPermissionType(Guid permissionId, ProjectPermissionType permissionType)
        {
            var permission = await permissionRepository.GetPermissionById(permissionId)
                ?? throw new KeyNotFoundException($"Permission with ID {permissionId} not found.");

            await ValidateUserAccess(permission.Project);

            permission.Permission = permissionType;
            await permissionRepository.UpdatePermission(permission);
            return new PermissionResponse(
                permission.Id,
                new PermissionUserResponse(
                    permission.User.Id,
                    permission.User.DisplayName),
                permission.Permission);
        }

        public async Task DeletePermission(Guid permissionId)
        {
            var permission = await permissionRepository.GetPermissionById(permissionId)
                ?? throw new KeyNotFoundException($"Permission with ID {permissionId} not found.");

            await ValidateUserAccess(permission.Project);

            await permissionRepository.DeletePermission(permission.Id);
        }

        private async Task ValidateUserAccess(ProjectEntity project)
        {
            if (project.OwnerId != userContext.UserId)
                throw new KeyNotFoundException($"Project with ID {project.Id} not found.");
        }
    }
}

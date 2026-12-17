using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using System.Security;

namespace Astraeus.Api.Services
{
    public class PermissionService(PermissionRepository permissionRepository, ProjectRepository projectRepository, IUserContext userContext, IHttpContextAccessor httpContextAccessor, IAuthorizationService authorizationService)
    {
        public async Task<List<PermissionResponse>> GetPermissionsAsync(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await GetUserPermissionTypeForProject(project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to view the permissions for this project.");

            var permissions = await permissionRepository.GetPermissionsByProjectId(projectId);
            
            return permissions.Select(p => new PermissionResponse(
                p.Id,
                new PermissionUserResponse(
                    p.User.Id,
                    p.User.DisplayName),
                p.Permission))
                .ToList();
        }

        public async Task<PermissionResponse> SetPermissionType(Guid permissionId, ProjectPermissionType newPermissionType)
        {
            var permission = await permissionRepository.GetPermissionById(permissionId)
                ?? throw new KeyNotFoundException($"Permission with ID {permissionId} not found.");

            //await ValidateUserAccess(permission.Project);
            var permissionType = await GetUserPermissionTypeForProject(permission.Project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to set the permission type for this project.");
            if (permission.UserId == userContext.UserId)
                throw new InvalidOperationException("You cannot change your own permission type for this project.");

            permission.Permission = newPermissionType;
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

            //await ValidateUserAccess(permission.Project);
            var permissionType = await GetUserPermissionTypeForProject(permission.Project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to delete this permission.");
            if (permission.UserId == userContext.UserId)
                throw new InvalidOperationException("You cannot delete your own permission for this project.");

            await permissionRepository.DeletePermission(permission.Id);
        }

        // Has access validation method to check if the user has access to the project
        public async Task<ProjectPermissionType?> GetUserPermissionTypeForProject(ProjectEntity project, Guid userId)
        {
            if (await HasAdminRoleAsync())
                return ProjectPermissionType.Admin;

            if (project.OwnerId == userId)
                return ProjectPermissionType.Admin;

            var permission = await permissionRepository.GetPermissionByProjectIdAndUserId(project.Id, userId);
            return permission?.Permission;
        }

        public async Task<bool> HasPermission(ProjectEntity project, Guid userId, ProjectPermissionType projectPermissionType)
        {
            var userPermission = await GetUserPermissionTypeForProject(project, userId);
            //if (userPermission == ProjectPermissionType.Admin) return true;
            //else if (projectPermissionType == ProjectPermissionType.Read)
            //    return userPermission == ProjectPermissionType.Read || userPermission == ProjectPermissionType.Write;
            //else return userPermission == projectPermissionType;
            return userPermission?.HasPermission(projectPermissionType) ?? false;
        }

        public async Task<bool> HasAdminRoleAsync()
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user is null)
            {
                return false;
            }

            var result = await authorizationService.AuthorizeAsync(user, "AdminOnly");
            return result.Succeeded;
        }

        //private async Task<bool> HasAdminRole()
        //{
        //    var user = httpContextAccessor.HttpContext?.User;
        //    if (user is not null)
        //    {
        //        //var adminGroups = configuration
        //        //.GetSection("Authorization:AdminGroups")
        //        //.Get<string[]>() ?? [];

        //        //services.AddAuthorizationBuilder()
        //        //    .AddPolicy("AdminOnly", policy =>
        //        //    {
        //        //        policy.RequireAuthenticatedUser();

        //        //        if (adminGroups.Length > 0)
        //        //            policy.RequireRole(adminGroups);
        //        //        else
        //        //            policy.RequireAssertion(_ => false);
        //        //    });

        //        // Check if the user has the "AdminOnly" policy
        //        // isInRole does not work with policies

        //    }


        //    return false;
        //}

        //private async Task ValidateUserAccess(ProjectEntity project)
        //{
        //    if (project.OwnerId != userContext.UserId)
        //        throw new KeyNotFoundException($"Project with ID {project.Id} not found.");
        //}
    }
}

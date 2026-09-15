using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class PermissionRepository(AppDbContext dbContext)
    {
        public async Task<ProjectPermissionEntity> AddPermission(ProjectPermissionEntity permission)
        {
            await dbContext.ProjectPermissions.AddAsync(permission);
            await dbContext.SaveChangesAsync();
            return permission;
        }

        public async Task<ProjectPermissionEntity?> GetPermissionById(Guid permissionId)
        {
            return await dbContext.ProjectPermissions
                .Include(p => p.Project)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == permissionId);
        }

        public async Task<List<ProjectPermissionEntity>> GetPermissionsByProjectId(Guid projectId)
        {
            return await dbContext.ProjectPermissions
                .Where(p => p.ProjectId == projectId)
                .Include(p => p.User)
                .ToListAsync();
        }

        public async Task<ProjectPermissionEntity?> GetPermissionByProjectIdAndUserId(Guid projectId, Guid userId)
        {
            return await dbContext.ProjectPermissions
                .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.UserId == userId);
        }

        public async Task UpdatePermission(ProjectPermissionEntity permission)
        {
            dbContext.ProjectPermissions.Update(permission);
            await dbContext.SaveChangesAsync();
        }

        public async Task DeletePermission(Guid permissionId)
        {
            var permission = await dbContext.ProjectPermissions.FindAsync(permissionId);
            if (permission != null)
            {
                dbContext.ProjectPermissions.Remove(permission);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}

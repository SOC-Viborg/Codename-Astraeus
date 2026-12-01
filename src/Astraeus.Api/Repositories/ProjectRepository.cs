using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class ProjectRepository(AppDbContext dbContext)
    {
        public async Task<ProjectEntity> AddProject(ProjectEntity project)
        {
            await dbContext.Projects.AddAsync(project);
            await dbContext.SaveChangesAsync();

            return project;
        }

        public async Task<bool> IsNameUnique(string name, Guid? ownerId)
        {
            return !await dbContext.Projects.AnyAsync(p => p.Name == name && p.OwnerId == ownerId);
        }

        public async Task<bool> IsCodeNameUnique(string codeName)
        {
            return !await dbContext.Projects.AnyAsync(p => p.CodeName == codeName);
        }

        public async Task<ProjectEntity?> GetProjectById(Guid projectId)
        {
            return await dbContext.Projects
                .Include(p => p.Databases)
                .ThenInclude(d => d.DbUser)
                .Include(p => p.Container)
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == projectId);
        }

        public async Task<ProjectEntity?> GetProjectByCodename(string codename)
        {
            return await dbContext.Projects
                .Include(p => p.Databases)
                .ThenInclude(d => d.DbUser)
                .Include(p => p.Container)
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.CodeName == codename);
        }

        public async Task<IEnumerable<ProjectEntity>> GetAllProjects()
        {
            return await dbContext.Projects.ToListAsync();
        }

        public async Task<IEnumerable<ProjectEntity>> GetProjectsByOwnerId(Guid ownerId)
        {
            return await dbContext.Projects
                .Where(p => p.OwnerId == ownerId)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectEntity>> GetProjectsByUserIdAndPermissions(Guid userId)
        {
            return await dbContext.Projects
                .Where(p => p.Permissions.Any(per => per.UserId == userId))
                .Include(p => p.Owner)
                .ToListAsync();
        }

        public async Task<ProjectEntity?> GetProjectWithOwner(Guid projectId)
        {
            return await dbContext.Projects
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == projectId);
        }

        public async Task UpdateProject(ProjectEntity project)
        {
            dbContext.Projects.Update(project);
            await dbContext.SaveChangesAsync();
        }

        //public async Task<int> FindRandomValidPort(int[]? reservedPorts = null)
        //{
        //    reservedPorts ??= [];
        //    var random = new Random();
        //    int port;
        //    do
        //    {
        //        port = random.Next(10240, 65535);
        //    } while (reservedPorts.Contains(port) || await dbContext.Projects.AnyAsync(p => p.ContainerPort == port));
        //    return port;
        //}

        public async Task DeleteProject(Guid projectId)
        {
            var project = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project != null)
            {
                dbContext.Projects.Remove(project);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}

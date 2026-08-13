using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class ProjectRepository(AppDbContext dbContext)
    {
        public async Task AddProject(ProjectEntity project)
        {
            await dbContext.Projects.AddAsync(project);
            await dbContext.SaveChangesAsync();
        }

        public async Task<ProjectEntity?> GetProjectById(Guid projectId)
        {
            return await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        }

        public async Task<IEnumerable<ProjectEntity>> GetAllProjects()
        {
            return await dbContext.Projects.ToListAsync();
        }

        public async Task UpdateProject(ProjectEntity project)
        {
            dbContext.Projects.Update(project);
            await dbContext.SaveChangesAsync();
        }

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

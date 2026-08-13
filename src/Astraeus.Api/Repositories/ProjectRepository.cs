using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;

namespace Astraeus.Api.Repositories
{
    public class ProjectRepository(AppDbContext dbContext)
    {
        public void AddProject(ProjectEntity project)
        {
            dbContext.Projects.Add(project);
            dbContext.SaveChanges();
        }

        public ProjectEntity? GetProjectById(Guid projectId)
        {
            return dbContext.Projects.FirstOrDefault(p => p.Id == projectId);
        }

        public IEnumerable<ProjectEntity> GetAllProjects()
        {
            return [.. dbContext.Projects];
        }

        public void UpdateProject(ProjectEntity project)
        {
            dbContext.Projects.Update(project);
            dbContext.SaveChanges();
        }

        public void DeleteProject(Guid projectId)
        {
            var project = dbContext.Projects.FirstOrDefault(p => p.Id == projectId);
            if (project != null)
            {
                dbContext.Projects.Remove(project);
                dbContext.SaveChanges();
            }
        }
    }
}

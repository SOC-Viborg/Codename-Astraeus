using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Shared.Dtos;

namespace Astraeus.Api.Services
{
    public class ProjectService(ProjectRepository projectRepository)
    {
        public async Task CreateProject(CreateProjectRequest request)
        {
            await projectRepository.AddProject(new ProjectEntity
            {
                Name = request.Name,
                Database = request.DatabaseVersion
            });
        }

        public async Task DeleteProject(DeleteProjectRequest request)
        {
            var project = await projectRepository.GetProjectById(request.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {request.ProjectId} not found.");
            if (project.Name != request.Name)
                throw new ArgumentException($"Project name does not match. Expected: {project.Name}, Provided: {request.Name}");

            await projectRepository.DeleteProject(request.ProjectId);
        }
    }
}

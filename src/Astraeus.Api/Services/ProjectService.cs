using Astraeus.Api.Models.Database;
using Astraeus.Api.Models.Encrypted;
using Astraeus.Api.Repositories;
using Astraeus.Shared.Dtos.Requests;

namespace Astraeus.Api.Services
{
    public class ProjectService(ProjectRepository projectRepository, DatabaseRepository databaseRepository)
    {
        public async Task CreateProject(CreateProjectRequest request)
        {
            if (!await projectRepository.IsNameUnique(request.Name, request.OwnerId))
                throw new ArgumentException($"Project name '{request.Name}' is already in use by the owner with ID {request.OwnerId}.");

            var project = await projectRepository.AddProject(new ProjectEntity
            {
                OwnerId = request.OwnerId,
                Name = request.Name,
                DatabaseVersion = request.DatabaseVersion,
                Data = DatabaseValues.GenerateRandom()
            });

            await databaseRepository.AddDatabase(new DatabaseEntity
            {
                ProjectId = project.Id,
                Name = "Default",
                Data = new DatabaseValues { Username = "admin", Password = "admin" }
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

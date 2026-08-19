using Astraeus.Api.Helpers;
using Astraeus.Api.Models.Database;
using Astraeus.Api.Models.Encrypted;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services
{
    public class ProjectService(ProjectRepository projectRepository, ContainerRepository containerRepository, DockerService docker, ContainerRequestQueue requestQueue)
    {
        public async Task<CreateProjectResponse> CreateProject(CreateProjectRequest request)
        {
            if (!await projectRepository.IsNameUnique(request.Name, request.OwnerId))
                throw new ArgumentException($"Project name '{request.Name}' is already in use by the owner with ID {request.OwnerId}.");

            var metadata = request.DatabaseVersion.GetMetadata();

            // Create the project
            var project = await projectRepository.AddProject(new ProjectEntity
            {
                OwnerId = request.OwnerId,
                Name = request.Name,
                Data = new DatabaseValues
                {
                    Username = metadata.UsernameEnvVar is null ? "root" : GeneratePassword(12),
                    Password = GeneratePassword(10)
                }
            });

            // Enqueue a request to create a Docker container for the project
            requestQueue.Enqueue(new QueueParameters
            {
                ProjectId = project.Id,
                Version = request.DatabaseVersion,
                DefaultDbname = "default", // This can be changed to a more meaningful name if needed
                DefaultUsername = "admin", // This can be changed to a more meaningful username if needed
                DefaultPassword = GeneratePassword(12),
                AdminUsername = project.Data.Username,
                AdminPassword = project.Data.Password
            });

            return new CreateProjectResponse(project.Id, project.Name);
        }

        public async Task DeleteProject(DeleteProjectRequest request, CancellationToken ct)
        {
            // 1. Fetch the project from the repository
            var project = await projectRepository.GetProjectById(request.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {request.ProjectId} not found.");

            if (project.Name != request.Name)
                throw new ArgumentException($"Project name does not match. Expected: {project.Name}, Provided: {request.Name}");

            // 2. Fetch the container entity associated with the project
            var container = await containerRepository.GetContainerByProjectIdAsync(request.ProjectId);

            if (container is not null && container.ContainerId is not null)
            {
                // 3. Stop the container and remove it along with its associated volume
                await docker.DeleteAsync(
                    projectId: request.ProjectId,
                    containerId: container.ContainerId,
                    ct: ct
                );
            }

            // 4. Delete the project in the database
            await projectRepository.DeleteProject(request.ProjectId);
        }

        public async Task<ProjectConnectionStringsResponse> GetProjectConnectionStrings(Guid projectId, Guid databaseId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            var database = project.Databases.FirstOrDefault(db => db.Id == databaseId)
                ?? throw new KeyNotFoundException($"Database with ID {databaseId} not found in project {projectId}.");

            var dbType = project.Container?.DatabaseVersion.GetMetadata().Type
                ?? throw new Exception("Invalid database type found.");

            var dbPort = project.Container?.Port
                ?? throw new InvalidOperationException("Container is not done configuring.");

            return ConnectionStringBuilder.Build(
                projectId: project.Id,
                type: dbType,
                host: "localhost",
                port: dbPort,
                username: database.DbUser.Data.Username,
                password: database.DbUser.Data.Password,
                databaseName: database.Name
            );
        }

        public async Task<ProjectEntity> GetDebugInfoAsync(Guid projectId)
        {
            return await projectRepository.GetProjectById(projectId);
        }

        private static string GeneratePassword(int length)
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

            var password = new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            return password;
        }
    }
}

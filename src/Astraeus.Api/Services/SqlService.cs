using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Database;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;

namespace Astraeus.Api.Services
{
    public class SqlService(ProjectRepository projectRepository, AccountService accountService, DatabaseInterpreterFactory interpreterFactory)
    {
        public async Task<IReadOnlyList<string>> GetTablesAsync(Guid projectId, Guid databaseId)
        {
            var (project, database, container) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTablesAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password);
        }

        public async Task<TableContentResult> GetTableContentWithStructureAsync(Guid projectId, Guid databaseId, string tableName)
        {
            var (project, database, container) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTableContentWithStructureAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName);
        }

        private async Task<(ProjectEntity, DatabaseEntity, ContainerEntity)> FindProjectAsync(Guid projectId, Guid databaseId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            await ValidateUserAccess(project);

            var database = project.Databases.FirstOrDefault(d => d.Id == databaseId)
                ?? throw new KeyNotFoundException($"Database with ID {databaseId} not found in project {projectId}.");

            var container = project.Container;
            if (container is null || container.ContainerId is null || container.Port is null)
                throw new InvalidOperationException("Container is not done configuring.");

            return (project, database, container);
        }

        private async Task ValidateUserAccess(ProjectEntity project)
        {
            var signedInUser = await accountService.GetSignedInUser();
            if (project.OwnerIdOld != signedInUser.ExternalId)
                throw new KeyNotFoundException($"Project with ID {project.Id} not found.");
        }
    }
}

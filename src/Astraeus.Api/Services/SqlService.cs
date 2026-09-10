using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Database;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services
{
    public class SqlService(PermissionService permissionService, ProjectRepository projectRepository, IUserContext userContext, DatabaseInterpreterFactory interpreterFactory)
    {
        public async Task<IReadOnlyList<string>> GetTablesAsync(Guid projectId, Guid databaseId)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTablesAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password);
        }

        public async Task<TableContentResult> GetTableContentWithStructureAsync(Guid projectId, Guid databaseId, string tableName)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTableContentWithStructureAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName);
        }

        private async Task<(ProjectEntity, DatabaseEntity, ContainerEntity, ProjectPermissionType)> FindProjectAsync(Guid projectId, Guid databaseId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            var database = project.Databases.FirstOrDefault(d => d.Id == databaseId)
                ?? throw new KeyNotFoundException($"Database with ID {databaseId} not found in project {projectId}.");

            var container = project.Container;
            if (container is null || container.ContainerId is null || container.Port is null)
                throw new InvalidOperationException("Container is not done configuring.");

            return (project, database, container, permissionType);
        }

        //private async Task ValidateUserAccess(ProjectEntity project)
        //{
        //    if (project.OwnerId != userContext.UserId)
        //        throw new KeyNotFoundException($"Project with ID {project.Id} not found.");
        //}
    }
}

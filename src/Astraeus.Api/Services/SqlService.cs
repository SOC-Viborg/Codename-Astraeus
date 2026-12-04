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

        public async Task<TableContentResultOld> GetTableContentWithStructureAsync(Guid projectId, Guid databaseId, string tableName)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTableContentWithStructureAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName);
        }

        public async Task<TableStructureResult> GetTableStructureAsync(Guid projectId, Guid databaseId, string tableName)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);

            return await interpreter.GetTableStructureAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName);
        }

        public async Task<int> GetTableCountAsync(Guid projectId, Guid databaseId, string tableName, string? filterSql)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);
            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            return await interpreter.GetTableCountAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName, filterSql);
        }

        public async Task<TableContentResult> GetTableContentAsync(Guid projectId, Guid databaseId, string tableName, string? filterSql, int? skip, int? take)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(projectId, databaseId);
            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            return await interpreter.GetTableContentAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, tableName, filterSql, skip, take);
        }

        public async Task UpdateTableRowEntryAsync(TableRowEntryUpdateRequest request)
        {
            var (project, database, container, permissionType) = await FindProjectAsync(request.ProjectId, request.DatabaseId);
            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            await interpreter.UpdateTableRowEntryAsync((int)container.Port!, database.Name, project.Data.Username, project.Data.Password, request);
        }

        private async Task<(ProjectEntity, DatabaseEntity, ContainerEntity, ProjectPermissionType)> FindProjectAsync(Guid projectId, Guid databaseId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            var database = project.Databases.FirstOrDefault(d => d.Id == databaseId)
                ?? throw new KeyNotFoundException($"Database with ID {databaseId} not found in project {projectId}.");

            var container = project.Container;
            if (container is null || container.ContainerId is null || container.Port is null)
                throw new InvalidOperationException("Container is not done configuring.");

            return (project, database, container, permissionType);
        }
    }
}

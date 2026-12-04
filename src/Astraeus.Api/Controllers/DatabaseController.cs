using Astraeus.Api.Services;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("[controller]")]
    public class DatabaseController(SqlService sqlService, DatabaseService databaseService) : ControllerBase
    {
        [HttpPost("CreateUser")]
        public async Task<ActionResult> CreateUser(DatabaseUserCreateRequest request, CancellationToken ct)
        {
            await databaseService.CreateUserAsync(request, ct);
            return Ok();
        }

        [HttpGet("{projectId}/Users")]
        public async Task<ActionResult<IReadOnlyList<DbUserResponse>>> GetDatabaseUsers(Guid projectId)
        {
            var dbUsers = await databaseService.GetDatabaseUsersForProject(projectId);
            return Ok(dbUsers);
        }

        [HttpDelete("RemoveUser")]
        public async Task<ActionResult> RemoveUser(DatabaseUserRemoveRequest request, CancellationToken ct)
        {
            await databaseService.RemoveUserAsync(request, ct);
            return Ok();
        }

        [HttpPost("CreateDatabase")]
        public async Task<ActionResult> CreateDatabase(DatabaseCreateRequest request, CancellationToken ct)
        {
            await databaseService.CreateDatabaseAsync(request, ct);
            return Ok();
        }

        [HttpGet("{projectId}/Databases")]
        public async Task<ActionResult<IReadOnlyList<DatabaseResponse>>> GetDatabases(Guid projectId)
        {
            var databases = await databaseService.GetDatabasesForProject(projectId);
            return Ok(databases);
        }

        [HttpDelete("RemoveDatabase")]
        public async Task<ActionResult> RemoveDatabase(DatabaseRemoveRequest request, CancellationToken ct)
        {
            await databaseService.RemoveDatabaseAsync(request, ct);
            return Ok();
        }

        [HttpGet("{projectId}/{databaseId}")]
        public async Task<ActionResult<IReadOnlyList<string>>> GetTables(Guid projectId, Guid databaseId)
        {
            var tables = await sqlService.GetTablesAsync(projectId, databaseId);
            
            return Ok(tables);
        }

        [HttpGet("{projectId}/{databaseId}/Table/{tableName}")]
        public async Task<ActionResult<TableContentResultOld>> GetTableContentWithStructure(Guid projectId, Guid databaseId, string tableName)
        {
            var result = await sqlService.GetTableContentWithStructureAsync(projectId, databaseId, tableName);

            return Ok(result);
        }

        [HttpGet("{projectId}/{databaseId}/{tableName}/Structure")]
        public async Task<ActionResult<TableStructureResult>> GetTableStructure(Guid projectId, Guid databaseId, string tableName)
        {
            var result = await sqlService.GetTableStructureAsync(projectId, databaseId, tableName);

            return Ok(result);
        }

        [HttpPost("{projectId}/{databaseId}/{tableName}/Count")]
        public async Task<ActionResult<int>> GetTableCount(Guid projectId, Guid databaseId, string tableName, [FromBody] TableFilterRequest filterRequest)
        {
            var count = await sqlService.GetTableCountAsync(projectId, databaseId, tableName, filterRequest.FilterSql);

            return Ok(count);
        }

        [HttpPost("{projectId}/{databaseId}/{tableName}/Content")]
        public async Task<ActionResult<TableContentResult>> GetTableContent(Guid projectId, Guid databaseId, string tableName, [FromBody] TableFilterRequest filterRequest)
        {
            var result = await sqlService.GetTableContentAsync(projectId, databaseId, tableName, filterRequest.FilterSql, filterRequest.Skip, filterRequest.Take);

            return Ok(result);
        }

        [HttpPost("UpdateRowEntry")]
        public async Task<ActionResult> UpdateTableRowEntry(TableRowEntryUpdateRequest request)
        {
            await sqlService.UpdateTableRowEntryAsync(request);

            return Ok();
        }
    }
}

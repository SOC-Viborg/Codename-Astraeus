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
        public async Task<ActionResult<TableContentResult>> GetTableContentWithStructure(Guid projectId, Guid databaseId, string tableName)
        {
            var result = await sqlService.GetTableContentWithStructureAsync(projectId, databaseId, tableName);

            return Ok(result);
        }
    }
}

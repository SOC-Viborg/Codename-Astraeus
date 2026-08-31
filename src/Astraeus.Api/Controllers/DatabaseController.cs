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
    public class DatabaseController(SqlService sqlService) : ControllerBase
    {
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

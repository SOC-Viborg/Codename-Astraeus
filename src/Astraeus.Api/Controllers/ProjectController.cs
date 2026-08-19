using Astraeus.Api.Services;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Docker.DotNet.Models;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ProjectController(ProjectService projectService) : ControllerBase
    {
        [HttpPost("Create")]
        public async Task<ActionResult<CreateProjectResponse>> CreateProject(CreateProjectRequest request)
        {
            var response = await projectService.CreateProject(request);
            return Ok(response);
        }

        [HttpDelete("Delete")]
        public async Task<ActionResult> DeleteProject(DeleteProjectRequest request, CancellationToken ct)
        {
            await projectService.DeleteProject(request, ct);
            return Ok();
        }

        [HttpGet("{projectId}/ConnectionStrings/{databaseId}")]
        public async Task<ActionResult<ProjectConnectionStringsResponse>> GetProjectConnectionStrings(Guid projectId, Guid databaseId)
        {
            var info = await projectService.GetProjectConnectionStrings(projectId, databaseId);
            return Ok(info);
        }

        [HttpGet("GetDebugInfo")]
        public async Task<ActionResult> GetDebugInfoAsync(Guid projectId)
        {
            var info = await projectService.GetDebugInfoAsync(projectId);
            return Ok(new
            {
                ProjectId = projectId,
                Name = info.Name,
                AdminUsername = info.Data.Username,
                AdminPassword = info.Data.Password,
                Databases = info.Databases.Select(db => new
                {
                    db.Id,
                    db.Name,
                    db.DbUser.Data.Username,
                    db.DbUser.Data.Password,
                    ConnectionString = $"Host=localhost;Port={info.Container?.Port};Username={db.DbUser.Data.Username};Password={db.DbUser.Data.Password};Database={db.Name}"
                }),
                Container = new
                {
                    info.Container?.ContainerId,
                    info.Container?.DatabaseVersion,
                    info.Container?.State,
                    info.Container?.Port,
                }
            });
        }
    }
}

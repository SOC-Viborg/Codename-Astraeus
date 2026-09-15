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
    public class ProjectController(ProjectService projectService) : ControllerBase
    {
        [HttpPost("Create")]
        public async Task<ActionResult<CreateProjectResponse>> CreateProject(CreateProjectRequest request)
        {
            var response = await projectService.CreateProject(request);
            return Ok(response);
        }

        [HttpGet("MyProjects")]
        public async Task<ActionResult<List<ProjectResponse>>> GetMyProjects()
        {
            var projects = await projectService.GetMyProjects();
            return Ok(projects);
        }

        [HttpGet("SharedProjects")]
        public async Task<ActionResult<List<ProjectResponse>>> GetProjectsWithAccess()
        {
            var projects = await projectService.GetProjectsWithAccess();
            return Ok(projects);
        }

        [HttpGet("{projectId}")]
        public async Task<ActionResult<ProjectResponse>> GetProjectByIdOrCodename(string projectId)
        {
            var project = await projectService.GetProjectByIdOrCodename(projectId);
            return Ok(project);
        }

        [HttpGet("{projectId}/Databases")]
        public async Task<ActionResult<List<DatabaseResponse>>> GetProjectDatabases(Guid projectId)
        {
            var databases = await projectService.GetProjectDatabases(projectId);
            return Ok(databases);
        }

        [HttpGet("{projectId}/DbUsers")]
        public async Task<ActionResult<List<DbUserResponse>>> GetProjectDbUsers(Guid projectId)
        {
            var dbUsers = await projectService.GetProjectDbUsers(projectId);
            return Ok(dbUsers);
        }

        [HttpGet("{projectId}/ConnectionStrings/{databaseId}")]
        public async Task<ActionResult<ConnectionStringsResponse>> GetProjectConnectionStrings(Guid projectId, Guid databaseId)
        {
            var info = await projectService.GetProjectConnectionStrings(projectId, databaseId);
            return Ok(info);
        }

        [HttpGet("{projectId}/ContainerStatus")]
        public async Task<ActionResult<ContainerStatusResponse>> GetProjectContainerStatus(Guid projectId)
        {
            var status = await projectService.GetProjectContainerStatus(projectId);
            return Ok(status);
        }

        [HttpDelete("Delete")]
        public async Task<ActionResult<DeleteProjectResponse>> DeleteProject(DeleteProjectRequest request, CancellationToken ct)
        {
            await projectService.DeleteProject(request, ct);
            return Ok(new DeleteProjectResponse());
        }

        //[HttpGet("MeTest")]
        //public async Task<ActionResult> MeTest()
        //{
        //    var user = await accountService.GetSignedInUser();
        //    return Ok(user);
        //}

        //[HttpGet("GetDebugInfo")]
        //public async Task<ActionResult> GetDebugInfoAsync(Guid projectId)
        //{
        //    var info = await projectService.GetDebugInfoAsync(projectId);
        //    if (info == null)
        //        return BadRequest();

        //    return Ok(new
        //    {
        //        ProjectId = projectId,
        //        Name = info.Name,
        //        AdminUsername = info.Data.Username,
        //        AdminPassword = info.Data.Password,
        //        Databases = info.Databases.Select(db => new
        //        {
        //            db.Id,
        //            db.Name,
        //            db.DbUser.Data.Username,
        //            db.DbUser.Data.Password,
        //            ConnectionString = $"Host=localhost;Port={info.Container?.Port};Username={db.DbUser.Data.Username};Password={db.DbUser.Data.Password};Database={db.Name}"
        //        }),
        //        Container = new
        //        {
        //            info.Container?.ContainerId,
        //            info.Container?.DatabaseVersion,
        //            info.Container?.State,
        //            info.Container?.Port,
        //        }
        //    });
        //}
    }
}

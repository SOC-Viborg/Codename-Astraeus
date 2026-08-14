using Astraeus.Api.Services;
using Astraeus.Shared.Dtos.Requests;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ProjectController(ProjectService projectService) : ControllerBase
    {
        [HttpPost("Create")]
        public async Task<ActionResult> CreateProject(CreateProjectRequest request)
        {
            await projectService.CreateProject(request);
            return Ok();
        }

        [HttpDelete("Delete")]
        public async Task<ActionResult> DeleteProject(DeleteProjectRequest request)
        {
            await projectService.DeleteProject(request);
            return Ok();
        }


    }
}

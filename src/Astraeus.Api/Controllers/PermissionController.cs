using Astraeus.Api.Services;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("[controller]")]
    public class PermissionController(PermissionService permissionService) : ControllerBase
    {
        [HttpGet("{projectId}")]
        public async Task<ActionResult<List<PermissionResponse>>> GetPermissions(Guid projectId)
        {
            var permissions = await permissionService.GetPermissionsAsync(projectId);
            return Ok(permissions);
        }

        [HttpPost("{permissionId}/SetPermission")]
        public async Task<ActionResult<PermissionResponse>> SetPermissionType(Guid permissionId, PermissionRequest request)
        {
            var permission = await permissionService.SetPermissionType(permissionId, request.PermissionType);
            return Ok(permission);
        }

        [HttpDelete("{permissionId}/Delete")]
        public async Task<ActionResult> DeletePermission(Guid permissionId)
        {
            await permissionService.DeletePermission(permissionId);
            return NoContent();
        }
    }
}

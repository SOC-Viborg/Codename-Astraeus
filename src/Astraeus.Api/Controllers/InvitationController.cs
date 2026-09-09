using Astraeus.Api.Services;
using Astraeus.Shared.Dtos.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Astraeus.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("[controller]")]
    public class InvitationController(InvitationService invitationService) : ControllerBase
    {
        [HttpPost("{projectId}/Invite")]
        public async Task<ActionResult<InvitationResponse>> Invite(Guid projectId)
        {
            var invitation = await invitationService.CreateInvitationAsync(projectId);
            return Ok(invitation);
        }

        [HttpPost("Accept/{token}")]
        public async Task<ActionResult<AcceptInvitationResponse>> Accept(string token)
        {
            var response = await invitationService.AcceptInvitationAsync(token);
            return Ok(response);
        }

        [HttpGet("{projectId}")]
        public async Task<ActionResult<List<InvitationResponse>>> GetInvitations(Guid projectId)
        {
            var invitations = await invitationService.GetInvitationsByProjectIdAsync(projectId);
            return Ok(invitations);
        }

        [HttpDelete("{InvitationId}")]
        public async Task<ActionResult> DeleteInvitation(Guid InvitationId)
        {
            await invitationService.DeleteInvitationAsync(InvitationId);
            return NoContent();
        }
    }
}

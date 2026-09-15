using Astraeus.Api.Models.Database;
using Astraeus.Api.Repositories;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services
{
    public class InvitationService(PermissionService permissionService, InvitationRepository invitationRepository, ProjectRepository projectRepository, PermissionRepository permissionRepository, IUserContext userContext)
    {
        public async Task<InvitationResponse> CreateInvitationAsync(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");
            
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to create invitations for this project.");

            var token = Guid.NewGuid().ToString("N").ToLowerInvariant();

            var invitation = new InvitationEntity
            {
                ProjectId = projectId,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                InvitedByUserId = userContext.UserId
            };

            await invitationRepository.AddInvitation(invitation);

            return new InvitationResponse(invitation.Id, invitation.Token, invitation.ExpiresAt);
        }

        public async Task<AcceptInvitationResponse> AcceptInvitationAsync(string token)
        {
            var invitation = await invitationRepository.GetInvitationByToken(token)
                ?? throw new InvalidOperationException("Invalid invitation token.");
            
            if (invitation.Project.OwnerId == userContext.UserId)
                throw new InvalidOperationException("You cannot accept an invitation to your own project.");

            if (await permissionRepository.GetPermissionByProjectIdAndUserId(invitation.ProjectId, userContext.UserId) != null)
                throw new InvalidOperationException("You already have access to this project.");

            if (invitation.ExpiresAt < DateTime.UtcNow)
                throw new InvalidOperationException("Invitation has expired.");

            var permission = new ProjectPermissionEntity
            {
                ProjectId = invitation.ProjectId,
                UserId = userContext.UserId,
                Permission = ProjectPermissionType.Read
            };

            await permissionRepository.AddPermission(permission);

            await invitationRepository.DeleteInvitation(invitation.Id);

            return new AcceptInvitationResponse(invitation.ProjectId, invitation.Project.CodeName);
        }

        public async Task<List<InvitationResponse>> GetInvitationsByProjectIdAsync(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to view invitations for this project.");

            var invitations = await invitationRepository.GetInvitationsByProjectId(projectId);
            return invitations.Select(i => new InvitationResponse(i.Id, i.Token, i.ExpiresAt)).ToList();
        }

        public async Task DeleteInvitationAsync(Guid invitationId)
        {
            var invitation = await invitationRepository.GetInvitationById(invitationId)
                ?? throw new KeyNotFoundException($"Invitation with ID {invitationId} not found.");

            var permissionType = await permissionService.GetUserPermissionTypeForProject(invitation.Project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to delete this invitation.");

            await invitationRepository.DeleteInvitation(invitation.Id);
        }
    }
}

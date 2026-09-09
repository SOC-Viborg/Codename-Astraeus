using Astraeus.Api.Data;
using Astraeus.Api.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace Astraeus.Api.Repositories
{
    public class InvitationRepository(AppDbContext dbContext)
    {
        public async Task<InvitationEntity> AddInvitation(InvitationEntity invitation)
        {
            await dbContext.Invitations.AddAsync(invitation);
            await dbContext.SaveChangesAsync();

            return invitation;
        }

        public async Task<InvitationEntity?> GetInvitationById(Guid invitationId)
        {
            return await dbContext.Invitations
                .Include(i => i.Project)
                .FirstOrDefaultAsync(i => i.Id == invitationId);
        }

        public async Task<InvitationEntity?> GetInvitationByToken(string token)
        {
            return await dbContext.Invitations
                .Include(i => i.Project)
                .FirstOrDefaultAsync(i => i.Token == token);
        }

        public async Task<List<InvitationEntity>> GetInvitationsByProjectId(Guid projectId)
        {
            return await dbContext.Invitations
                .Where(i => i.ProjectId == projectId)
                .ToListAsync();
        }

        public async Task DeleteInvitation(Guid invitationId)
        {
            var invitation = await dbContext.Invitations.FindAsync(invitationId);
            if (invitation != null)
            {
                dbContext.Invitations.Remove(invitation);
                await dbContext.SaveChangesAsync();
            }
        }
    }
}

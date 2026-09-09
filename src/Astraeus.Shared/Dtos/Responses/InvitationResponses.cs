namespace Astraeus.Shared.Dtos.Responses
{
    public record InvitationResponse(Guid invitationId, string Token, DateTime ExpiresAt);
    public record AcceptInvitationResponse(Guid ProjectId, string CodeName);
}

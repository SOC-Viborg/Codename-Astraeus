namespace Astraeus.Shared.Dtos.Responses
{
    public record InvitationResponse(Guid InvitationId, string Token, DateTime ExpiresAt);
    public record AcceptInvitationResponse(Guid ProjectId, string CodeName);
}

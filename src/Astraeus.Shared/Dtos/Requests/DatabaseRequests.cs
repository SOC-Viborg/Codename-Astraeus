namespace Astraeus.Shared.Dtos.Requests
{
    public sealed record DatabaseUserCreateRequest(Guid ProjectId, string Username);
    public sealed record DatabaseUserRemoveRequest(Guid UserId);
    public sealed record DatabaseCreateRequest(Guid ProjectId, Guid OwnerId, string Name);
    public sealed record DatabaseRemoveRequest(Guid DatabaseId);
    public sealed record DatabaseRequest(Guid ProjectId, Guid DatabaseId, string TableName);
}

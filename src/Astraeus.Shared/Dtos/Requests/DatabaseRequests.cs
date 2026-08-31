namespace Astraeus.Shared.Dtos.Requests
{
    public sealed record DatabaseRequest(Guid ProjectId, Guid DatabaseId, string TableName);
}

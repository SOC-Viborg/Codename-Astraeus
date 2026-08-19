using Astraeus.Shared.Enums;

namespace Astraeus.Shared.Dtos.Requests
{
    public record CreateProjectRequest(string Name, DatabaseVersion DatabaseVersion);
    public record DeleteProjectRequest(Guid ProjectId, string Name);
}

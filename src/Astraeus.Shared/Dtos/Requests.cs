using Astraeus.Shared.Enums;

namespace Astraeus.Shared.Dtos
{
    public record CreateProjectRequest(string Name, DatabaseVersion DatabaseVersion);
    public record DeleteProjectRequest(Guid ProjectId, string Name);
}

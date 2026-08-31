using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations;

namespace Astraeus.Shared.Dtos.Requests
{
    public class CreateProjectRequest
    {
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = string.Empty;

        [DeniedValues(DatabaseVersion.Unknown, ErrorMessage = "Database version can not be unknown")]
        public DatabaseVersion DatabaseVersion { get; set; }
    }

    public record DeleteProjectRequest(Guid ProjectId, string Name);
}

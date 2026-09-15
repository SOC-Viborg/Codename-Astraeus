using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations;

namespace Astraeus.Shared.Dtos.Requests
{
    public class CreateProjectRequest
    {
        [Required(ErrorMessage = "Name is required")]
        [MinLength(3, ErrorMessage = "Name must be at least 3 characters long")]
        [MaxLength(30, ErrorMessage = "Name can not be longer than 30 characters")]
        public string Name { get; set; } = string.Empty;

        [DeniedValues(DatabaseVersion.Unknown, ErrorMessage = "Database version can not be unknown")]
        public DatabaseVersion DatabaseVersion { get; set; } = DatabaseVersion.Postgres16;
    }

    public record DeleteProjectRequest(Guid ProjectId, string Name);
}

using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations;

namespace Astraeus.Shared.Dtos.Requests
{
    public class CreateProjectRequest
    {
        [Required(ErrorMessage = "Name is required")]
        [RegularExpression(@"^[A-Za-z0-9]+(?: [A-Za-z0-9]+)*$", ErrorMessage = "Name can only contain letters and numbers.")]
        [StringLength(30, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 30 characters.")]
        public string Name { get; set; } = string.Empty;

        [DeniedValues(DatabaseVersion.Unknown, ErrorMessage = "Database version can not be unknown")]
        public DatabaseVersion DatabaseVersion { get; set; } = DatabaseVersion.Postgres16;
    }

    public record DeleteProjectRequest(Guid ProjectId, string Name);
}

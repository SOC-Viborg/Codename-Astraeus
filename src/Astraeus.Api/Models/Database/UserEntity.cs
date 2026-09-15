using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class UserEntity : BaseEntity
    {
        public string ExternalId { get; set; } = default!;
        public string? DisplayName { get; set; }
        public string? Email { get; set; }

        [NotMapped]
        public List<ProjectEntity> OwnedProjects { get; set; } = new();

        [NotMapped]
        public List<ProjectPermissionEntity> Permissions { get; set; } = new();
    }
}

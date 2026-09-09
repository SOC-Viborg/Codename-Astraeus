using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class ProjectPermissionEntity : BaseEntity
    {
        public Guid ProjectId { get; set; }

        [NotMapped]
        public ProjectEntity Project { get; set; } = default!;

        public Guid UserId { get; set; }

        [NotMapped]
        public UserEntity User { get; set; } = default!;

        public ProjectPermissionType Permission { get; set; }
    }
}

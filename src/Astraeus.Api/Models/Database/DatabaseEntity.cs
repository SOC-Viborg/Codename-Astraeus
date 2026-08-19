using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class DatabaseEntity : BaseEntity
    {
        public required string Name { get; set; }
        public required Guid ProjectId { get; set; }
        public required Guid DbUserId { get; set; }

        // Navigation properties
        [NotMapped]
        public ProjectEntity Project { get; set; } = default!;

        [NotMapped]
        public DbUserEntity DbUser { get; set; } = default!;
    }
}

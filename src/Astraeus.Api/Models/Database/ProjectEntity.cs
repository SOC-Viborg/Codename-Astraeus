using Astraeus.Shared.Enums;

namespace Astraeus.Api.Models.Database
{
    public class ProjectEntity : BaseEntity
    {
        public required string Name { get; set; }
        public required DatabaseVersion Database { get; set; }
        public string? ContainerId { get; set; }

        // Navigation properties
        public ICollection<DatabaseEntity> Databases { get; set; } = [];
    }
}

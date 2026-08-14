using Astraeus.Api.Models.Encrypted;
using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class ProjectEntity : EncryptedDataEntity<DatabaseValues>
    {
        public Guid? OwnerId { get; set; }
        public required string Name { get; set; }
        public required DatabaseVersion DatabaseVersion { get; set; }
        public string? ContainerId { get; set; }
        //public required int ContainerPort { get; set; } // Might not be needed if docker will handle port assignment.

        // Navigation properties
        [NotMapped]
        public ICollection<DatabaseEntity> Databases { get; set; } = [];
    }
}

using Astraeus.Api.Models.Encrypted;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class ProjectEntity : EncryptedDataEntity<DatabaseValues>
    {
        public string? OwnerId { get; set; }
        public required string Name { get; set; }
        public required string CodeName { get; set; }

        // Navigation properties
        [NotMapped]
        public ICollection<DatabaseEntity> Databases { get; set; } = [];

        [NotMapped]
        public ContainerEntity? Container { get; set; }
    }
}

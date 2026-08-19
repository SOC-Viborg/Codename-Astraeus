using Astraeus.Api.Models.Encrypted;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class DbUserEntity : EncryptedDataEntity<DatabaseValues>
    {
        public required string Name { get; set; }
        public required Guid ProjectId { get; set; }

        // Navigation properties
        [NotMapped]
        public ProjectEntity Project { get; set; } = default!;

        [NotMapped]
        public List<DatabaseEntity> Databases { get; set; }
    }
}

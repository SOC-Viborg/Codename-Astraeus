using Astraeus.Api.Models.DataValue;

namespace Astraeus.Api.Models.Database
{
    public class DatabaseEntity : EncryptedDataEntity<DatabaseValues>
    {
        public required string Name { get; set; }
        public required Guid ProjectId { get; set; }

        // Navigation properties
        public ProjectEntity Project { get; set; } = default!;
    }
}

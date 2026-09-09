using Astraeus.Api.Models.Encrypted;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class ProjectEntity : EncryptedDataEntity<DatabaseValues>
    {
        public Guid? OwnerId { get; set; }
        public required string Name { get; set; }
        public required string CodeName { get; set; }

        // Navigation properties
        [NotMapped]
        public ICollection<DatabaseEntity> Databases { get; set; } = [];

        [NotMapped]
        public ContainerEntity? Container { get; set; }

        [NotMapped]
        public UserEntity? Owner { get; set; }

        [NotMapped]
        public List<InvitationEntity> Invitations { get; set; } = new();

        [NotMapped]
        public List<ProjectPermissionEntity> Permissions { get; set; } = new();
    }
}

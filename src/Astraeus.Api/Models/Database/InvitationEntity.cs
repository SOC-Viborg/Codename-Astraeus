using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class InvitationEntity : BaseEntity
    {
        public Guid ProjectId { get; set; }

        [NotMapped]
        public ProjectEntity Project { get; set; } = default!;

        public string Token { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }

        public Guid InvitedByUserId { get; set; }

        [NotMapped]
        public UserEntity InvitedByUser { get; set; } = default!;
    }
}

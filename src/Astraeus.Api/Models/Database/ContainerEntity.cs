using Astraeus.Shared.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Astraeus.Api.Models.Database
{
    public class ContainerEntity : BaseEntity
    {
        public Guid ProjectId { get; set; }
        public required DatabaseVersion DatabaseVersion { get; set; }
        public ContainerState State { get; set; } = ContainerState.Pending;
        public string? Message { get; set; }
        public string? ContainerId { get; set; }
        public int? Port { get; set; }
        public int OrchistrationVersion { get; set; } = 1;
        public double VolumeSizeMb { get; set; } = 0;

        // Navigation property to the related ProjectEntity
        [NotMapped]
        public ProjectEntity Project { get; set; }
    }
}

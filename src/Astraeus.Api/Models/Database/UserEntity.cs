namespace Astraeus.Api.Models.Database
{
    public class UserEntity : BaseEntity
    {
        public string ExternalId { get; set; } = default!;
        public string? DisplayName { get; set; }
        public string? Email { get; set; }

        public List<ProjectEntity> OwnedProjects { get; set; } = new();
        //public List<ProjectPermission> Permissions { get; set; } = new();
    }
}

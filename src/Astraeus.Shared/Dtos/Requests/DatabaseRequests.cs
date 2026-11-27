using System.ComponentModel.DataAnnotations;

namespace Astraeus.Shared.Dtos.Requests
{
    public class DatabaseUserCreateRequest
    {
        [Required(ErrorMessage = "ProjectId is required.")]
        public Guid ProjectId { get; set; }

        [Required(ErrorMessage = "Username is required.")]
        [RegularExpression(@"^[a-z0-9_]+$", ErrorMessage = "Username can only contain lowercase letters, numbers, and underscores.")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 20 characters.")]
        public string Username { get; set; } = string.Empty;
    }

    public class DatabaseCreateRequest
    {
        [Required(ErrorMessage = "ProjectId is required.")]
        public Guid ProjectId { get; set; }

        [Required(ErrorMessage = "OwnerId is required.")]
        public Guid OwnerId { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        [RegularExpression(@"^[a-z0-9_]+$", ErrorMessage = "Name can only contain lowercase letters, numbers, and underscores.")]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 20 characters.")]
        public string Name { get; set; } = string.Empty;
    }

    public sealed record DatabaseUserRemoveRequest(Guid UserId);
    public sealed record DatabaseRemoveRequest(Guid DatabaseId);
    public sealed record DatabaseRequest(Guid ProjectId, Guid DatabaseId, string TableName);

    // public sealed record TableFilterRequest(string? FilterSql, int? Skip, int? Take);
    public class TableFilterRequest
    {
        public string? FilterSql { get; set; }
        public int? Skip { get; set; }
        public int? Take { get; set; }
    }
}

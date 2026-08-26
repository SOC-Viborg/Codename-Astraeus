namespace Astraeus.Api.Models.Database
{
    public class UserEntity /* : BaseEntity*/
    {
        public required string OidcSubject { get; set; }
        public required string Username { get; set; }
        public required string FullName { get; set; }
    }
}

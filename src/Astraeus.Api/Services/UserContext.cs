using Astraeus.Api.Models.Database;

namespace Astraeus.Api.Services
{
    public interface IUserContext
    {
        UserEntity User { get; }
        Guid UserId { get; }
        string ExternalId { get; }
    }

    public sealed class UserContext(UserContextFactory factory) : IUserContext
    {
        private UserEntity? _cachedUser;

        public UserEntity User => _cachedUser ??= factory.Create();
        public Guid UserId => User.Id;
        public string ExternalId => User.ExternalId;
    }
}

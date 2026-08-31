namespace Astraeus.Shared.Dtos.Responses
{
    public sealed class ConnectionStringData
    {
        public required string Name { get; init; }
        public required string ConnectionString { get; init; }
        public required string Example { get; init; }
    }

    public sealed class ConnectionStringLanguage
    {
        public required string Name { get; init; }
        public required List<ConnectionStringData> ConnectionStrings { get; init; }
    }

    public sealed class ConnectionStringsResponse
    {
        public required Guid ProjectId { get; init; }
        public required string DatabaseType { get; init; }
        public required string Host { get; init; }
        public required int Port { get; init; }
        public required string Username { get; init; }
        public required string Password { get; init; }
        public required string DatabaseName { get; init; }
        public required List<ConnectionStringLanguage> Languages { get; init; }
    }
}

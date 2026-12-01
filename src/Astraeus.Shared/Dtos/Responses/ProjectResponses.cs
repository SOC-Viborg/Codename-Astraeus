using Astraeus.Shared.Enums;

namespace Astraeus.Shared.Dtos.Responses
{
    public record CreateProjectResponse(Guid ProjectId, string Name, string CodeName);

    public record DeleteProjectResponse();

    public record ProjectResponse(Guid Id, string Codename, string Name, string OwnerName, DateTime CreatedAt, ProjectPermissionType PermissionType);

    public record UserResponse(Guid Id, string DisplayName);

    public record ContainerStatusResponse(ContainerState State, double VolumeSizeMb);

    public record DbUserResponse(Guid Id, string Username, List<DatabaseResponse> Databases);

    public record DatabaseResponse(Guid Id, string Name, DbUserResponse DbUser);

    public sealed class ConnectionStringExamplesResponse
    {
        public required string Php { get; init; }
        public required string PythonRaw { get; init; }
        public required string PythonSqlAlchemy { get; init; }
        public required string DotNetEfCore { get; init; }
        public required string JavaJdbc { get; init; }
        public required string NodeJs { get; init; }
        public required string Go { get; init; }
        public required string Ruby { get; init; }
    }

    public sealed class ConnectionStringResponse
    {
        public required string Classic { get; init; }
        public required string Uri { get; init; }
        public required string DotNet { get; init; }
        public required string SqlAlchemy { get; init; }
        public required string Jdbc { get; init; }

        public required ConnectionStringExamplesResponse Examples { get; init; }
    }

    public sealed class ProjectConnectionStringsResponse
    {
        public required Guid ProjectId { get; init; }
        public required string DatabaseType { get; init; }
        public required string Host { get; init; }
        public required int Port { get; init; }
        public required string Username { get; init; }
        public required string Password { get; init; }
        public required string DatabaseName { get; init; }

        public required ConnectionStringResponse ConnectionStrings { get; init; }
    }
}

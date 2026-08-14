using System.Text.Json.Serialization;

namespace Astraeus.Shared.Enums
{
    public enum DatabaseVersion
    {
        // PostgreSQL
        Postgres14,
        Postgres15,
        Postgres16,

        // MySQL
        MySql57,
        MySql80,

        // MariaDB
        MariaDb106,
        MariaDb1011,
        MariaDb114
    }

    public sealed record DatabaseVersionMetadata(
        DatabaseType Type,
        DatabaseVersion Version,
        string DockerImage,
        int DefaultPort
    );

    public static class DatabaseVersionExtensions
    {
        public static DatabaseVersionMetadata GetMetadata(this DatabaseVersion version)
        {
            return DatabaseVersionResolver.Resolve(version);
        }

        public static string GetDockerImage(this DatabaseVersion version)
        {
            return version.GetMetadata().DockerImage;
        }

        public static int GetDefaultPort(this DatabaseVersion version)
        {
            return version.GetMetadata().DefaultPort;
        }
    }

    internal static class DatabaseVersionResolver
    {
        private static readonly IReadOnlyDictionary<DatabaseVersion, DatabaseVersionMetadata> _map =
            new Dictionary<DatabaseVersion, DatabaseVersionMetadata>
            {
                // PostgreSQL
                [DatabaseVersion.Postgres14] = new(
                    DatabaseType.Postgres,
                    DatabaseVersion.Postgres14,
                    "postgres:14",
                    5432
                ),
                [DatabaseVersion.Postgres15] = new(
                    DatabaseType.Postgres,
                    DatabaseVersion.Postgres15,
                    "postgres:15",
                    5432
                ),
                [DatabaseVersion.Postgres16] = new(
                    DatabaseType.Postgres,
                    DatabaseVersion.Postgres16,
                    "postgres:16",
                    5432
                ),

                // MySQL
                [DatabaseVersion.MySql57] = new(
                    DatabaseType.MySql,
                    DatabaseVersion.MySql57,
                    "mysql:5.7",
                    3306
                ),
                [DatabaseVersion.MySql80] = new(
                    DatabaseType.MySql,
                    DatabaseVersion.MySql80,
                    "mysql:8.0",
                    3306
                ),

                // MariaDB
                [DatabaseVersion.MariaDb106] = new(
                    DatabaseType.MariaDb,
                    DatabaseVersion.MariaDb106,
                    "mariadb:10.6",
                    3306
                ),
                [DatabaseVersion.MariaDb1011] = new(
                    DatabaseType.MariaDb,
                    DatabaseVersion.MariaDb1011,
                    "mariadb:10.11",
                    3306
                ),
                [DatabaseVersion.MariaDb114] = new(
                    DatabaseType.MariaDb,
                    DatabaseVersion.MariaDb114,
                    "mariadb:11.4",
                    3306
                ),
            };

        public static DatabaseVersionMetadata Resolve(DatabaseVersion version)
        {
            if (!_map.TryGetValue(version, out var metadata))
                throw new ArgumentOutOfRangeException(nameof(version), $"Unsupported version: {version}");

            return metadata;
        }
    }
}

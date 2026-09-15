using System.Text.Json.Serialization;

namespace Astraeus.Shared.Enums
{
    public enum DatabaseType
    {
        Postgres,
        MySql,
        MariaDb
    }

    public static class DatabaseTypeExtensions
    {
        public static IReadOnlyList<DatabaseVersion> GetSupportedVersions(this DatabaseType type)
        {
            return type switch
            {
                DatabaseType.Postgres => new[]
                {
                    DatabaseVersion.Postgres16,
                    DatabaseVersion.Postgres15,
                    DatabaseVersion.Postgres14
                },
                DatabaseType.MySql => new[]
                {
                    DatabaseVersion.MySql80,
                    DatabaseVersion.MySql57
                },
                DatabaseType.MariaDb => new[]
                {
                    DatabaseVersion.MariaDb114,
                    DatabaseVersion.MariaDb1011,
                    DatabaseVersion.MariaDb106
                },
                _ => Array.Empty<DatabaseVersion>()
            };
        }

        public static DatabaseVersion GetDefaultVersion(this DatabaseType type)
        {
            return type switch
            {
                DatabaseType.Postgres => DatabaseVersion.Postgres16,
                DatabaseType.MySql => DatabaseVersion.MySql80,
                DatabaseType.MariaDb => DatabaseVersion.MariaDb114,
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }

        public static string GetDisplayName(this DatabaseType type)
        {
            return type switch
            {
                DatabaseType.Postgres => "PostgreSQL",
                DatabaseType.MySql => "MySQL",
                DatabaseType.MariaDb => "MariaDB",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }
    }
}  

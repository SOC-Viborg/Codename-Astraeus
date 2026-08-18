using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services.Database
{
    public class DatabaseInterpreterFactory(IServiceProvider provider)
    {
        public IDatabaseInterpreter Get(DatabaseVersion version)
        {
            return version switch
            {
                DatabaseVersion.Postgres14 => provider.GetRequiredService<PostgresInterpreter>(),
                DatabaseVersion.Postgres15 => provider.GetRequiredService<PostgresInterpreter>(),
                DatabaseVersion.Postgres16 => provider.GetRequiredService<PostgresInterpreter>(),

                DatabaseVersion.MySql57 => provider.GetRequiredService<MySqlInterpreter>(),
                DatabaseVersion.MySql80 => provider.GetRequiredService<MySqlInterpreter>(),

                DatabaseVersion.MariaDb106 => provider.GetRequiredService<MariaDbInterpreter>(),
                DatabaseVersion.MariaDb1011 => provider.GetRequiredService<MariaDbInterpreter>(),
                DatabaseVersion.MariaDb114 => provider.GetRequiredService<MariaDbInterpreter>(),

                _ => throw new NotSupportedException($"Unsupported version: {version}")
            };
        }
    }
}

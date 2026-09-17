using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Responses;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Text.RegularExpressions;

namespace Astraeus.Api.Services.Database
{
    public class PostgresInterpreter : IDatabaseInterpreter
    {
        private readonly NetworkSettings network;

        public PostgresInterpreter(IOptions<NetworkSettings> network)
        {
            this.network = network.Value;
        }

        public async Task<bool> IsReadyAsync(QueueParameters p, int port, CancellationToken ct)
        {
            var cs = $"Host={network.DockerHost};Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database=postgres";

            try
            {
                await using var conn = new NpgsqlConnection(cs);
                await conn.OpenAsync(ct);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task CreateDefaultDatabaseAndUserAsync(QueueParameters p, int port, CancellationToken ct)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database=postgres";

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new NpgsqlCommand($"CREATE DATABASE \"{p.DefaultDbname}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new NpgsqlCommand($"CREATE USER \"{p.DefaultUsername}\" WITH PASSWORD '{p.DefaultPassword}';", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON DATABASE \"{p.DefaultDbname}\" TO \"{p.DefaultUsername}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            // Connect to the new database to grant schema privileges
            var dbCs = $"Host={network.DockerHost};Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database={p.DefaultDbname}";

            await using var dbConn = new NpgsqlConnection(dbCs);
            await dbConn.OpenAsync(ct);

            // Grant schema privileges
            await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON SCHEMA public TO \"{p.DefaultUsername}\";", dbConn))
                await cmd.ExecuteNonQueryAsync(ct);

            // Ensure new tables also get privileges
            await using (var cmd = new NpgsqlCommand($"ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL PRIVILEGES ON TABLES TO \"{p.DefaultUsername}\";", dbConn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task CreateUserAsync(string newUsername, string newPassword, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database=postgres";

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using var cmd = new NpgsqlCommand($"CREATE USER \"{newUsername}\" WITH PASSWORD '{newPassword}';", conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task RemoveUserAsync(string usernameToRemove, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database=postgres";

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            NpgsqlConnection.ClearAllPools();

            await using var cmd = new NpgsqlCommand($"DROP USER \"{usernameToRemove}\";", conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task CreateDatabaseAsync(string ownerUsername, string newDatabaseName, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database=postgres";
            
            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new NpgsqlCommand($"CREATE DATABASE \"{newDatabaseName}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON DATABASE \"{newDatabaseName}\" TO \"{ownerUsername}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            // Connect to the new database to grant schema privileges
            var dbCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={newDatabaseName}";

            await using var dbConn = new NpgsqlConnection(dbCs);
            await dbConn.OpenAsync(ct);

            // Grant schema privileges
            await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON SCHEMA public TO \"{ownerUsername}\";", dbConn))
                await cmd.ExecuteNonQueryAsync(ct);

            // Ensure new tables also get privileges
            await using (var cmd = new NpgsqlCommand($"ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL PRIVILEGES ON TABLES TO \"{ownerUsername}\";", dbConn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task RemoveDatabaseAsync(string databaseName, string ownerUsername, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database=postgres";

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            // Revoke all privileges from the owner on the public schema
            var dbCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";
            await using var dbConn = new NpgsqlConnection(dbCs);
            await dbConn.OpenAsync(ct);

            await using (var revokeCmd = new NpgsqlCommand($"REVOKE ALL PRIVILEGES ON SCHEMA public FROM \"{ownerUsername}\";", dbConn))
                await revokeCmd.ExecuteNonQueryAsync(ct);

            // Clear the connection pool to prevent stale connections
            NpgsqlConnection.ClearAllPools();

            // Drop the database with FORCE to terminate all connections
            await using var dropCmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE);", conn);
            await dropCmd.ExecuteNonQueryAsync(ct);
        }

        public async Task<IReadOnlyList<string>> GetTablesAsync(int port, string databaseName, string adminUsername, string adminPassword)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            var result = new List<string>();

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync();

            const string sql = @"
                SELECT table_name
                FROM information_schema.tables
                WHERE table_schema = 'public'
                  AND table_type = 'BASE TABLE'
                ORDER BY table_name;
            ";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                result.Add(reader.GetString(0));
            }

            return result;
        }

        public async Task<TableContentResult> GetTableContentWithStructureAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName)
        {
            var adminCs =
                $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            // Whitelist for at undgå SQL injection
            if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
                throw new ArgumentException("Invalid table name");

            var structure = new List<ColumnDefinition>();
            var rows = new List<TableRow>();

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync();

            //
            // 1. Struktur
            //
            const string structureSql = @"
                SELECT column_name, data_type
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = @tableName
                ORDER BY ordinal_position;
            ";

            await using (var cmd = new NpgsqlCommand(structureSql, conn))
            {
                cmd.Parameters.AddWithValue("tableName", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    structure.Add(new ColumnDefinition(
                        reader.GetString(0),
                        reader.GetString(1)
                    ));
                }
            }

            //
            // 2. Indhold
            //
            var contentSql = $"SELECT * FROM \"{tableName}\";";

            await using (var cmd = new NpgsqlCommand(contentSql, conn))
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var entries = new List<TableRowEntry>();

                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        entries.Add(new TableRowEntry(
                            reader.GetName(i),
                            reader.IsDBNull(i) ? null : reader.GetValue(i)
                        ));
                    }

                    rows.Add(new TableRow(entries));
                }
            }

            return new TableContentResult(structure, rows);
        }
    }
}

using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Responses;
using Microsoft.Extensions.Options;
using MySqlConnector;
using System.Text.RegularExpressions;

namespace Astraeus.Api.Services.Database
{
    public class MySqlInterpreter : IDatabaseInterpreter
    {
        private readonly NetworkSettings network;

        public MySqlInterpreter(IOptions<NetworkSettings> network)
        {
            this.network = network.Value;
        }

        public async Task<bool> IsReadyAsync(QueueParameters p, int port, CancellationToken ct)
        {
            // MySQL root user is always "root"
            var cs = $"Server={network.DockerHost};Port={port};User=root;Password={p.AdminPassword};";

            try
            {
                await using var conn = new MySqlConnection(cs);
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
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={p.AdminPassword};";

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE DATABASE `{p.DefaultDbname}`;", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE USER '{p.DefaultUsername}'@'%' IDENTIFIED BY '{p.DefaultPassword}';", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new MySqlCommand($"GRANT ALL PRIVILEGES ON `{p.DefaultDbname}`.* TO '{p.DefaultUsername}'@'%';", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task CreateUserAsync(string newUsername, string newPassword, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};";
            
            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE USER '{newUsername}'@'%' IDENTIFIED BY '{newPassword}';", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task RemoveUserAsync(string usernameToRemove, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};";

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"DROP USER '{usernameToRemove}'@'%';", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task CreateDatabaseAsync(string ownerUsername, string newDatabaseName, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};";
            
            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE DATABASE `{newDatabaseName}`;", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new MySqlCommand($"GRANT ALL PRIVILEGES ON `{newDatabaseName}`.* TO '{ownerUsername}'@'%';", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task RemoveDatabaseAsync(string databaseName, string ownerUsername, string adminUsername, string adminPassword, int port, CancellationToken ct)
        {
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};";

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"DROP DATABASE `{databaseName}`;", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }

        public async Task<IReadOnlyList<string>> GetTablesAsync(int port, string databaseName, string adminUsername, string adminPassword)
        {
            var adminCs = $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};Database={databaseName}";

            var result = new List<string>();

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync();

            const string sql = @"
                SELECT table_name
                FROM information_schema.tables
                WHERE table_schema = DATABASE()
                  AND table_type = 'BASE TABLE'
                ORDER BY table_name;
            ";

            await using var cmd = new MySqlCommand(sql, conn);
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
                $"Server={network.DockerHost};Port={port};User=root;Password={adminPassword};Database={databaseName}";

            // Whitelist for at undgå SQL injection
            if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
                throw new ArgumentException("Invalid table name");

            var structure = new List<ColumnDefinition>();
            var rows = new List<TableRow>();

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync();

            //
            // 1. Struktur
            //
            const string structureSql = @"
                SELECT COLUMN_NAME, DATA_TYPE
                FROM information_schema.columns
                WHERE table_schema = DATABASE()
                  AND table_name = @tableName
                ORDER BY ORDINAL_POSITION;
            ";

            await using (var cmd = new MySqlCommand(structureSql, conn))
            {
                cmd.Parameters.AddWithValue("@tableName", tableName);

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
            var contentSql = $"SELECT * FROM `{tableName}`;";

            await using (var cmd = new MySqlCommand(contentSql, conn))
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

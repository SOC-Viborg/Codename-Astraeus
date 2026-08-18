using Astraeus.Api.Services.Docker;
using MySqlConnector;

namespace Astraeus.Api.Services.Database
{
    public class MySqlInterpreter : IDatabaseInterpreter
    {
        public async Task<bool> IsReadyAsync(QueueParameters p, int port, CancellationToken ct)
        {
            // MySQL root user is always "root"
            var cs = $"Server=localhost;Port={port};User=root;Password={p.AdminPassword};";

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
            var adminCs = $"Server=localhost;Port={port};User=root;Password={p.AdminPassword};";

            await using var conn = new MySqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE DATABASE `{p.DefaultDbname}`;", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new MySqlCommand($"CREATE USER '{p.DefaultUsername}'@'%' IDENTIFIED BY '{p.DefaultPassword}';", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new MySqlCommand($"GRANT ALL PRIVILEGES ON `{p.DefaultDbname}`.* TO '{p.DefaultUsername}'@'%';", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}

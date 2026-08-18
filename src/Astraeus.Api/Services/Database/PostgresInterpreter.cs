using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Services.Docker;
using Microsoft.Extensions.Options;
using Npgsql;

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
            var cs = $"Host={network.Hostname};Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database=postgres";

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
            var adminCs = $"Host={network.Hostname};Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database=postgres";

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync(ct);

            await using (var cmd = new NpgsqlCommand($"CREATE DATABASE \"{p.DefaultDbname}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new NpgsqlCommand($"CREATE USER \"{p.DefaultUsername}\" WITH PASSWORD '{p.DefaultPassword}';", conn))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON DATABASE \"{p.DefaultDbname}\" TO \"{p.DefaultUsername}\";", conn))
                await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}

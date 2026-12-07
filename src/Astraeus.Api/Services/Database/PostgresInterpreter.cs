using Astraeus.Api.Helpers;
using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Text.Json;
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
            await using var dropCmd = new NpgsqlCommand($"DROP DATABASE \"{databaseName}\" WITH (FORCE);", conn);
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

        [Obsolete("This method is deprecated. This will be removed in a future version.")]
        public async Task<TableContentResultOld> GetTableContentWithStructureAsync(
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

                    rows.Add(new TableRow(new Dictionary<string, object?>(), entries));
                }
            }

            return new TableContentResultOld(structure, rows);
        }

        public async Task<TableStructureResult> GetTableStructureAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName)
        {
            var adminCs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            var columns = new List<TableColumnDefinition>();
            var indexes = new List<TableRowIndex>();

            await using var conn = new NpgsqlConnection(adminCs);
            await conn.OpenAsync();

            const string columnSql = @"
                SELECT
                    col.column_name,
                    col.data_type,
                    col.is_nullable = 'YES' AS is_nullable,
                    col.column_default,
                    pgd.description AS comment,
                    col.character_maximum_length,
                    col.numeric_precision,
                    col.numeric_scale
                FROM information_schema.columns col
                LEFT JOIN pg_catalog.pg_statio_all_tables st
                    ON st.relname = col.table_name
                LEFT JOIN pg_catalog.pg_description pgd
                    ON pgd.objoid = st.relid
                    AND pgd.objsubid = col.ordinal_position
                WHERE col.table_schema = 'public'
                  AND col.table_name = @tableName
                ORDER BY col.ordinal_position;
            ";

            await using (var cmd = new NpgsqlCommand(columnSql, conn))
            {
                cmd.Parameters.AddWithValue("tableName", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var colDef = new TableColumnDefinition
                    {
                        ColumnName = reader.GetString(0),
                        DataType = reader.GetString(1),
                        IsNullable = reader.GetBoolean(2),
                        ColumnDefault = reader.IsDBNull(3) ? null : reader.GetValue(3),
                        Comment = reader.IsDBNull(4) ? null : reader.GetString(4),
                        CharacterMaximumLength = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                        NumericPrecision = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                        NumericScale = reader.IsDBNull(7) ? null : reader.GetInt32(7)
                    };
                    colDef.DataType = BuildFullDataType(colDef);
                    columns.Add(colDef);
                }
            }

            const string fkSql = @"
                SELECT
                    kcu.column_name,
                    ccu.table_name AS foreign_table,
                    ccu.column_name AS foreign_column
                FROM information_schema.key_column_usage kcu
                JOIN information_schema.table_constraints tc
                    ON tc.constraint_name = kcu.constraint_name
                    AND tc.table_name = kcu.table_name
                    AND tc.constraint_type = 'FOREIGN KEY'
                JOIN information_schema.constraint_column_usage ccu
                    ON ccu.constraint_name = tc.constraint_name
                WHERE kcu.table_schema = 'public'
                  AND kcu.table_name = @tableName;
            ";

            await using (var cmd = new NpgsqlCommand(fkSql, conn))
            {
                cmd.Parameters.AddWithValue("tableName", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var colName = reader.GetString(0);
                    var foreignTable = reader.GetString(1);
                    var foreignColumn = reader.GetString(2);

                    var col = columns.FirstOrDefault(c => c.ColumnName == colName);
                    col?.ForeignKey = $"\"{foreignTable}\"(\"{foreignColumn}\")";
                }
            }

            const string indexSql = @"
                SELECT indexname, indexdef
                FROM pg_indexes
                WHERE schemaname = 'public'
                  AND tablename = @tableName;
            ";

            await using (var cmd = new NpgsqlCommand(indexSql, conn))
            {
                cmd.Parameters.AddWithValue("tableName", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var indexName = reader.GetString(0);
                    var indexDef = reader.GetString(1);

                    // Parse kolonnenavne fra indexdef
                    var match = Regex.Match(indexDef, @"\((.*?)\)");
                    var cols = match.Success
                        ? match.Groups[1].Value.Split(',').Select(c => c.Trim().Trim('"')).ToList()
                        : new List<string>();

                    indexes.Add(new TableRowIndex
                    {
                        IndexName = indexName,
                        IsUnique = indexDef.Contains("UNIQUE"),
                        ColumnNames = cols
                    });
                }
            }

            return new TableStructureResult
            {
                TableName = tableName,
                Columns = columns,
                Indexes = indexes
            };
        }

        //public async Task<int> GetTableCountAsync(
        //    int port,
        //    string databaseName,
        //    string adminUsername,
        //    string adminPassword,
        //    string tableName,
        //    string? filterSql)
        //{
        //    var cs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

        //    //if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
        //    //    throw new ArgumentException("Invalid table name");

        //    // Whitelist for simple WHERE clauses
        //    if (filterSql is not null &&
        //        !Regex.IsMatch(filterSql, @"^\s*WHERE\s+[A-Za-z0-9_""'.\s=<>%]+$"))
        //        throw new ArgumentException("Invalid filter SQL");

        //    await using var conn = new NpgsqlConnection(cs);
        //    await conn.OpenAsync();

        //    var sql = $"SELECT COUNT(*) FROM \"{tableName}\" {filterSql ?? ""};";

        //    await using var cmd = new NpgsqlCommand(sql, conn);
        //    var result = await cmd.ExecuteScalarAsync();

        //    return Convert.ToInt32(result);
        //}

        //public async Task<TableContentResult> GetTableContentAsync(
        //    int port,
        //    string databaseName,
        //    string adminUsername,
        //    string adminPassword,
        //    string tableName,
        //    string? filterSql,
        //    int? skip,
        //    int? take)
        //{
        //    var cs =
        //        $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

        //    //if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
        //    //    throw new ArgumentException("Invalid table name");

        //    if (filterSql is not null &&
        //        !Regex.IsMatch(filterSql, @"^\s*WHERE\s+[A-Za-z0-9_""'.\s=<>%-]+$"))
        //    {
        //        throw new ArgumentException("Invalid filter SQL");
        //    }

        //    await using var conn = new NpgsqlConnection(cs);
        //    await conn.OpenAsync();

        //    var rows = new List<TableRow>();

        //    // Hent alle PK-kolonner
        //    var primaryKeyColumns = new List<string>();

        //    const string primaryKeySql = """
        //        SELECT kcu.column_name
        //        FROM information_schema.table_constraints tc
        //        JOIN information_schema.key_column_usage kcu
        //            ON tc.constraint_name = kcu.constraint_name
        //            AND tc.table_schema = kcu.table_schema
        //        WHERE tc.constraint_type = 'PRIMARY KEY'
        //            AND tc.table_name = @tableName
        //            AND tc.table_schema = 'public'
        //        ORDER BY kcu.ordinal_position;
        //        """;

        //    await using (var pkCmd = new NpgsqlCommand(primaryKeySql, conn))
        //    {
        //        pkCmd.Parameters.AddWithValue("@tableName", tableName);

        //        await using var pkReader = await pkCmd.ExecuteReaderAsync();

        //        while (await pkReader.ReadAsync())
        //        {
        //            primaryKeyColumns.Add(pkReader.GetString(0));
        //        }
        //    }

        //    var pagination = skip.HasValue && take.HasValue;

        //    var sql = pagination
        //        ? $"SELECT * FROM \"{tableName}\" {filterSql ?? ""} OFFSET @skip LIMIT @take;"
        //        : $"SELECT * FROM \"{tableName}\" {filterSql ?? ""};";

        //    await using var cmd = new NpgsqlCommand(sql, conn);

        //    if (pagination)
        //    {
        //        if (skip < 0 || take <= 0)
        //        {
        //            throw new ArgumentException("Invalid pagination values");
        //        }

        //        cmd.Parameters.AddWithValue("@skip", skip.Value);
        //        cmd.Parameters.AddWithValue("@take", take.Value);
        //    }

        //    await using var reader = await cmd.ExecuteReaderAsync();

        //    var pkIndexes = primaryKeyColumns.ToDictionary(
        //        column => column,
        //        column => reader.GetOrdinal(column));

        //    while (await reader.ReadAsync())
        //    {
        //        var primaryKeys = new Dictionary<string, object?>();

        //        foreach (var pk in pkIndexes)
        //        {
        //            primaryKeys[pk.Key] =
        //                reader.IsDBNull(pk.Value)
        //                    ? null
        //                    : reader.GetValue(pk.Value);
        //        }

        //        var entries = new List<TableRowEntry>();

        //        for (int i = 0; i < reader.FieldCount; i++)
        //        {
        //            entries.Add(
        //                new TableRowEntry(
        //                    reader.GetName(i),
        //                    reader.IsDBNull(i)
        //                        ? null
        //                        : reader.GetValue(i)));
        //        }

        //        rows.Add(new TableRow(primaryKeys, entries));
        //    }

        //    return new TableContentResult
        //    {
        //        Rows = rows
        //    };
        //}

        //public async Task<int> GetTableCountAsync(
        //    int port,
        //    string databaseName,
        //    string adminUsername,
        //    string adminPassword,
        //    string tableName,
        //    FilterGroup? filter)
        //{
        //    var cs =
        //        $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

        //    await using var conn = new NpgsqlConnection(cs);

        //    await conn.OpenAsync();

        //    var allowedColumns =
        //        await GetAllowedColumnsAsync(conn, tableName);

        //    await using var cmd = new NpgsqlCommand
        //    {
        //        Connection = conn
        //    };

        //    var whereClause =
        //        BuildWhereClause(filter, cmd, allowedColumns);

        //    cmd.CommandText =
        //        $"SELECT COUNT(*) FROM \"{tableName}\" {whereClause};";

        //    var result = await cmd.ExecuteScalarAsync();

        //    return Convert.ToInt32(result);
        //}

        //public async Task<TableContentResult> GetTableContentAsync(
        //    int port,
        //    string databaseName,
        //    string adminUsername,
        //    string adminPassword,
        //    string tableName,
        //    FilterGroup? filter,
        //    int? skip,
        //    int? take)
        //{
        //    var cs =
        //        $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

        //    await using var conn = new NpgsqlConnection(cs);

        //    await conn.OpenAsync();

        //    var rows = new List<TableRow>();

        //    var primaryKeyColumns = new List<string>();

        //    const string primaryKeySql = """
        //        SELECT kcu.column_name
        //        FROM information_schema.table_constraints tc
        //        JOIN information_schema.key_column_usage kcu
        //            ON tc.constraint_name = kcu.constraint_name
        //            AND tc.table_schema = kcu.table_schema
        //        WHERE tc.constraint_type = 'PRIMARY KEY'
        //            AND tc.table_name = @tableName
        //            AND tc.table_schema = 'public'
        //        ORDER BY kcu.ordinal_position;
        //        """;

        //    await using (var pkCmd = new NpgsqlCommand(primaryKeySql, conn))
        //    {
        //        pkCmd.Parameters.AddWithValue("tableName", tableName);

        //        await using var pkReader =
        //            await pkCmd.ExecuteReaderAsync();

        //        while (await pkReader.ReadAsync())
        //        {
        //            primaryKeyColumns.Add(pkReader.GetString(0));
        //        }
        //    }

        //    var allowedColumns =
        //        await GetAllowedColumnsAsync(conn, tableName);

        //    var pagination =
        //        skip.HasValue && take.HasValue;

        //    await using var cmd = new NpgsqlCommand
        //    {
        //        Connection = conn
        //    };

        //    var whereClause =
        //        BuildWhereClause(filter, cmd, allowedColumns);

        //    cmd.CommandText = pagination
        //        ? $"SELECT * FROM \"{tableName}\" {whereClause} OFFSET @skip LIMIT @take;"
        //        : $"SELECT * FROM \"{tableName}\" {whereClause};";

        //    if (pagination)
        //    {
        //        if (skip < 0 || take <= 0)
        //        {
        //            throw new ArgumentException(
        //                "Invalid pagination values");
        //        }

        //        cmd.Parameters.AddWithValue("skip", skip.Value);
        //        cmd.Parameters.AddWithValue("take", take.Value);
        //    }

        //    await using var reader = await cmd.ExecuteReaderAsync();

        //    var pkIndexes = primaryKeyColumns.ToDictionary(
        //        pk => pk,
        //        pk => reader.GetOrdinal(pk));

        //    while (await reader.ReadAsync())
        //    {
        //        var primaryKeys =
        //            new Dictionary<string, object?>();

        //        foreach (var pk in pkIndexes)
        //        {
        //            primaryKeys[pk.Key] =
        //                reader.IsDBNull(pk.Value)
        //                    ? null
        //                    : reader.GetValue(pk.Value);
        //        }

        //        var entries = new List<TableRowEntry>();

        //        for (var i = 0; i < reader.FieldCount; i++)
        //        {
        //            entries.Add(
        //                new TableRowEntry(
        //                    reader.GetName(i),
        //                    reader.IsDBNull(i)
        //                        ? null
        //                        : reader.GetValue(i)));
        //        }

        //        rows.Add(
        //            new TableRow(
        //                primaryKeys,
        //                entries));
        //    }

        //    return new TableContentResult
        //    {
        //        Rows = rows
        //    };
        //}




        public async Task<int> GetTableCountAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            FilterGroup? filter)
        {
            var identifierRegex =
                new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

            if (!identifierRegex.IsMatch(tableName))
            {
                throw new ArgumentException("Invalid table name");
            }

            var cs =
                $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            await using var conn = new NpgsqlConnection(cs);

            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand
            {
                Connection = conn
            };

            var columnTypes =
                await GetColumnTypesAsync(
                    conn,
                    tableName);

            var whereClause =
                BuildWhereClause(
                    filter,
                    cmd,
                    columnTypes);

            cmd.CommandText =
                $"SELECT COUNT(*) FROM \"{tableName}\" {whereClause};";

            var result = await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(result);
        }

        public async Task<TableContentResult> GetTableContentAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            FilterGroup? filter,
            int? skip,
            int? take)
        {
            var identifierRegex =
                new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

            if (!identifierRegex.IsMatch(tableName))
            {
                throw new ArgumentException("Invalid table name");
            }

            var cs = $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            await using var conn = new NpgsqlConnection(cs);

            await conn.OpenAsync();

            var rows = new List<TableRow>();

            var primaryKeyColumns = new List<string>();

            const string primaryKeySql = """
                SELECT kcu.column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu
                    ON tc.constraint_name = kcu.constraint_name
                    AND tc.table_schema = kcu.table_schema
                WHERE tc.constraint_type = 'PRIMARY KEY'
                    AND tc.table_name = @tableName
                    AND tc.table_schema = 'public'
                ORDER BY kcu.ordinal_position;
                """;

            await using (var pkCmd = new NpgsqlCommand(primaryKeySql, conn))
            {
                pkCmd.Parameters.AddWithValue(
                    "tableName",
                    tableName);

                await using var pkReader =
                    await pkCmd.ExecuteReaderAsync();

                while (await pkReader.ReadAsync())
                {
                    primaryKeyColumns.Add(
                        pkReader.GetString(0));
                }
            }

            var columnTypes =
                await GetColumnTypesAsync(
                    conn,
                    tableName);

            var pagination =
                skip.HasValue && take.HasValue;

            await using var cmd = new NpgsqlCommand
            {
                Connection = conn
            };

            var whereClause =
                BuildWhereClause(
                    filter,
                    cmd,
                    columnTypes);

            cmd.CommandText = pagination
                ? $"SELECT * FROM \"{tableName}\" {whereClause} OFFSET @skip LIMIT @take;"
                : $"SELECT * FROM \"{tableName}\" {whereClause};";

            if (pagination)
            {
                if (skip < 0 || take <= 0)
                {
                    throw new ArgumentException(
                        "Invalid pagination values");
                }

                cmd.Parameters.AddWithValue(
                    "skip",
                    skip.Value);

                cmd.Parameters.AddWithValue(
                    "take",
                    take.Value);
            }

            await using var reader =
                await cmd.ExecuteReaderAsync();

            var pkIndexes = primaryKeyColumns.ToDictionary(
                pk => pk,
                pk => reader.GetOrdinal(pk));

            while (await reader.ReadAsync())
            {
                var primaryKeys =
                    new Dictionary<string, object?>();

                foreach (var pk in pkIndexes)
                {
                    primaryKeys[pk.Key] =
                        reader.IsDBNull(pk.Value)
                            ? null
                            : reader.GetValue(pk.Value);
                }

                var entries = new List<TableRowEntry>();

                for (var i = 0; i < reader.FieldCount; i++)
                {
                    entries.Add(
                        new TableRowEntry(
                            reader.GetName(i),
                            reader.IsDBNull(i)
                                ? null
                                : reader.GetValue(i)));
                }

                rows.Add(
                    new TableRow(
                        primaryKeys,
                        entries));
            }

            return new TableContentResult
            {
                Rows = rows
            };
        }


        //public async Task UpdateTableRowEntryAsync(
        //    int port,
        //    string databaseName,
        //    string adminUsername,
        //    string adminPassword,
        //    TableRowEntryUpdateRequest request)
        //{
        //    var cs =
        //        $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

        //    await using var conn = new NpgsqlConnection(cs);
        //    await conn.OpenAsync();

        //    var identifierRegex = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

        //    if (!identifierRegex.IsMatch(request.TableName))
        //        throw new ArgumentException("Invalid table name");

        //    if (!identifierRegex.IsMatch(request.ColumnName))
        //        throw new ArgumentException("Invalid column name");

        //    if (request.PrimaryKeys.Count == 0)
        //        throw new ArgumentException("At least one primary key is required");

        //    var whereParts = new List<string>();

        //    await using var cmd = new NpgsqlCommand
        //    {
        //        Connection = conn
        //    };

        //    cmd.Parameters.AddWithValue("value", request.Value);

        //    var parameterIndex = 0;

        //    foreach (var pk in request.PrimaryKeys)
        //    {
        //        if (!identifierRegex.IsMatch(pk.Key))
        //            throw new ArgumentException(
        //                $"Invalid primary key column: {pk.Key}");

        //        var parameterName = $"pk{parameterIndex}";

        //        whereParts.Add($"\"{pk.Key}\" = @{parameterName}");

        //        var normalizedValue = NormalizeJsonValue(pk.Value);

        //        cmd.Parameters.AddWithValue(
        //            parameterName,
        //            normalizedValue ?? DBNull.Value);

        //        parameterIndex++;
        //    }

        //    cmd.CommandText = $"""
        //        UPDATE "{request.TableName}"
        //        SET "{request.ColumnName}" = @value
        //        WHERE {string.Join(" AND ", whereParts)}
        //        """;

        //    var affectedRows = await cmd.ExecuteNonQueryAsync();

        //    if (affectedRows == 0)
        //    {
        //        throw new Exception("No rows were updated");
        //    }

        //    if (affectedRows > 1)
        //    {
        //        throw new Exception(
        //            $"Expected exactly one row, but updated {affectedRows}");
        //    }
        //}

        public async Task UpdateTableRowEntryAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            TableRowEntryUpdateRequest request)
        {
            var cs =
                $"Host={network.DockerHost};Port={port};Username={adminUsername};Password={adminPassword};Database={databaseName}";

            await using var conn = new NpgsqlConnection(cs);
            await conn.OpenAsync();

            var identifierRegex = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*$");

            if (!identifierRegex.IsMatch(request.TableName))
                throw new ArgumentException("Invalid table name");

            if (!identifierRegex.IsMatch(request.ColumnName))
                throw new ArgumentException("Invalid column name");

            if (request.PrimaryKeys.Count == 0)
                throw new ArgumentException("At least one primary key is required");

            // Hent kolonnetyper
            var columnTypes = new Dictionary<string, string>();

            await using (var typeCmd = new NpgsqlCommand(
                """
                SELECT column_name, data_type
                FROM information_schema.columns
                WHERE table_schema = 'public'
                AND table_name = @tableName
                """,
                conn))
            {
                typeCmd.Parameters.AddWithValue("tableName", request.TableName);

                await using var reader = await typeCmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    columnTypes.Add(
                        reader.GetString(0),
                        reader.GetString(1));
                }
            }

            var whereParts = new List<string>();

            await using var cmd = new NpgsqlCommand
            {
                Connection = conn
            };

            // Værdi som opdateres
            cmd.Parameters.AddWithValue(
                "value",
                DatabaseValueConverter.ConvertValue(
                    request.Value,
                    columnTypes[request.ColumnName],
                    DatabaseType.Postgres));

            var parameterIndex = 0;

            foreach (var pk in request.PrimaryKeys)
            {
                if (!identifierRegex.IsMatch(pk.Key))
                    throw new ArgumentException(
                        $"Invalid primary key column: {pk.Key}");

                var parameterName = $"pk{parameterIndex}";

                whereParts.Add($"\"{pk.Key}\" = @{parameterName}");

                cmd.Parameters.AddWithValue(
                    parameterName,
                    DatabaseValueConverter.ConvertValue(
                        pk.Value,
                        columnTypes[pk.Key],
                        DatabaseType.Postgres));

                parameterIndex++;
            }

            cmd.CommandText = $"""
                UPDATE "{request.TableName}"
                SET "{request.ColumnName}" = @value
                WHERE {string.Join(" AND ", whereParts)}
                """;

            var affectedRows = await cmd.ExecuteNonQueryAsync();

            if (affectedRows == 0)
                throw new Exception("No rows were updated");

            if (affectedRows > 1)
                throw new Exception(
                    $"Expected exactly one row, but updated {affectedRows}");
        }






        //private static object ConvertValue(
        //    object? value,
        //    string postgresType)
        //{
        //    if (value is JsonElement json)
        //    {
        //        value = json.ValueKind switch
        //        {
        //            JsonValueKind.String => json.GetString(),
        //            JsonValueKind.Number => json.ToString(),
        //            JsonValueKind.True => "true",
        //            JsonValueKind.False => "false",
        //            JsonValueKind.Null => null,
        //            _ => json.ToString()
        //        };
        //    }

        //    if (value == null)
        //        return DBNull.Value;

        //    var str = value.ToString()!;

        //    try
        //    {
        //        return postgresType switch
        //        {
        //            "uuid" => Guid.Parse(str),

        //            "smallint" => short.Parse(str),
        //            "integer" => int.Parse(str),
        //            "bigint" => long.Parse(str),

        //            "real" => float.Parse(str),
        //            "double precision" => double.Parse(str),
        //            "numeric" => decimal.Parse(str),

        //            "boolean" => bool.Parse(str),

        //            "date" => DateTime.Parse(str).Date,
        //            "timestamp without time zone" => DateTime.Parse(str),
        //            "timestamp with time zone" => DateTime.Parse(str),

        //            _ => str
        //        };
        //    }
        //    catch
        //    {
        //        throw new ArgumentException($"Value '{str}' is not valid for PostgreSQL type '{postgresType}'");
        //    }
        //}

        private static string BuildFullDataType(TableColumnDefinition col)
        {
            if (col.CharacterMaximumLength.HasValue)
                return $"{col.DataType}({col.CharacterMaximumLength})";

            if (col.NumericPrecision.HasValue)
            {
                if (col.NumericScale.HasValue)
                    return $"{col.DataType}({col.NumericPrecision},{col.NumericScale})";

                return $"{col.DataType}({col.NumericPrecision})";
            }

            return col.DataType;
        }

        private static string BuildWhereClause(
            FilterGroup? group,
            NpgsqlCommand cmd,
            Dictionary<string, string> columnTypes)
        {
            if (group == null)
            {
                return string.Empty;
            }

            var parameterIndex = 0;

            string BuildGroup(FilterGroup currentGroup)
            {
                var parts = new List<string>();

                foreach (var rule in currentGroup.Rules)
                {
                    if (!columnTypes.TryGetValue(
                            rule.Field,
                            out var dataType))
                    {
                        throw new ArgumentException(
                            $"Invalid column name: {rule.Field}");
                    }

                    var parameterName = $"p{parameterIndex++}";

                    switch (rule.Operator)
                    {
                        case FilterOperator.Equals:

                            parts.Add(
                                $"\"{rule.Field}\" = @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.NotEquals:

                            parts.Add(
                                $"\"{rule.Field}\" <> @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.GreaterThan:

                            parts.Add(
                                $"\"{rule.Field}\" > @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.GreaterThanOrEqual:

                            parts.Add(
                                $"\"{rule.Field}\" >= @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.LessThan:

                            parts.Add(
                                $"\"{rule.Field}\" < @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.LessThanOrEqual:

                            parts.Add(
                                $"\"{rule.Field}\" <= @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.Postgres));

                            break;

                        case FilterOperator.Contains:

                            parts.Add(
                                $"\"{rule.Field}\" ILIKE @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                $"%{rule.Value}%");

                            break;

                        case FilterOperator.StartsWith:

                            parts.Add(
                                $"\"{rule.Field}\" ILIKE @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                $"{rule.Value}%");

                            break;

                        case FilterOperator.EndsWith:

                            parts.Add(
                                $"\"{rule.Field}\" ILIKE @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                $"%{rule.Value}");

                            break;

                        default:

                            throw new NotSupportedException(
                                $"Operator '{rule.Operator}' is not supported");
                    }
                }

                foreach (var childGroup in currentGroup.Groups)
                {
                    var childSql = BuildGroup(childGroup);

                    if (!string.IsNullOrWhiteSpace(childSql))
                    {
                        parts.Add(childSql);
                    }
                }

                if (parts.Count == 0)
                {
                    return string.Empty;
                }

                var separator =
                    currentGroup.Operator == LogicalOperator.And
                        ? " AND "
                        : " OR ";

                return $"({string.Join(separator, parts)})";
            }

            var sql = BuildGroup(group);

            return string.IsNullOrWhiteSpace(sql)
                ? string.Empty
                : $"WHERE {sql}";
        }

        private static async Task<HashSet<string>> GetAllowedColumnsAsync(
            NpgsqlConnection conn,
            string tableName)
        {
            var columns = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            const string sql = """
                SELECT column_name
                FROM information_schema.columns
                WHERE table_schema = 'public'
                    AND table_name = @tableName;
                """;

            await using var cmd = new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("tableName", tableName);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columns.Add(reader.GetString(0));
            }

            if (columns.Count == 0)
            {
                throw new ArgumentException(
                    $"Table '{tableName}' does not exist.");
            }

            return columns;
        }

        private static async Task<Dictionary<string, string>> GetColumnTypesAsync(
            NpgsqlConnection conn,
            string tableName)
        {
            var columnTypes = new Dictionary<string, string>();

            await using var cmd = new NpgsqlCommand(
                """
                SELECT column_name, data_type
                FROM information_schema.columns
                WHERE table_schema = 'public'
                AND table_name = @tableName
                """,
                conn);

            cmd.Parameters.AddWithValue(
                "tableName",
                tableName);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                columnTypes.Add(
                    reader.GetString(0),
                    reader.GetString(1));
            }

            return columnTypes;
        }








        public Task<int> GetTableCountAsync(int port, string databaseName, string adminUsername, string adminPassword, string tableName, string? filterSql)
        {
            throw new NotImplementedException();
        }

        public Task<TableContentResult> GetTableContentAsync(int port, string databaseName, string adminUsername, string adminPassword, string tableName, string? filterSql, int? skip, int? take)
        {
            throw new NotImplementedException();
        }
    }
}

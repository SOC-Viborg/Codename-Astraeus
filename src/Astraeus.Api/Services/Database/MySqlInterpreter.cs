using Astraeus.Api.Helpers;
using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using Microsoft.Extensions.Options;
using MySqlConnector;
using System.Text.Json;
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

        public async Task<TableContentResultOld> GetTableContentWithStructureAsync(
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
            var cs =
                $"Server={network.DockerHost};Port={port};User ID={adminUsername};Password={adminPassword};Database={databaseName};";

            if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
                throw new ArgumentException("Invalid table name");

            await using var conn = new MySqlConnection(cs);
            await conn.OpenAsync();

            var columns = new List<TableColumnDefinition>();
            var indexes = new List<TableRowIndex>();

            //
            // 1. Kolonner
            //
            const string columnSql = @"
                SELECT 
                    COLUMN_NAME,
                    COLUMN_TYPE,
                    IS_NULLABLE,
                    COLUMN_DEFAULT,
                    COLUMN_COMMENT
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = @schema
                  AND TABLE_NAME = @table
                ORDER BY ORDINAL_POSITION;
            ";

            await using (var cmd = new MySqlCommand(columnSql, conn))
            {
                cmd.Parameters.AddWithValue("@schema", databaseName);
                cmd.Parameters.AddWithValue("@table", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    columns.Add(new TableColumnDefinition
                    {
                        ColumnName = reader.GetString(0),
                        DataType = reader.GetString(1),
                        IsNullable = reader.GetString(2) == "YES",
                        ColumnDefault = NormalizeMySqlDefault(reader.IsDBNull(3) ? null : reader.GetValue(3)),
                        Comment = reader.IsDBNull(4) ? null : reader.GetString(4)
                    });
                }
            }

            //
            // 2. Foreign keys
            //
            const string fkSql = @"
                SELECT 
                    COLUMN_NAME,
                    REFERENCED_TABLE_NAME,
                    REFERENCED_COLUMN_NAME
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                WHERE TABLE_SCHEMA = @schema
                  AND TABLE_NAME = @table
                  AND REFERENCED_TABLE_NAME IS NOT NULL;
            ";

            await using (var cmd = new MySqlCommand(fkSql, conn))
            {
                cmd.Parameters.AddWithValue("@schema", databaseName);
                cmd.Parameters.AddWithValue("@table", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var colName = reader.GetString(0);
                    var foreignTable = reader.GetString(1);
                    var foreignColumn = reader.GetString(2);

                    var col = columns.FirstOrDefault(c => c.ColumnName == colName);
                    if (col != null)
                    {
                        col.ForeignKey = $"`{foreignTable}`(`{foreignColumn}`)";
                    }
                }
            }

            //
            // 3. Indexes
            //
            const string indexSql = @"
                SELECT 
                    INDEX_NAME,
                    NON_UNIQUE,
                    COLUMN_NAME
                FROM INFORMATION_SCHEMA.STATISTICS
                WHERE TABLE_SCHEMA = @schema
                  AND TABLE_NAME = @table
                ORDER BY INDEX_NAME, SEQ_IN_INDEX;
            ";

            var indexMap = new Dictionary<string, List<string>>();
            var uniqueMap = new Dictionary<string, bool>();

            await using (var cmd = new MySqlCommand(indexSql, conn))
            {
                cmd.Parameters.AddWithValue("@schema", databaseName);
                cmd.Parameters.AddWithValue("@table", tableName);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var indexName = reader.GetString(0);
                    var nonUnique = reader.GetInt32(1) == 1;
                    var columnName = reader.GetString(2);

                    if (!indexMap.ContainsKey(indexName))
                        indexMap[indexName] = new List<string>();

                    indexMap[indexName].Add(columnName);
                    uniqueMap[indexName] = !nonUnique;
                }
            }

            foreach (var kvp in indexMap)
            {
                indexes.Add(new TableRowIndex
                {
                    IndexName = kvp.Key,
                    IsUnique = uniqueMap[kvp.Key],
                    ColumnNames = kvp.Value
                });
            }

            return new TableStructureResult
            {
                TableName = tableName,
                Columns = columns,
                Indexes = indexes
            };
        }

        public async Task<int> GetTableCountAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            string? filterSql)
        {
            var cs = $"Server={network.DockerHost};Port={port};User ID={adminUsername};Password={adminPassword};Database={databaseName};";

            //if (!Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
            //    throw new ArgumentException("Invalid table name");

            if (filterSql is not null &&
                !Regex.IsMatch(filterSql, @"^\s*WHERE\s+[A-Za-z0-9_`""'.\s=<>%]+$"))
                throw new ArgumentException("Invalid filter SQL");

            await using var conn = new MySqlConnection(cs);
            await conn.OpenAsync();

            var sql = $"SELECT COUNT(*) FROM `{tableName}` {filterSql ?? ""};";

            await using var cmd = new MySqlCommand(sql, conn);
            var result = await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(result);
        }

        public async Task<TableContentResult> GetTableContentAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            string tableName,
            string? filterSql,
            int? skip,
            int? take)
        {
            var cs =
                $"Server={network.DockerHost};Port={port};User ID={adminUsername};Password={adminPassword};Database={databaseName};";

            if (filterSql is not null &&
                !Regex.IsMatch(filterSql, @"^\s*WHERE\s+[A-Za-z0-9_`""'.\s=<>%-]+$"))
            {
                throw new ArgumentException("Invalid filter SQL");
            }

            await using var conn = new MySqlConnection(cs);
            await conn.OpenAsync();

            var rows = new List<TableRow>();

            // Hent alle PK-kolonner i korrekt rækkefølge
            var primaryKeyColumns = new List<string>();

            const string primaryKeySql = @"
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
                WHERE TABLE_SCHEMA = @database
                    AND TABLE_NAME = @table
                    AND CONSTRAINT_NAME = 'PRIMARY'
                ORDER BY ORDINAL_POSITION";

            await using (var pkCmd = new MySqlCommand(primaryKeySql, conn))
            {
                pkCmd.Parameters.AddWithValue("@database", databaseName);
                pkCmd.Parameters.AddWithValue("@table", tableName);

                await using var pkReader = await pkCmd.ExecuteReaderAsync();

                while (await pkReader.ReadAsync())
                {
                    primaryKeyColumns.Add(pkReader.GetString(0));
                }
            }

            var pagination = skip.HasValue && take.HasValue;

            var sql = pagination
                ? $"SELECT * FROM `{tableName}` {filterSql ?? ""} LIMIT @take OFFSET @skip;"
                : $"SELECT * FROM `{tableName}` {filterSql ?? ""};";

            await using var cmd = new MySqlCommand(sql, conn);

            if (pagination)
            {
                if (skip < 0 || take <= 0)
                {
                    throw new ArgumentException("Invalid pagination values");
                }

                cmd.Parameters.AddWithValue("@skip", skip.Value);
                cmd.Parameters.AddWithValue("@take", take.Value);
            }

            await using var reader = await cmd.ExecuteReaderAsync();

            var pkIndexes = primaryKeyColumns.ToDictionary(
                column => column,
                column => reader.GetOrdinal(column));

            while (await reader.ReadAsync())
            {
                var entries = new List<TableRowEntry>();

                var primaryKeys = new Dictionary<string, object?>();

                foreach (var pk in pkIndexes)
                {
                    primaryKeys[pk.Key] =
                        reader.IsDBNull(pk.Value)
                            ? null
                            : reader.GetValue(pk.Value);
                }

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    entries.Add(
                        new TableRowEntry(
                            reader.GetName(i),
                            reader.IsDBNull(i)
                                ? null
                                : reader.GetValue(i)));
                }

                rows.Add(new TableRow(primaryKeys, entries));
            }

            return new TableContentResult
            {
                Rows = rows
            };
        }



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
                throw new ArgumentException(
                    "Invalid table name");
            }

            var cs =
                $"Server={network.DockerHost};Port={port};Database={databaseName};Uid={adminUsername};Pwd={adminPassword};";

            await using var conn =
                new MySqlConnection(cs);

            await conn.OpenAsync();

            await using var cmd = new MySqlCommand
            {
                Connection = conn
            };

            var columnTypes =
                await GetColumnTypesAsync(
                    conn,
                    tableName,
                    databaseName);

            var whereClause =
                BuildWhereClause(
                    filter,
                    cmd,
                    columnTypes);

            cmd.CommandText =
                $"SELECT COUNT(*) FROM `{tableName}` {whereClause};";

            var result =
                await cmd.ExecuteScalarAsync();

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
                throw new ArgumentException(
                    "Invalid table name");
            }

            var cs =
                $"Server={network.DockerHost};Port={port};Database={databaseName};Uid={adminUsername};Pwd={adminPassword};";

            await using var conn =
                new MySqlConnection(cs);

            await conn.OpenAsync();

            var rows = new List<TableRow>();

            var primaryKeyColumns =
                new List<string>();

            const string primaryKeySql = """
                SELECT COLUMN_NAME
                FROM information_schema.KEY_COLUMN_USAGE
                WHERE TABLE_SCHEMA = @databaseName
                  AND TABLE_NAME = @tableName
                  AND CONSTRAINT_NAME = 'PRIMARY'
                ORDER BY ORDINAL_POSITION
                """;

            await using (var pkCmd =
                new MySqlCommand(
                    primaryKeySql,
                    conn))
            {
                pkCmd.Parameters.AddWithValue(
                    "databaseName",
                    databaseName);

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
                    tableName,
                    databaseName);

            var pagination =
                skip.HasValue &&
                take.HasValue;

            await using var cmd =
                new MySqlCommand
                {
                    Connection = conn
                };

            var whereClause =
                BuildWhereClause(
                    filter,
                    cmd,
                    columnTypes);

            cmd.CommandText = pagination
                ? $"SELECT * FROM `{tableName}` {whereClause} LIMIT @take OFFSET @skip;"
                : $"SELECT * FROM `{tableName}` {whereClause};";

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

            var pkIndexes =
                primaryKeyColumns.ToDictionary(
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

                var entries =
                    new List<TableRowEntry>();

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





        public async Task UpdateTableRowEntryAsync(
            int port,
            string databaseName,
            string adminUsername,
            string adminPassword,
            TableRowEntryUpdateRequest request)
        {
            var cs =
                $"Server={network.DockerHost};Port={port};User ID={adminUsername};Password={adminPassword};Database={databaseName};";

            await using var conn = new MySqlConnection(cs);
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

            await using (var typeCmd = new MySqlCommand(
                """
                SELECT COLUMN_NAME, DATA_TYPE
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = @databaseName
                AND TABLE_NAME = @tableName
                """,
                conn))
            {
                typeCmd.Parameters.AddWithValue("@databaseName", databaseName);
                typeCmd.Parameters.AddWithValue("@tableName", request.TableName);

                await using var reader = await typeCmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    columnTypes.Add(
                        reader.GetString(0),
                        reader.GetString(1));
                }
            }

            var whereParts = new List<string>();

            await using var cmd = new MySqlCommand();
            cmd.Connection = conn;

            cmd.Parameters.AddWithValue(
                "@value",
                DatabaseValueConverter.ConvertValue(
                    request.Value,
                    columnTypes[request.ColumnName],
                    DatabaseType.MySql));

            var parameterIndex = 0;

            foreach (var pk in request.PrimaryKeys)
            {
                if (!identifierRegex.IsMatch(pk.Key))
                    throw new ArgumentException(
                        $"Invalid primary key column: {pk.Key}");

                var parameterName = $"@pk{parameterIndex}";

                whereParts.Add($"`{pk.Key}` = {parameterName}");

                cmd.Parameters.AddWithValue(
                    parameterName,
                    DatabaseValueConverter.ConvertValue(
                        pk.Value,
                        columnTypes[pk.Key],
                        DatabaseType.MySql));

                parameterIndex++;
            }

            cmd.CommandText = $"""
                UPDATE `{request.TableName}`
                SET `{request.ColumnName}` = @value
                WHERE {string.Join(" AND ", whereParts)}
                """;

            var affectedRows = await cmd.ExecuteNonQueryAsync();

            if (affectedRows == 0)
                throw new Exception("No rows were updated");

            if (affectedRows > 1)
                throw new Exception(
                    $"Expected exactly one row, but updated {affectedRows}");
        }

        //private static object ConvertMySqlValue(
        //    object? value,
        //    string mysqlType)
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

        //    return mysqlType.ToLowerInvariant() switch
        //    {
        //        "tinyint" => byte.Parse(str),
        //        "smallint" => short.Parse(str),
        //        "mediumint" => int.Parse(str),
        //        "int" => int.Parse(str),
        //        "integer" => int.Parse(str),
        //        "bigint" => long.Parse(str),

        //        "float" => float.Parse(str),
        //        "double" => double.Parse(str),
        //        "decimal" => decimal.Parse(str),

        //        "bit" => bool.Parse(str),
        //        "bool" => bool.Parse(str),
        //        "boolean" => bool.Parse(str),

        //        "date" => DateTime.Parse(str).Date,
        //        "datetime" => DateTime.Parse(str),
        //        "timestamp" => DateTime.Parse(str),

        //        "char" => str,
        //        "varchar" => str,
        //        "text" => str,
        //        "tinytext" => str,
        //        "mediumtext" => str,
        //        "longtext" => str,

        //        "binary" => str,
        //        "varbinary" => str,

        //        "json" => str,

        //        _ => str
        //    };
        //}

        private static object? NormalizeMySqlDefault(object? raw)
        {
            if (raw is null)
                return null;

            if (raw is string s)
            {
                if (string.Equals(s, "NULL", StringComparison.OrdinalIgnoreCase))
                    return null;

                if (s.Length >= 2 && s.StartsWith("'") && s.EndsWith("'"))
                    return s.Substring(1, s.Length - 2);

                return s;
            }

            return raw;
        }

        private static async Task<Dictionary<string, string>> GetColumnTypesAsync(
            MySqlConnection conn,
            string tableName,
            string databaseName)
        {
            var columnTypes = new Dictionary<string, string>();

            await using var cmd = new MySqlCommand(
                """
                SELECT column_name, data_type
                FROM information_schema.columns
                WHERE table_schema = @databaseName
                AND table_name = @tableName
                """,
                conn);

            cmd.Parameters.AddWithValue(
                "databaseName",
                databaseName);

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

        private static string BuildWhereClause(
            FilterGroup? group,
            MySqlCommand cmd,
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
                                $"`{rule.Field}` = @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.NotEquals:

                            parts.Add(
                                $"`{rule.Field}` <> @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.GreaterThan:

                            parts.Add(
                                $"`{rule.Field}` > @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.GreaterThanOrEqual:

                            parts.Add(
                                $"`{rule.Field}` >= @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.LessThan:

                            parts.Add(
                                $"`{rule.Field}` < @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.LessThanOrEqual:

                            parts.Add(
                                $"`{rule.Field}` <= @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                DatabaseValueConverter.ConvertValue(
                                    rule.Value,
                                    dataType,
                                    DatabaseType.MySql));

                            break;

                        case FilterOperator.Contains:

                            parts.Add(
                                $"`{rule.Field}` LIKE @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                $"%{rule.Value}%");

                            break;

                        case FilterOperator.StartsWith:

                            parts.Add(
                                $"`{rule.Field}` LIKE @{parameterName}");

                            cmd.Parameters.AddWithValue(
                                parameterName,
                                $"{rule.Value}%");

                            break;

                        case FilterOperator.EndsWith:

                            parts.Add(
                                $"`{rule.Field}` LIKE @{parameterName}");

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
    }
}

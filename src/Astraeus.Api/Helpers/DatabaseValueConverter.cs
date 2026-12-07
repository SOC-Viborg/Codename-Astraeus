using Astraeus.Shared.Enums;
using System.Text.Json;

namespace Astraeus.Api.Helpers
{
    public static class DatabaseValueConverter
    {
        public static object ConvertValue(
            object? value,
            string dataType,
            DatabaseType databaseType)
        {
            value = NormalizeJsonValue(value);

            if (value is null)
                return DBNull.Value;

            var str = value.ToString()!;

            try
            {
                return databaseType switch
                {
                    DatabaseType.Postgres => ConvertPostgreSqlValue(str, dataType),
                    DatabaseType.MySql => ConvertMySqlValue(str, dataType),
                    _ => str
                };
            }
            catch (Exception ex)
            {
                throw new FormatException($"Failed to convert value '{str}' to type '{dataType}' for database type '{databaseType}'.", ex);
            }
        }

        private static object? NormalizeJsonValue(object? value)
        {
            if (value is not JsonElement json)
                return value;

            return json.ValueKind switch
            {
                JsonValueKind.String => json.GetString(),
                JsonValueKind.Number => json.ToString(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => json.ToString()
            };
        }

        private static object ConvertPostgreSqlValue(
            string value,
            string dataType)
        {
            return dataType.ToLowerInvariant() switch
            {
                "uuid" => Guid.Parse(value),

                "smallint" => short.Parse(value),
                "integer" => int.Parse(value),
                "bigint" => long.Parse(value),

                "real" => float.Parse(value),
                "double precision" => double.Parse(value),
                "numeric" => decimal.Parse(value),

                "boolean" => bool.Parse(value),

                "date" => DateTime.Parse(value).Date,
                "timestamp without time zone" => DateTime.Parse(value),
                "timestamp with time zone" => DateTime.Parse(value),

                _ => value
            };
        }

        private static object ConvertMySqlValue(
            string value,
            string dataType)
        {
            return dataType.ToLowerInvariant() switch
            {
                "tinyint" => byte.Parse(value),
                "smallint" => short.Parse(value),
                "mediumint" => int.Parse(value),
                "int" => int.Parse(value),
                "integer" => int.Parse(value),
                "bigint" => long.Parse(value),

                "float" => float.Parse(value),
                "double" => double.Parse(value),
                "decimal" => decimal.Parse(value),

                "bit" => bool.Parse(value),
                "bool" => bool.Parse(value),
                "boolean" => bool.Parse(value),

                "date" => DateTime.Parse(value).Date,
                "datetime" => DateTime.Parse(value),
                "timestamp" => DateTime.Parse(value),

                "char" => value,
                "varchar" => value,
                "text" => value,
                "tinytext" => value,
                "mediumtext" => value,
                "longtext" => value,

                "binary" => value,
                "varbinary" => value,

                "json" => value,

                _ => value
            };
        }
    }
}

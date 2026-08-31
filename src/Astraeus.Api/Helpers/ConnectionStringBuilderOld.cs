using Astraeus.Shared.Enums;
using Astraeus.Shared.Dtos.Responses;

namespace Astraeus.Api.Helpers
{
    /// <summary>
    /// Provides helper methods for building database connection strings in multiple formats.
    /// Supports PostgreSQL, MySQL, and MariaDB with driver-specific and language-specific examples.
    /// </summary>
    public static class ConnectionStringBuilderOld
    {
        /// <summary>
        /// Builds a comprehensive connection strings response containing multiple connection string formats
        /// and language-specific code examples for the specified database.
        /// </summary>
        /// <param name="projectId">The project ID associated with these connection strings.</param>
        /// <param name="type">The type of database (PostgreSQL, MySQL, or MariaDB).</param>
        /// <param name="host">The database host address or hostname.</param>
        /// <param name="port">The port number the database service is listening on.</param>
        /// <param name="username">The database user account name.</param>
        /// <param name="password">The database user account password.</param>
        /// <param name="databaseName">The name of the database.</param>
        /// <returns>A <see cref="ProjectConnectionStringsResponse"/> containing all connection string formats and examples.</returns>
        public static ProjectConnectionStringsResponse Build(
            Guid projectId,
            DatabaseType type,
            string host,
            int port,
            string username,
            string password,
            string databaseName)
        {
            var cs = BuildConnectionStrings(type, host, port, username, password, databaseName);

            return new ProjectConnectionStringsResponse
            {
                ProjectId = projectId,
                DatabaseType = type.ToString(),
                Host = host,
                Port = port,
                Username = username,
                Password = password,
                DatabaseName = databaseName,
                ConnectionStrings = cs
            };
        }

        /// <summary>
        /// Builds connection strings for the specified database type.
        /// Delegates to type-specific builders based on the <see cref="DatabaseType"/> parameter.
        /// </summary>
        /// <param name="type">The type of database.</param>
        /// <param name="host">The database host address.</param>
        /// <param name="port">The port number.</param>
        /// <param name="username">The database username.</param>
        /// <param name="password">The database password.</param>
        /// <param name="database">The database name.</param>
        /// <returns>A <see cref="ConnectionStringResponse"/> with connection strings and code examples.</returns>
        /// <exception cref="NotSupportedException">Thrown when the database type is not supported.</exception>
        private static ConnectionStringResponse BuildConnectionStrings(
            DatabaseType type,
            string host,
            int port,
            string username,
            string password,
            string database)
        {
            return type switch
            {
                DatabaseType.Postgres => BuildPostgres(host, port, username, password, database),
                DatabaseType.MySql => BuildMySql(host, port, username, password, database),
                DatabaseType.MariaDb => BuildMariaDb(host, port, username, password, database),
                _ => throw new NotSupportedException($"Unsupported database type: {type}")
            };
        }

        /// <summary>
        /// Builds PostgreSQL-specific connection strings and code examples.
        /// Generates connection strings for classic psql, URI, .NET/EF Core, SQLAlchemy, and JDBC formats.
        /// </summary>
        /// <param name="host">The PostgreSQL host address.</param>
        /// <param name="port">The PostgreSQL port number.</param>
        /// <param name="user">The PostgreSQL username.</param>
        /// <param name="password">The PostgreSQL password.</param>
        /// <param name="db">The PostgreSQL database name.</param>
        /// <returns>A <see cref="ConnectionStringResponse"/> containing PostgreSQL connection formats and language examples.</returns>
        private static ConnectionStringResponse BuildPostgres(
            string host, int port, string user, string password, string db)
        {
            var classic = $"host={host} port={port} user={user} password={password} dbname={db}";
            var uri = $"postgres://{user}:{password}@{host}:{port}/{db}";
            var dotnet = $"Host={host};Port={port};Username={user};Password={password};Database={db};";
            var sqlalchemy = $"postgresql+psycopg2://{user}:{password}@{host}:{port}/{db}";
            var jdbc = $"jdbc:postgresql://{host}:{port}/{db}?user={user}&password={password}";

            return new ConnectionStringResponse
            {
                Classic = classic,
                Uri = uri,
                DotNet = dotnet,
                SqlAlchemy = sqlalchemy,
                Jdbc = jdbc,
                Examples = new ConnectionStringExamplesResponse
                {
                    Php = $"<?php $db = new PDO('pgsql:host={host};port={port};dbname={db}', '{user}', '{password}'); ?>",
                    PythonRaw = $"import psycopg2\nconn = psycopg2.connect(\"{classic}\")",
                    PythonSqlAlchemy = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")",
                    DotNetEfCore = $"options.UseNpgsql(\"{dotnet}\");",
                    JavaJdbc = $"Connection conn = DriverManager.getConnection(\"{jdbc}\");",
                    NodeJs = $"const {{ Client }} = require('pg');\nconst client = new Client({{ connectionString: '{uri}' }});",
                    Go = $"db, _ := sql.Open(\"postgres\", \"{uri}\")",
                    Ruby = $"PG.connect(\"{classic}\")"
                }
            };
        }

        /// <summary>
        /// Builds MySQL-specific connection strings and code examples.
        /// Generates connection strings for classic MySQL, URI, .NET/EF Core, SQLAlchemy, and JDBC formats.
        /// </summary>
        /// <param name="host">The MySQL host address.</param>
        /// <param name="port">The MySQL port number.</param>
        /// <param name="user">The MySQL username.</param>
        /// <param name="password">The MySQL password.</param>
        /// <param name="db">The MySQL database name.</param>
        /// <returns>A <see cref="ConnectionStringResponse"/> containing MySQL connection formats and language examples.</returns>
        private static ConnectionStringResponse BuildMySql(
            string host, int port, string user, string password, string db)
        {
            var classic = $"{host}:{port};User={user};Password={password};Database={db}";
            var uri = $"mysql://{user}:{password}@{host}:{port}/{db}";
            var dotnet = $"Server={host};Port={port};User={user};Password={password};Database={db};";
            var sqlalchemy = $"mysql+pymysql://{user}:{password}@{host}:{port}/{db}";
            var jdbc = $"jdbc:mysql://{host}:{port}/{db}?user={user}&password={password}";

            return new ConnectionStringResponse
            {
                Classic = classic,
                Uri = uri,
                DotNet = dotnet,
                SqlAlchemy = sqlalchemy,
                Jdbc = jdbc,
                Examples = new ConnectionStringExamplesResponse
                {
                    Php = $"<?php $db = new mysqli('{host}', '{user}', '{password}', '{db}', {port}); ?>",
                    PythonRaw = $"import mysql.connector\nconn = mysql.connector.connect(host='{host}', user='{user}', password='{password}', database='{db}', port={port})",
                    PythonSqlAlchemy = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")",
                    DotNetEfCore = $"options.UseMySql(\"{dotnet}\", ServerVersion.AutoDetect(\"{dotnet}\"));",
                    JavaJdbc = $"Connection conn = DriverManager.getConnection(\"{jdbc}\");",
                    NodeJs = $"const mysql = require('mysql2');\nconst conn = mysql.createConnection('{uri}');",
                    Go = $"db, _ := sql.Open(\"mysql\", \"{uri}\")",
                    Ruby = $"Mysql2::Client.new(host: '{host}', username: '{user}', password: '{password}', database: '{db}', port: {port})"
                }
            };
        }

        /// <summary>
        /// Builds MariaDB-specific connection strings and code examples.
        /// Generates connection strings for classic MariaDB, URI, .NET/EF Core, SQLAlchemy, and JDBC formats.
        /// </summary>
        /// <param name="host">The MariaDB host address.</param>
        /// <param name="port">The MariaDB port number.</param>
        /// <param name="user">The MariaDB username.</param>
        /// <param name="password">The MariaDB password.</param>
        /// <param name="db">The MariaDB database name.</param>
        /// <returns>A <see cref="ConnectionStringResponse"/> containing MariaDB connection formats and language examples.</returns>
        private static ConnectionStringResponse BuildMariaDb(
            string host, int port, string user, string password, string db)
        {
            var classic = $"{host}:{port};User={user};Password={password};Database={db}";
            var uri = $"mariadb://{user}:{password}@{host}:{port}/{db}";
            var dotnet = $"Server={host};Port={port};User={user};Password={password};Database={db};";
            var sqlalchemy = $"mariadb+mariadbconnector://{user}:{password}@{host}:{port}/{db}";
            var jdbc = $"jdbc:mariadb://{host}:{port}/{db}?user={user}&password={password}";

            return new ConnectionStringResponse
            {
                Classic = classic,
                Uri = uri,
                DotNet = dotnet,
                SqlAlchemy = sqlalchemy,
                Jdbc = jdbc,
                Examples = new ConnectionStringExamplesResponse
                {
                    Php = $"<?php $db = new mysqli('{host}', '{user}', '{password}', '{db}', {port}); ?>",
                    PythonRaw = $"import mariadb\nconn = mariadb.connect(host='{host}', user='{user}', password='{password}', database='{db}', port={port})",
                    PythonSqlAlchemy = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")",
                    DotNetEfCore = $"options.UseMySql(\"{dotnet}\", ServerVersion.AutoDetect(\"{dotnet}\"));",
                    JavaJdbc = $"Connection conn = DriverManager.getConnection(\"{jdbc}\");",
                    NodeJs = $"const mariadb = require('mariadb');\nconst pool = mariadb.createPool('{uri}');",
                    Go = $"db, _ := sql.Open(\"mysql\", \"{uri}\")",
                    Ruby = $"Mysql2::Client.new(host: '{host}', username: '{user}', password: '{password}', database: '{db}', port: {port})"
                }
            };
        }
    }
}

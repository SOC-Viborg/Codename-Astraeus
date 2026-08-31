using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Helpers
{
    public static class ConnectionStringBuilder
    {
        public static ConnectionStringsResponse Build(
            Guid projectId,
            DatabaseType type,
            string host,
            int port,
            string username,
            string password,
            string databaseName)
        {
            var cs = BuildConnectionStrings(type, host, port, username, password, databaseName);

            return new ConnectionStringsResponse
            {
                ProjectId = projectId,
                DatabaseType = type.ToString(),
                Host = host,
                Port = port,
                Username = username,
                Password = password,
                DatabaseName = databaseName,
                Languages = cs
            };
        }

        private static List<ConnectionStringLanguage> BuildConnectionStrings(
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

        private static List<ConnectionStringLanguage> BuildPostgres(
            string host,
            int port,
            string username,
            string password,
            string database)
        {
            var classic = $"host={host} port={port} user={username} password={password} dbname={database}";
            var uri = $"postgres://{username}:{password}@{host}:{port}/{database}";
            var dotnet = $"Host={host};Port={port};Username={username};Password={password};Database={database};";
            var sqlalchemy = $"postgresql+psycopg2://{username}:{password}@{host}:{port}/{database}";
            var jdbc = $"jdbc:postgresql://{host}:{port}/{database}?user={username}&password={password}";

            var connectionStrings = new List<ConnectionStringLanguage>
            {
                new() {
                    Name = "C#",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "Entity Framework Core",
                            ConnectionString = dotnet,
                            Example = $"Builder.Services.AddDbContext<AppDbContext>(options =>\r\n{{\r\n    options.UseNpgsql(\"{dotnet}\");\r\n}});"
                        }
                    ]
                },
                new() {
                    Name = "Python",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "SQLAlchemy",
                            ConnectionString = sqlalchemy,
                            Example = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")"
                        },
                        new() {
                            Name = "Psycopg2",
                            ConnectionString = classic,
                            Example = $"import psycopg2\nconn = psycopg2.connect(\"{classic}\")"
                        }
                    ]
                },
                new() {
                    Name = "Java",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "JDBC",
                            ConnectionString = jdbc,
                            Example = $"Connection conn = DriverManager.getConnection(\"{jdbc}\");"
                        }
                    ]
                },
                new() {
                    Name = "Node.js",
                    ConnectionStrings =
                    [
                        new()
                        {
                            Name = "node-postgres",
                            ConnectionString = classic,
                            Example = $"const {{ Client }} = require('pg');\nconst client = new Client({{ connectionString: '{uri}' }});"
                        }
                    ]
                },
                new() {
                    Name = "Go",
                    ConnectionStrings =
                    [
                        new()
                        {
                            Name = "database/sql",
                            ConnectionString = classic,
                            Example = $"db, _ := sql.Open(\"postgres\", \"{uri}\")"
                        }
                    ]
                },
                new() {
                    Name = "Ruby",
                    ConnectionStrings =
                    [
                        new()
                        {
                            Name = "PG",
                            ConnectionString = classic,
                            Example = $"PG.connect(\"{classic}\")"
                        }
                    ]
                },
                new() {
                    Name = "PHP",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "PDO",
                            ConnectionString = classic,
                            Example = $"<?php $db = new PDO('pgsql:host={host};port={port};dbname={database}', '{username}', '{password}'); ?>"
                        }
                    ]
                }
            };

            return connectionStrings;
        }

        private static List<ConnectionStringLanguage> BuildMySql(
            string host,
            int port,
            string username,
            string password,
            string database)
        {
            var classic = $"{host}:{port};User={username};Password={password};Database={database}";
            var uri = $"mysql://{username}:{password}@{host}:{port}/{database}";
            var dotnet = $"Server={host};Port={port};User={username};Password={password};Database={database};";
            var sqlalchemy = $"mysql+pymysql://{username}:{password}@{host}:{port}/{database}";
            var jdbc = $"jdbc:mysql://{host}:{port}/{database}?user={username}&password={password}";

            var connectionStrings = new List<ConnectionStringLanguage>
            {
                new() {
                    Name = "C#",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "Entity Framework Core",
                            ConnectionString = dotnet,
                            Example = $"Builder.Services.AddDbContext<AppDbContext>(options =>\r\n{{\r\n    options.UseMySql(\"{dotnet}\", ServerVersion.AutoDetect(\"{dotnet}\"));\r\n}});"
                        }
                    ]
                },
                new() {
                    Name = "Python",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "SQLAlchemy",
                            ConnectionString = sqlalchemy,
                            Example = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")"
                        },
                        new() {
                            Name = "PyMySQL",
                            ConnectionString = classic,
                            Example = $"import pymysql\nconn = pymysql.connect(host='{host}', port={port}, user='{username}', password='{password}', database='{database}')"
                        }
                    ]
                },
                new() {
                    Name = "Java",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "JDBC",
                            ConnectionString = jdbc,
                            Example = $"DriverManager.getConnection(\"{jdbc}\");"
                        }
                    ]
                },
                new() {
                    Name = "Node.js",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "mysql2",
                            ConnectionString = classic,
                            Example = $"const mysql = require('mysql2');\nconst connection = mysql.createConnection({{ host: '{host}', port: {port}, user: '{username}', password: '{password}', database: '{database}' }});"
                        }
                    ]
                },
                new() {
                    Name = "Go",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "database/sql",
                            ConnectionString = classic,
                            Example = $"db, _ := sql.Open(\"mysql\", \"{username}:{password}@tcp({host}:{port})/{database}\")"
                        }
                    ]
                },
                new() {
                    Name = "Ruby",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "MySQL2",
                            ConnectionString = classic,
                            Example = $"client = Mysql2::Client.new(host: '{host}', port: {port}, username: '{username}', password: '{password}', database: '{database}')"
                        }
                    ]
                },
                new() {
                    Name = "PHP",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "PDO",
                            ConnectionString = classic,
                            Example = $"<?php $db = new PDO('mysql:host={host};port={port};dbname={database}', '{username}', '{password}'); ?>"
                        }
                    ]
                }
            };
            return connectionStrings;
        }

        private static List<ConnectionStringLanguage> BuildMariaDb(
            string host,
            int port,
            string username,
            string password,
            string database)
        {
            var classic = $"Server={host};Port={port};Database={database};Uid={username};Pwd={password};";
            var uri = $"mariadb://{username}:{password}@{host}:{port}/{database}";
            var dotnet = $"Server={host};Port={port};Database={database};Uid={username};Pwd={password};";
            var sqlalchemy = $"mariadb+pymysql://{username}:{password}@{host}:{port}/{database}";
            var jdbc = $"jdbc:mariadb://{host}:{port}/{database}?user={username}&password={password}";
            var connectionStrings = new List<ConnectionStringLanguage>
            {
                new() {
                    Name = "C#",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "Entity Framework Core",
                            ConnectionString = dotnet,
                            Example = $"Builder.Services.AddDbContext<AppDbContext>(options =>\r\n{{\r\n    options.UseMySql(\"{dotnet}\", ServerVersion.AutoDetect(\"{dotnet}\"));\r\n}});"
                        }
                    ]
                },
                new() {
                    Name = "Python",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "SQLAlchemy",
                            ConnectionString = sqlalchemy,
                            Example = $"from sqlalchemy import create_engine\nengine = create_engine(\"{sqlalchemy}\")"
                        },
                        new() {
                            Name = "PyMySQL",
                            ConnectionString = classic,
                            Example = $"import pymysql\nconn = pymysql.connect(host='{host}', port={port}, user='{username}', password='{password}', database='{database}')"
                        }
                    ]
                },
                new() {
                    Name = "Java",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "JDBC",
                            ConnectionString = jdbc,
                            Example = $"DriverManager.getConnection(\"{jdbc}\");"
                        }
                    ]
                },
                new() {
                    Name = "Node.js",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "mariadb",
                            ConnectionString = classic,
                            Example = $"const mariadb = require('mariadb');\nconst pool = mariadb.createPool({{ host: '{host}', port: {port}, user: '{username}', password: '{password}', database: '{database}' }});"
                        }
                    ]
                },
                new() {
                    Name = "Go",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "database/sql",
                            ConnectionString = classic,
                            Example = $"db, _ := sql.Open(\"mariadb\", \"{username}:{password}@tcp({host}:{port})/{database}\")"
                        }
                    ]
                },
                new() {
                    Name = "Ruby",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "MariaDB",
                            ConnectionString = classic,
                            Example = $"client = MariaDB::Client.new(host: '{host}', port: {port}, username: '{username}', password: '{password}', database: '{database}')"
                        }
                    ]
                },
                new() {
                    Name = "PHP",
                    ConnectionStrings =
                    [
                        new() {
                            Name = "PDO",
                            ConnectionString = classic,
                            Example = $"<?php $db = new PDO('mysql:host={host};port={port};dbname={database}', '{username}', '{password}'); ?>"
                        }
                    ]
                }
            };
            return connectionStrings;
        }
    }
}

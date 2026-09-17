using Astraeus.Api.Models.Database;
using Astraeus.Api.Models.Encrypted;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Database;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;

namespace Astraeus.Api.Services
{
    public class DatabaseService(PermissionService permissionService, ProjectRepository projectRepository, DatabaseRepository databaseRepository, DbUserRepository dbUserRepository, DatabaseInterpreterFactory interpreterFactory, IUserContext userContext)
    {
        public async Task CreateUserAsync(DatabaseUserCreateRequest request, CancellationToken ct)
        {
            var project = await projectRepository.GetProjectById(request.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {request.ProjectId} not found.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Write);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to create database users for this project.");

            if (await dbUserRepository.UserExistsAsync(project.Id, request.Username))
                throw new InvalidOperationException($"User '{request.Username}' already exists in the database for project '{project.Name}'.");

            var password = GeneratePassword(12);

            int port = project.Container?.Port ?? throw new InvalidOperationException("Project container is not initialized.");

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            await interpreter.CreateUserAsync(request.Username, password, project.Data.Username, project.Data.Password, port, ct);
            
            var dbUserEntity = await dbUserRepository.AddDbUserAsync(new DbUserEntity
            {
                ProjectId = request.ProjectId,
                Name = request.Username,
                Data = new DatabaseValues
                {
                    Username = request.Username,
                    Password = password
                }
            });
        }

        public async Task<List<DbUserResponse>> GetDatabaseUsersForProject(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Read);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to access the database users for this project.");

            var dbUsers = await dbUserRepository.GetAllDbUsersAsync(projectId);
            return dbUsers.OrderBy(u => u.CreatedAt)
                .Select(dbUser => new DbUserResponse(
                Id: dbUser.Id,
                Username: dbUser.Data.Username,
                Databases: project.Databases
                    .Where(db => db.DbUserId == dbUser.Id)
                    .Select(db => new DatabaseResponse(
                        Id: db.Id,
                        Name: db.Name,
                        DbUser: new DbUserResponse(
                            Id: db.DbUser.Id,
                            Username: db.DbUser.Data.Username,
                            []
                        )
                    )).ToList()
            )).ToList();
        }

        public async Task RemoveUserAsync(DatabaseUserRemoveRequest request, CancellationToken ct)
        {
            var dbUser = await dbUserRepository.GetDbUserByIdAsync(request.UserId)
                ?? throw new KeyNotFoundException($"Database user with ID {request.UserId} not found.");
            
            var project = await projectRepository.GetProjectById(dbUser.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {dbUser.ProjectId} not found.");

            if (dbUser.Databases.Count != 0)
                throw new InvalidOperationException($"Cannot remove user '{dbUser.Name}' because they own one or more databases. Please remove those databases first.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Write);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to remove database users for this project.");

            int port = project.Container?.Port ?? throw new InvalidOperationException("Project container is not initialized.");

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            await interpreter.RemoveUserAsync(dbUser.Name, project.Data.Username, project.Data.Password, port, ct);

            await dbUserRepository.DeleteDbUserAsync(request.UserId);
        }

        public async Task CreateDatabaseAsync(DatabaseCreateRequest request, CancellationToken ct)
        {
            var dbUser = await dbUserRepository.GetDbUserByIdAsync(request.OwnerId)
                ?? throw new KeyNotFoundException($"Database user with ID {request.OwnerId} not found.");

            var project = await projectRepository.GetProjectById(dbUser.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {dbUser.ProjectId} not found.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Write);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to create databases for this project.");

            int port = project.Container?.Port ?? throw new InvalidOperationException("Project container is not initialized.");

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            await interpreter.CreateDatabaseAsync(dbUser.Name, request.Name, project.Data.Username, project.Data.Password, port, ct);

            var databaseEntity = await databaseRepository.AddDatabase(new DatabaseEntity
            {
                ProjectId = request.ProjectId,
                Name = request.Name,
                DbUserId = dbUser.Id
            });
        }

        public async Task<List<DatabaseResponse>> GetDatabasesForProject(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Read);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to access the databases for this project.");

            return project.Databases.OrderBy(db => db.CreatedAt)
                .Select(db => new DatabaseResponse(
                Id: db.Id,
                Name: db.Name,
                DbUser: new DbUserResponse(
                    Id: db.DbUser.Id,
                    Username: db.DbUser.Data.Username,
                    []
                )
            )).ToList();
        }

        public async Task RemoveDatabaseAsync(DatabaseRemoveRequest request, CancellationToken ct)
        {
            var database = await databaseRepository.GetDatabaseById(request.DatabaseId)
                ?? throw new KeyNotFoundException($"Database with ID {request.DatabaseId} not found.");

            var project = await projectRepository.GetProjectById(database.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {database.ProjectId} not found.");

            var hasPermission = await permissionService.HasPermission(project, userContext.UserId, ProjectPermissionType.Write);
            if (!hasPermission)
                throw new UnauthorizedAccessException("You do not have permission to remove databases for this project.");

            int port = project.Container?.Port ?? throw new InvalidOperationException("Project container is not initialized.");

            var interpreter = interpreterFactory.Get(project.Container!.DatabaseVersion);
            await interpreter.RemoveDatabaseAsync(database.Name, database.DbUser.Name, project.Data.Username, project.Data.Password, port, ct);

            await databaseRepository.DeleteDatabase(request.DatabaseId);
        }

        private static string GeneratePassword(int length)
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

            var password = new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            return password;
        }
    }
}

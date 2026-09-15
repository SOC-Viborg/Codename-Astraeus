using Astraeus.Api.Helpers;
using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Models.Database;
using Astraeus.Api.Models.Encrypted;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Docker;
using Astraeus.Shared.Dtos.Requests;
using Astraeus.Shared.Dtos.Responses;
using Astraeus.Shared.Enums;
using Microsoft.Extensions.Options;

namespace Astraeus.Api.Services
{
    public class ProjectService(PermissionService permissionService, ProjectRepository projectRepository, DbUserRepository dbUserRepository, DatabaseRepository databaseRepository, ContainerRepository containerRepository, DockerService docker, ContainerRequestQueue requestQueue, IUserContext userContext, IOptions<NetworkSettings> network)
    {
        private readonly NetworkSettings network = network.Value;

        public async Task<CreateProjectResponse> CreateProject(CreateProjectRequest request)
        {
            //var signedInUser = await accountService.GetSignedInUser();

            if (!await projectRepository.IsNameUnique(request.Name, userContext.UserId))
                throw new ArgumentException($"Project name '{request.Name}' is already in use by the owner with ID {userContext.UserId}.");

            var metadata = request.DatabaseVersion.GetMetadata();
            var codeName = CodenameGenerator.Generate();

            while (!await projectRepository.IsCodeNameUnique(codeName))
            {
                codeName = CodenameGenerator.Generate();
            }

            // Create the project
            var project = await projectRepository.AddProject(new ProjectEntity
            {
                OwnerId = userContext.UserId,
                Name = request.Name,
                CodeName = codeName,
                Data = new DatabaseValues
                {
                    Username = metadata.UsernameEnvVar is null ? "root" : GeneratePassword(12),
                    Password = GeneratePassword(10)
                }
            });

            var parameters = new QueueParameters
            {
                ProjectId = project.Id,
                Version = request.DatabaseVersion,
                Codename = project.CodeName,
                DefaultDbname = "default", // This can be changed to a more meaningful name if needed
                DefaultUsername = "default", // This can be changed to a more meaningful username if needed
                DefaultPassword = GeneratePassword(12),
                AdminUsername = project.Data.Username,
                AdminPassword = project.Data.Password
            };

            var dbUserEntity = await dbUserRepository.AddDbUserAsync(new DbUserEntity
            {
                ProjectId = parameters.ProjectId,
                Name = parameters.DefaultUsername,
                Data = new DatabaseValues
                {
                    Username = parameters.DefaultUsername,
                    Password = parameters.DefaultPassword
                }
            });

            var databaseEntity = await databaseRepository.AddDatabase(new DatabaseEntity
            {
                ProjectId = parameters.ProjectId,
                Name = parameters.DefaultDbname,
                DbUserId = dbUserEntity.Id
            });

            var containerEntity = await containerRepository.AddContainerAsync(new ContainerEntity
            {
                ProjectId = parameters.ProjectId,
                DatabaseVersion = parameters.Version,
            });

            // Enqueue a request to create a Docker container for the project
            requestQueue.Enqueue(parameters);

            return new CreateProjectResponse(project.Id, project.Name, project.CodeName);
        }

        public async Task<List<ProjectResponse>> GetMyProjects()
        {
            //var signedInUser = await accountService.GetSignedInUser();
            var projects = await projectRepository.GetProjectsByOwnerId(userContext.UserId);

            return projects.Select(p => new ProjectResponse(p.Id, p.CodeName, p.Name, p.CreatedAt, ProjectPermissionType.Admin)).ToList();
        }

        public async Task<List<ProjectResponse>> GetProjectsWithAccess()
        {
            var projects = await projectRepository.GetProjectsByUserIdAndPermissions(userContext.UserId);
            var projectResponses = new List<ProjectResponse>();
            foreach (var project in projects)
            {
                var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId);
                if (permissionType.HasValue)
                {
                    projectResponses.Add(new ProjectResponse(project.Id, project.CodeName, project.Name, project.CreatedAt, permissionType.Value));
                }
            }
            return projectResponses;
        }

        public async Task<ProjectResponse> GetProjectByIdOrCodename(string projectId)
        {
            ProjectEntity? project;
            if (Guid.TryParse(projectId, out Guid guid))
            {
                project = await projectRepository.GetProjectById(guid);
            }
            else
            {
                project = await projectRepository.GetProjectByCodename(projectId.ToLower());
            }

            if (project == null)
                throw new KeyNotFoundException($"Project with ID or codename '{projectId}' not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID or codename '{projectId}' not found.");

            return new ProjectResponse(project.Id, project.CodeName, project.Name, project.CreatedAt, permissionType);
        }

        public async Task<List<DatabaseResponse>> GetProjectDatabases(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            return project.Databases.Select(db => new DatabaseResponse(
                Id: db.Id,
                Name: db.Name,
                DbUser: new DbUserResponse(
                    Id: db.DbUser.Id,
                    Username: db.DbUser.Data.Username,
                    []
                )
            )).ToList();
        }

        public async Task<List<DbUserResponse>> GetProjectDbUsers(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            //return project.Databases.Select(db => new DbUserResponse(
            //    Id: db.DbUser.Id,
            //    Username: db.DbUser.Data.Username
            //)).ToList();

            var dbusers = project.Databases.Select(db => db.DbUser).Distinct().ToList();

            return dbusers.Select(dbUser => new DbUserResponse(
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

        public async Task DeleteProject(DeleteProjectRequest request, CancellationToken ct)
        {
            // 1. Fetch the project from the repository
            var project = await projectRepository.GetProjectById(request.ProjectId)
                ?? throw new KeyNotFoundException($"Project with ID {request.ProjectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId);
            if (permissionType != ProjectPermissionType.Admin)
                throw new UnauthorizedAccessException("You do not have permission to delete this project.");

            if (project.Name != request.Name)
                throw new ArgumentException($"Project name does not match. Expected: {project.Name}, Provided: {request.Name}");

            // 2. Fetch the container entity associated with the project
            var container = await containerRepository.GetContainerByProjectIdAsync(request.ProjectId);

            if (container is not null && container.ContainerId is not null)
            {
                // 3. Stop the container and remove it along with its associated volume
                await docker.DeleteAsync(
                    projectId: request.ProjectId,
                    containerId: container.ContainerId,
                    ct: ct
                );
            }

            // 4. Delete the project in the database
            await projectRepository.DeleteProject(request.ProjectId);
        }

        public async Task<ConnectionStringsResponse> GetProjectConnectionStrings(Guid projectId, Guid databaseId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            var database = project.Databases.FirstOrDefault(db => db.Id == databaseId)
                ?? throw new KeyNotFoundException($"Database with ID {databaseId} not found in project {projectId}.");

            var container = project.Container;
            if (container is null || container.ContainerId is null || container.Port is null)
                throw new InvalidOperationException("Container is not done configuring.");

            var dbType = container.DatabaseVersion.GetMetadata().Type;
            int dbPort = (int)container.Port;

            return ConnectionStringBuilder.Build(
                projectId: project.Id,
                type: dbType,
                host: network.Hostname,
                port: dbPort,
                username: database.DbUser.Data.Username,
                password: database.DbUser.Data.Password,
                databaseName: database.Name
            );
        }

        public async Task<ContainerStatusResponse> GetProjectContainerStatus(Guid projectId)
        {
            var project = await projectRepository.GetProjectById(projectId)
                ?? throw new KeyNotFoundException($"Project with ID {projectId} not found.");

            //await ValidateUserAccess(project);
            var permissionType = await permissionService.GetUserPermissionTypeForProject(project, userContext.UserId)
                ?? throw new KeyNotFoundException($"Project with ID '{projectId}' not found.");

            var container = project.Container
                ?? throw new Exception("Failed to retrieve container status.");
            
            return new ContainerStatusResponse(container.State);
        }

        public async Task<ProjectEntity?> GetDebugInfoAsync(Guid projectId)
        {
            return await projectRepository.GetProjectById(projectId);
        }

        //private async Task ValidateUserAccess(ProjectEntity project)
        //{
        //    //var signedInUser = await accountService.GetSignedInUser();
        //    if (project.OwnerId != userContext.UserId)
        //        throw new KeyNotFoundException($"Project with ID {project.Id} not found.");
        //}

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

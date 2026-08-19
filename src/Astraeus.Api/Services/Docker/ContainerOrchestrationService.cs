using Astraeus.Api.Models.Configuration;
using Astraeus.Api.Models.Database;
using Astraeus.Api.Models.Encrypted;
using Astraeus.Api.Repositories;
using Astraeus.Api.Services.Database;
using Astraeus.Shared.Enums;
using Microsoft.Extensions.Options;

namespace Astraeus.Api.Services.Docker
{
    public class ContainerOrchestrationService
    {
        private readonly DockerService docker;
        private readonly DatabaseInterpreterFactory interpreterFactory;
        private readonly IServiceScopeFactory scopeFactory;
        private readonly NetworkSettings network;

        public ContainerOrchestrationService(
            DockerService docker,
            DatabaseInterpreterFactory interpreterFactory,
            IServiceScopeFactory scopeFactory,
            IOptions<NetworkSettings> network)
        {
            this.docker = docker;
            this.interpreterFactory = interpreterFactory;
            this.scopeFactory = scopeFactory;
            this.network = network.Value;
        }

        public async Task SetupAsync(QueueParameters parameters, CancellationToken ct)
        {
            using var scope = scopeFactory.CreateScope();
            var databaseRepository = scope.ServiceProvider.GetRequiredService<DatabaseRepository>();
            var containerRepository = scope.ServiceProvider.GetRequiredService<ContainerRepository>();
            var dbUserRepository = scope.ServiceProvider.GetRequiredService<DbUserRepository>();

            var dbUserId = await CreateDatabaseUserEntity(dbUserRepository, parameters);
            await CreateDatabaseEntity(databaseRepository, parameters, dbUserId);
            var containerEntity = await CreateContainerEntity(containerRepository, parameters);

            try
            {
                var containerResult = await docker.CreateContainerAsync(parameters, ct);
                containerEntity.ContainerId = containerResult.ContainerId;
                containerEntity.Port = containerResult.HostPort;
                containerEntity.State = ContainerState.Starting;
                await containerRepository.UpdateContainerAsync(containerEntity);

                // 1. Get container state, throw exception if not running
                var containerState = await docker.GetStateAsync(containerResult.ContainerId, ct);
                if (containerState != ContainerState.Ready)
                    throw new InvalidOperationException("Container is not ready.");

                // 2. Health check: vent på TCP-port
                await WaitForPortAsync(network.Hostname, containerResult.HostPort, TimeSpan.FromSeconds(30), ct);

                // 3. Get database interpreter for the specified version
                var interpreter = interpreterFactory.Get(parameters.Version);

                // 4. Health check: vent på database-login
                await WaitForInterpreterReadyAsync(interpreter, parameters, containerResult.HostPort, TimeSpan.FromSeconds(30), ct);

                // 5. Opret default database + bruger
                await interpreter.CreateDefaultDatabaseAndUserAsync(parameters, containerResult.HostPort, ct);

                // 6. Markér som klar
                containerEntity.State = ContainerState.Ready;
                await containerRepository.UpdateContainerAsync(containerEntity);
            }
            catch (Exception ex)
            {
                containerEntity.State = ContainerState.Error;
                containerEntity.Message = ex.Message;
                await containerRepository.UpdateContainerAsync(containerEntity);
            }
        }

        public async Task UpdateAllContainerStatesAsync(CancellationToken ct)
        {
            using var scope = scopeFactory.CreateScope();
            var containerRepository = scope.ServiceProvider.GetRequiredService<ContainerRepository>();
            var containers = await containerRepository.GetAllContainersAsync();

            foreach (var container in containers)
            {
                var containerId = container.ContainerId;

                // Skip containers that are pending, starting, or have no container ID
                if (containerId is null || container.State == ContainerState.Pending || container.State == ContainerState.Starting)
                    continue;

                var state = await docker.GetStateAsync(containerId, ct);
                container.State = state;
                await containerRepository.UpdateContainerAsync(container);
            }
        }

        private static async Task<Guid> CreateDatabaseUserEntity(DbUserRepository repo, QueueParameters parameters)
        {
            var dbUserEntity = new DbUserEntity
            {
                ProjectId = parameters.ProjectId,
                Name = parameters.DefaultUsername,
                Data = new DatabaseValues
                {
                    Username = parameters.DefaultUsername,
                    Password = parameters.DefaultPassword
                }
            };
            await repo.AddDbUserAsync(dbUserEntity);

            return dbUserEntity.Id;
        }

        private static async Task CreateDatabaseEntity(DatabaseRepository repo, QueueParameters parameters, Guid dbUserId)
        {
            var databaseEntity = new DatabaseEntity
            {
                ProjectId = parameters.ProjectId,
                Name = parameters.DefaultDbname,
                DbUserId = dbUserId
            };
            await repo.AddDatabase(databaseEntity);
        }

        private static async Task<ContainerEntity> CreateContainerEntity(ContainerRepository repo, QueueParameters parameters)
        {
            var containerEntity = new ContainerEntity
            {
                ProjectId = parameters.ProjectId,
                DatabaseVersion = parameters.Version,
            };
            await repo.AddContainerAsync(containerEntity);

            return containerEntity;
        }

        private async Task WaitForPortAsync(string host, int port, TimeSpan timeout, CancellationToken ct)
        {
            var deadline = DateTime.UtcNow + timeout;

            while (DateTime.UtcNow < deadline)
            {
                if (await docker.IsPortOpenAsync(host, port, ct))
                    return;

                await Task.Delay(500, ct);
            }

            throw new TimeoutException($"Port {port} did not open within {timeout.TotalSeconds} seconds.");
        }

        private async Task WaitForInterpreterReadyAsync(
            IDatabaseInterpreter interpreter,
            QueueParameters p,
            int port,
            TimeSpan timeout,
            CancellationToken ct)
        {
            var deadline = DateTime.UtcNow + timeout;

            while (DateTime.UtcNow < deadline)
            {
                if (await interpreter.IsReadyAsync(p, port, ct))
                    return;

                await Task.Delay(500, ct);
            }

            throw new TimeoutException(
                $"Database interpreter for {p.Version} did not become ready within {timeout.TotalSeconds} seconds.");
        }
    }
}

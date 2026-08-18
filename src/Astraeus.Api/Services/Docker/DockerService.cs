using Astraeus.Api.Docker;
using Astraeus.Shared.Enums;
using Docker.DotNet;
using Docker.DotNet.Models;
using Npgsql;
using System.Net.Sockets;

namespace Astraeus.Api.Services.Docker
{
    public class DockerService
    {
        private readonly DockerClient _client;

        public DockerService()
        {
            _client = DockerClientFactory.Create();
        }

        public async Task<ContainerCreationResult> CreateContainerAsync(QueueParameters parameters, CancellationToken ct)
        {
            var name = $"project-{parameters.ProjectId}";
            var volumeName = $"project-{parameters.ProjectId}-data";

            var metadata = parameters.Version.GetMetadata();
            var hostPort = await FindAvailablePortAsync(ct);

            // 1. Pull image if missing
            await PullImageAsync(metadata.DockerImage, ct);

            // 2. Port bindings
            var portBindings = new Dictionary<string, IList<PortBinding>>
            {
                [$"{metadata.DefaultPort}/tcp"] = new List<PortBinding>
                {
                    new PortBinding { HostPort = hostPort.ToString() }
                }
            };

            // 3. Environment variables
            var env = new List<string>();
            if (metadata.UsernameEnvVar is not null) // Some images may not require username
                env.Add($"{metadata.UsernameEnvVar}={parameters.AdminUsername}");
            env.Add($"{metadata.PasswordEnvVar}={parameters.AdminPassword}");

            // 4. Create container
            var response = await _client.Containers.CreateContainerAsync(new CreateContainerParameters
            {
                Name = name,
                Image = metadata.DockerImage,
                HostConfig = new HostConfig
                {
                    AutoRemove = false,
                    PortBindings = portBindings,
                    Binds = new List<string>
                    {
                        $"{volumeName}:{metadata.DataPath}"
                    }
                },
                ExposedPorts = new Dictionary<string, EmptyStruct>
                {
                    [$"{metadata.DefaultPort}/tcp"] = default
                },
                Env = env,
                Volumes = new Dictionary<string, EmptyStruct>
                {
                    [metadata.DataPath] = default
                },
            }, ct);

            // 5. Start container
            await _client.Containers.StartContainerAsync(response.ID, null, ct);

            return new ContainerCreationResult
            {
                ContainerId = response.ID,
                HostPort = hostPort
            };
        }

        public async Task DeleteAsync(Guid projectId, string containerId, CancellationToken ct)
        {
            var volumeName = $"project-{projectId}-data";

            // Stop container
            try { await _client.Containers.StopContainerAsync(containerId, new(), ct); }
            catch { /* ignore */ }

            // Remove container
            try
            {
                await _client.Containers.RemoveContainerAsync(containerId, new ContainerRemoveParameters
                {
                    Force = true,
                    RemoveVolumes = false
                }, ct);
            }
            catch { /* ignore */ }

            // Remove volume
            try { await _client.Volumes.RemoveAsync(volumeName, force: true, ct); }
            catch { /* ignore */ }
        }

        public async Task<bool> IsPortOpenAsync(string host, int port, CancellationToken ct)
        {
            try
            {
                using var client = new TcpClient();
                var task = client.ConnectAsync(host, port);
                await task.WaitAsync(TimeSpan.FromSeconds(2), ct);
                return true;
            }
            catch
            {
                return false;
            }
        }

        //public async Task<bool> IsDatabaseReadyAsync(
        //    string host,
        //    int port,
        //    string user,
        //    string password,
        //    CancellationToken ct)
        //{
        //    var cs = $"Host={host};Port={port};Username={user};Password={password};Database=postgres";

        //    try
        //    {
        //        await using var conn = new NpgsqlConnection(cs);
        //        await conn.OpenAsync(ct);
        //        return true;
        //    }
        //    catch
        //    {
        //        return false;
        //    }
        //}

        //public async Task CreateDefaultDatabaseAndUserAsync(
        //    QueueParameters p,
        //    int port,
        //    CancellationToken ct)
        //{
        //    var adminCs = $"Host=localhost;Port={port};Username={p.AdminUsername};Password={p.AdminPassword};Database=postgres";

        //    await using var conn = new NpgsqlConnection(adminCs);
        //    await conn.OpenAsync(ct);

        //    await using (var cmd = new NpgsqlCommand($"CREATE DATABASE \"{p.DefaultDbname}\";", conn))
        //        await cmd.ExecuteNonQueryAsync(ct);

        //    await using (var cmd = new NpgsqlCommand($"CREATE USER \"{p.DefaultUsername}\" WITH PASSWORD '{p.DefaultPassword}';", conn))
        //        await cmd.ExecuteNonQueryAsync(ct);

        //    await using (var cmd = new NpgsqlCommand($"GRANT ALL PRIVILEGES ON DATABASE \"{p.DefaultDbname}\" TO \"{p.DefaultUsername}\";", conn))
        //        await cmd.ExecuteNonQueryAsync(ct);
        //}

        private async Task PullImageAsync(string dockerImage, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dockerImage))
                throw new ArgumentException("Docker image cannot be null or empty.", nameof(dockerImage));

            // Split "postgres:16" → repo="postgres", tag="16"
            var parts = dockerImage.Split(':', 2);
            var repo = parts[0];
            var tag = parts.Length == 2 ? parts[1] : "latest";

            await _client.Images.CreateImageAsync(
                new ImagesCreateParameters
                {
                    FromImage = repo,
                    Tag = tag
                },
                null,
                new Progress<JSONMessage>(m =>
                {
                    // Optional logging:
                    // Console.WriteLine($"{m.Status}: {m.ProgressMessage}");
                }),
                ct);
        }

        private async Task<HashSet<int>> GetUsedPortsAsync(CancellationToken ct)
        {
            var containers = await _client.Containers.ListContainersAsync(
                new ContainersListParameters { All = true }, ct);

            var ports = new HashSet<int>();

            foreach (var c in containers)
            {
                foreach (var p in c.Ports)
                {
                    ports.Add(p.PublicPort);
                }
            }

            return ports;
        }

        private async Task<int> FindAvailablePortAsync(CancellationToken ct)
        {
            var used = await GetUsedPortsAsync(ct);

            for (int port = 30000; port < 40000; port++)
            {
                if (!used.Contains(port))
                    return port;
            }

            throw new InvalidOperationException("No available ports in range.");
        }

        public async Task<Shared.Enums.ContainerState> GetStateAsync(string containerId, CancellationToken ct)
        {
            try
            {
                var inspect = await _client.Containers.InspectContainerAsync(containerId, ct);

                if (inspect.State.Running)
                    return Shared.Enums.ContainerState.Ready;

                if (inspect.State.Restarting)
                    return Shared.Enums.ContainerState.Starting;

                if (inspect.State.Dead)
                    return Shared.Enums.ContainerState.Error;

                if (inspect.State.OOMKilled)
                    return Shared.Enums.ContainerState.Error;

                if (inspect.State.ExitCode != 0)
                    return Shared.Enums.ContainerState.Error;
            }
            catch { return Shared.Enums.ContainerState.Removed; }

            return Shared.Enums.ContainerState.Stopped;
        }
    }

    public sealed class ContainerCreationResult
    {
        public string ContainerId { get; set; }
        public int HostPort { get; set; }
    }
}

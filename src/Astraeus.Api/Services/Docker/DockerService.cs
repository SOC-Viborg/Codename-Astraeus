using Astraeus.Api.Docker;
using Astraeus.Api.Helpers;
using Astraeus.Shared.Enums;
using Docker.DotNet;
using Docker.DotNet.Models;
using System.ComponentModel;
using System.Net.Sockets;

namespace Astraeus.Api.Services.Docker
{
    /// <summary>
    /// Provides Docker container management operations including creation, deletion, and state monitoring.
    /// Manages database containers with automatic port allocation and volume management.
    /// </summary>
    public class DockerService
    {
        private readonly DockerClient _client;

        /// <summary>
        /// Initializes a new instance of the <see cref="DockerService"/> class.
        /// Creates and initializes the Docker client for container operations.
        /// </summary>
        public DockerService()
        {
            _client = DockerClientFactory.Create();
        }

        /// <summary>
        /// Creates and starts a new Docker container with the specified parameters.
        /// Automatically pulls the image if missing, allocates a free port, and sets up environment variables.
        /// </summary>
        /// <param name="parameters">Queue parameters containing project ID, version, and credentials.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>A <see cref="ContainerCreationResult"/> containing the container ID and allocated host port.</returns>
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

            //var labels = TraefikLabelBuilder.Build(parameters.Codename, metadata.Type, metadata.DefaultPort, "db.localhost");

            const string networkName = "dbnet";
            await EnsureNetworkExistsAsync(networkName, ct);

            // 4. Create container
            var response = await _client.Containers.CreateContainerAsync(new CreateContainerParameters
            {
                Name = name,
                Image = metadata.DockerImage,
                //Labels = labels,
                Env = env,
                HostConfig = new HostConfig
                {
                    AutoRemove = false,
                    PortBindings = portBindings,
                    Binds = new List<string>
                    {
                        $"{volumeName}:{metadata.DataPath}"
                    },
                    RestartPolicy = new RestartPolicy
                    {
                        Name = RestartPolicyKind.Always
                    }
                },
                ExposedPorts = new Dictionary<string, EmptyStruct>
                {
                    [$"{metadata.DefaultPort}/tcp"] = default
                },
                Volumes = new Dictionary<string, EmptyStruct>
                {
                    [metadata.DataPath] = default
                },
                NetworkingConfig = new NetworkingConfig
                {
                    EndpointsConfig = new Dictionary<string, EndpointSettings>
                    {
                        [networkName] = new EndpointSettings()
                    }
                }
            }, ct);

            // 5. Start container
            await _client.Containers.StartContainerAsync(response.ID, null, ct);

            return new ContainerCreationResult
            {
                ContainerId = response.ID,
                HostPort = hostPort
            };
        }

        /// <summary>
        /// Deletes a Docker container and its associated volume.
        /// Stops the container, removes it, and cleans up the named volume.
        /// </summary>
        /// <param name="projectId">The project ID associated with the container.</param>
        /// <param name="containerId">The Docker container ID to delete.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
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

        /// <summary>
        /// Checks if a TCP port is open and accessible on the specified host.
        /// Uses a 2-second timeout for the connection attempt.
        /// </summary>
        /// <param name="host">The hostname or IP address to connect to.</param>
        /// <param name="port">The port number to check.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>True if the port is open and accessible; otherwise, false.</returns>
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

        /// <summary>
        /// Pulls a Docker image from the registry if it's not already present locally.
        /// Parses the image string in format "repository:tag" (e.g., "postgres:16").
        /// </summary>
        /// <param name="dockerImage">The Docker image name in format "repository:tag" or "repository" for "latest".</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <exception cref="ArgumentException">Thrown when the docker image is null or empty.</exception>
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

        /// <summary>
        /// Retrieves all ports currently in use by running and stopped containers.
        /// </summary>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>A <see cref="HashSet{T}"/> of port numbers currently in use.</returns>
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

        /// <summary>
        /// Finds and returns an available port in the range 30000-40000.
        /// Checks all containers to identify already-used ports.
        /// </summary>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>An available port number.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no available ports are found in the specified range.</exception>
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

        /// <summary>
        /// Gets the current state of a Docker container.
        /// Maps Docker container states to application <see cref="ContainerState"/> enumerations.
        /// </summary>
        /// <param name="containerId">The Docker container ID to inspect.</param>
        /// <param name="ct">Cancellation token to cancel the operation.</param>
        /// <returns>A <see cref="ContainerState"/> value representing the container's current state.</returns>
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

        public async Task<double> GetContainerSizeAsync(string containerId, CancellationToken ct)
        {
            try
            {
                var inspect = await _client.Containers.InspectContainerAsync(containerId, ct);
                var volumeMount = inspect.Mounts.FirstOrDefault(m =>
                    m.Destination == "/var/lib/postgresql/data" || // Postgres path
                    m.Destination == "/var/lib/mysql"              // MySQL/MariaDB path
                );

                if (volumeMount != null && !string.IsNullOrEmpty(volumeMount.Name))
                {
                    var exec = await _client.Exec.ExecCreateContainerAsync(containerId, new ContainerExecCreateParameters
                    {
                        Cmd = ["du", "-s", "-m", volumeMount.Destination],
                        AttachStdout = true,
                        AttachStderr = true
                    });

                    var stream = await _client.Exec.StartAndAttachContainerExecAsync(exec.ID, false);

                    var (stdout, stderr) = await stream.ReadOutputToEndAsync(default);
                    var sizeMb = int.Parse(stdout.Split('\t')[0]);
                    return sizeMb;
                }
            }
            catch {}
            return 0;
        }

        private async Task EnsureNetworkExistsAsync(string networkName, CancellationToken ct)
        {
            var networks = await _client.Networks.ListNetworksAsync(new NetworksListParameters(), ct);

            if (networks.Any(n => n.Name == networkName))
                return;

            await _client.Networks.CreateNetworkAsync(new NetworksCreateParameters
            {
                Name = networkName,
                Driver = "bridge"
            }, ct);
        }
    }

    /// <summary>
    /// Represents the result of a successful container creation operation.
    /// </summary>
    public sealed class ContainerCreationResult
    {
        /// <summary>
        /// Gets or sets the Docker container ID.
        /// </summary>
        public string ContainerId { get; set; }

        /// <summary>
        /// Gets or sets the host port allocated for this container.
        /// </summary>
        public int HostPort { get; set; }
    }
}

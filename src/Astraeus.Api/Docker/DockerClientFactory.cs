using Docker.DotNet;

namespace Astraeus.Api.Docker
{
    /// <summary>
    /// Factory class for creating DockerClient instances based on the current operating system.
    /// </summary>
    public static class DockerClientFactory
    {
        /// <summary>
        /// Creates a DockerClient instance based on the current operating system.
        /// </summary>
        /// <returns>A DockerClient instance.</returns>
        public static DockerClient Create()
        {
            if (OperatingSystem.IsWindows())
            {
                return new DockerClientConfiguration(
                    new Uri("npipe://./pipe/docker_engine"))
                    .CreateClient();
            }

            return new DockerClientConfiguration(
                new Uri("unix:///var/run/docker.sock"))
                .CreateClient();
        }
    }
}

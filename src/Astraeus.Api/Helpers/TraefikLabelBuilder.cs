using Astraeus.Shared.Enums;

namespace Astraeus.Api.Helpers
{
    public static class TraefikLabelBuilder
    {
        public static Dictionary<string, string> Build(string name, DatabaseType type, int internalPort, string domain)
        {
            var entrypoint = type switch
            {
                DatabaseType.Postgres => "pg",
                DatabaseType.MySql => "mysql",
                DatabaseType.MariaDb => "mysql",
                _ => throw new NotSupportedException()
            };

            return new Dictionary<string, string>
            {
                ["traefik.enable"] = "true",
                [$"traefik.tcp.routers.{name}.rule"] = $"HostSNI(`{name}.{domain}`)",
                [$"traefik.tcp.routers.{name}.entrypoints"] = entrypoint,
                [$"traefik.tcp.routers.{name}.tls"] = "true",
                [$"traefik.tcp.services.{name}.loadbalancer.server.port"] = internalPort.ToString()
            };
        }
    }
}

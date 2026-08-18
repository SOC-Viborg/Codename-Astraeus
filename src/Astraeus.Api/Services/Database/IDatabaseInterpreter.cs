using Astraeus.Api.Services.Docker;

namespace Astraeus.Api.Services.Database
{
    public interface IDatabaseInterpreter
    {
        Task<bool> IsReadyAsync(QueueParameters p, int port, CancellationToken ct);
        Task CreateDefaultDatabaseAndUserAsync(QueueParameters p, int port, CancellationToken ct);
    }
}

using Astraeus.Shared.Enums;
using System.Collections.Concurrent;

namespace Astraeus.Api.Services.Docker
{
    public class ContainerRequestQueue
    {
        private readonly ConcurrentQueue<QueueParameters> _queue = new();

        public void Enqueue(QueueParameters parameters)
        {
            _queue.Enqueue(parameters);
        }

        public bool TryDequeue(out QueueParameters queueParameters)
        {
            if (_queue.TryDequeue(out var queue))
            {
                queueParameters = queue;
                return true;
            }

            queueParameters = default!;
            return false;
        }
    }

    public sealed class QueueParameters
    {
        public required Guid ProjectId { get; set; }
        public required DatabaseVersion Version { get; set; }
        public required string Codename { get; set; }
        public required string DefaultDbname { get; set; }
        public required string DefaultUsername { get; set; }
        public required string DefaultPassword { get; set; }
        public required string AdminUsername { get; set; }
        public required string AdminPassword { get; set; }
    }
}

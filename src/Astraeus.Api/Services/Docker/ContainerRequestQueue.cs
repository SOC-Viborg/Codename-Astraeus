using Astraeus.Api.Models.Database;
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
        public Guid ProjectId { get; set; }
        public DatabaseVersion Version { get; set; }
        public string DefaultDbname { get; set; }
        public string DefaultUsername { get; set; }
        public string DefaultPassword { get; set; }
        public string AdminUsername { get; set; }
        public string AdminPassword { get; set; }
    }
}

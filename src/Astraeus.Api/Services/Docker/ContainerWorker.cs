namespace Astraeus.Api.Services.Docker
{
    public class ContainerWorker(ContainerRequestQueue queue, ContainerOrchestrationService orchestrator) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            // Start container creation loop
            _ = Task.Run(() => ProcessQueueAsync(ct), ct);

            // Start status polling loop
            await PollStatusAsync(ct);
        }

        private async Task ProcessQueueAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                if (queue.TryDequeue(out var parameters))
                {
                    await orchestrator.SetupAsync(parameters, ct);
                }

                await Task.Delay(250, ct);
            }
        }

        private async Task PollStatusAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                await orchestrator.UpdateAllContainerStatesAsync(ct);
                await Task.Delay(TimeSpan.FromSeconds(10), ct);
            }
        }
    }
}

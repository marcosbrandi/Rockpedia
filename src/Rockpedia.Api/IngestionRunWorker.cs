using System.Threading.Channels;
using Rockpedia.Application.Ingestion;

namespace Rockpedia.Api;

/// <summary>In-process queue for robot-button ingestion runs. One run at a
/// time, like the RockCatalog POC worker; progress is persisted as run
/// events and polled by the popup.</summary>
public sealed class IngestionRunQueue : IIngestionRunQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    public void Enqueue(Guid runId) => _channel.Writer.TryWrite(runId);
    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class IngestionRunWorker(
    IngestionRunQueue queue, IServiceScopeFactory scopeFactory,
    ILogger<IngestionRunWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var runId in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var execution = scope.ServiceProvider
                    .GetRequiredService<IngestionExecutionService>();
                await execution.ExecuteAsync(runId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ingestion run {RunId} failed unexpectedly.", runId);
            }
        }
    }
}

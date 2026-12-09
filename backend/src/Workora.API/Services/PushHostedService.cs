using Workora.Application.Common.Interfaces;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.API.Services;

/// <summary>Sends queued push messages and removes devices whose push address no longer works (FR-37.2).</summary>
public sealed class PushHostedService : BackgroundService
{
    private readonly IPushQueue _queue;
    private readonly IPushSender _sender;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PushHostedService> _logger;

    public PushHostedService(IPushQueue queue, IPushSender sender, IServiceScopeFactory scopeFactory, ILogger<PushHostedService> logger)
    {
        _queue = queue;
        _sender = sender;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await _queue.DequeueAsync(stoppingToken);
                var gone = new List<int>();
                foreach (var target in job.Targets)
                {
                    var outcome = await _sender.SendAsync(target, job.Payload, stoppingToken);
                    if (outcome.Gone) gone.Add(target.Id);
                }

                if (gone.Count > 0)
                {
                    using var scope = _scopeFactory.CreateScope();
                    scope.ServiceProvider.GetRequiredService<ITenantContextSetter>().SetSystem();
                    var removed = await scope.ServiceProvider.GetRequiredService<IPushSubscriptionRepository>().DeleteAsync(gone, stoppingToken);
                    _logger.LogInformation(PushLogMessages.Removed, removed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, PushLogMessages.RunFailed);
            }
        }
    }
}

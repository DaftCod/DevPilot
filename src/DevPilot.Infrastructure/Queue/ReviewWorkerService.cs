using DevPilot.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevPilot.Infrastructure.Queue;

public sealed class ReviewWorkerService(
    IReviewQueue queue,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ReviewWorkerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var maxConcurrency = configuration.GetValue("ReviewWorker:MaxConcurrency", 3);
        using var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);

        logger.LogInformation("ReviewWorkerService started with max concurrency {Max}", maxConcurrency);

        await foreach (var command in queue.ReadAllAsync(stoppingToken))
        {
            await semaphore.WaitAsync(stoppingToken);

            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(command, stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Worker failed processing review for {Repo}#{Pr}",
                        command.RepoFullName, command.PrNumber);
                }
                finally
                {
                    semaphore.Release();
                }
            }, stoppingToken);
        }
    }
}

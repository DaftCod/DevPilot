using DevPilot.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DevPilot.Application.Behaviors;

public interface IIdempotentRequest
{
    string? IdempotencyKey { get; }
}

public sealed class IdempotencyBehavior<TRequest, TResponse>(
    IIdempotencyStore store,
    ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IIdempotentRequest idempotent || idempotent.IdempotencyKey is null)
            return await next(cancellationToken);

        var key = idempotent.IdempotencyKey;
        var cached = await store.GetAsync<TResponse>(key, cancellationToken);
        if (cached is not null)
        {
            logger.LogInformation("Idempotency hit for key {Key}", key);
            return cached;
        }

        var response = await next(cancellationToken);
        if (response is not null)
            await store.SetAsync(key, response, cancellationToken);
        return response;
    }
}

using DevPilot.Application.Interfaces;
using DevPilot.Infrastructure.GitHub;
using DevPilot.Infrastructure.Persistence;
using DevPilot.Infrastructure.Persistence.Repositories;
using DevPilot.Infrastructure.Queue;
using DevPilot.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace DevPilot.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IRepositoryConfigRepository, RepositoryConfigRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IAnthropicReviewService, AnthropicReviewService>();

        services.AddSingleton<GitHubJwtTokenProvider>();
        services.AddTransient<GitHubAuthHandler>();

        services.AddSingleton<IReviewQueue, ChannelReviewQueue>();
        services.AddHostedService<ReviewWorkerService>();

        RegisterAnthropicClient(services, configuration);
        RegisterGitHubClient(services, configuration);

        return services;
    }

    private static void RegisterAnthropicClient(IServiceCollection services, IConfiguration configuration)
    {
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(r => (int)r.StatusCode == 429 || (int)r.StatusCode == 529)
            .WaitAndRetryAsync(4, (retryAttempt, response, _) =>
            {
                if (response?.Result?.Headers.TryGetValues("Retry-After", out var values) == true &&
                    int.TryParse(values.FirstOrDefault(), out var retryAfter))
                {
                    var retryAfterDelay = TimeSpan.FromSeconds(retryAfter);
                    var exponentialDelay = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                    return retryAfterDelay > exponentialDelay ? retryAfterDelay : exponentialDelay;
                }
                return TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))
                    + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 500));
            }, (_, _, _, _) => Task.CompletedTask);

        var circuitBreakerPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

        var combinedPolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);

        services.AddHttpClient("anthropic", (sp, client) =>
        {
            client.BaseAddress = new Uri("https://api.anthropic.com");
            var key = configuration["Anthropic:ApiKey"]
                ?? throw new InvalidOperationException("Anthropic:ApiKey not configured.");
            client.DefaultRequestHeaders.Add("x-api-key", key);
            client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
            client.Timeout = TimeSpan.FromMinutes(5);
        }).AddPolicyHandler(combinedPolicy);
    }

    private static void RegisterGitHubClient(IServiceCollection services, IConfiguration configuration)
    {
        services.AddRefitClient<IGitHubApi>()
            .ConfigureHttpClient(client =>
            {
                client.BaseAddress = new Uri("https://api.github.com");
                client.DefaultRequestHeaders.Add("User-Agent", "DevPilot/1.0");
                client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
            })
            .AddHttpMessageHandler<GitHubAuthHandler>();
    }
}
